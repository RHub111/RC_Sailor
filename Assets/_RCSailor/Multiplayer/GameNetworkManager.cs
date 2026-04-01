using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Fusion;
using Fusion.Sockets;

/// <summary>
/// Singleton that manages the Photon Fusion runner, connections, and room lifecycle.
/// Handles host creation, client joining, matchmaking by difficulty, and disconnection.
/// </summary>
public class GameNetworkManager : MonoBehaviour, INetworkRunnerCallbacks
{
    public static GameNetworkManager Instance { get; private set; }

    [Header("Prefabs")]
    public NetworkObject boatPrefab;

    [Header("Spawn Points")]
    public Transform[] spawnPoints;

    // Runtime state
    public NetworkRunner Runner { get; private set; }
    public bool IsConnected => Runner != null && Runner.IsRunning;
    public bool IsHost => Runner != null && Runner.IsServer;
    public string CurrentRoom { get; private set; }
    public int PlayerCount => _playerCount;

    private AdminSettings _adminSettings;
    private int _playerCount;
    private Dictionary<PlayerRef, NetworkObject> _spawnedBoats = new Dictionary<PlayerRef, NetworkObject>();

    // Simple race state
    public enum SimpleRaceState { Lobby, Countdown, Racing, Finished }
    public SimpleRaceState RaceState { get; private set; } = SimpleRaceState.Lobby;
    public float CountdownTimer { get; private set; }
    public float RaceTimer { get; private set; }
    private bool _countdownStarted;

    // Events
    public event Action OnConnectedToRoom;
    public event Action OnDisconnectedFromRoom;
    public event Action<PlayerRef> OnPlayerJoinedRoom;
    public event Action<PlayerRef> OnPlayerLeftRoom;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        _adminSettings = Resources.Load<AdminSettings>("AdminSettings");

        // Auto-load boat prefab if not assigned in Inspector
        if (boatPrefab == null)
        {
            var prefab = Resources.Load<NetworkObject>("NetworkedBoat_J24");
            if (prefab != null)
            {
                boatPrefab = prefab;
                Debug.Log("[GameNetworkManager] Auto-loaded boat prefab from Resources.");
            }
            else
            {
                Debug.LogError("[GameNetworkManager] boatPrefab not assigned and not found in Resources/NetworkedBoat_J24!");
            }
        }
    }

    void Update()
    {
        if (!IsConnected) return;

        int minPlayers = _adminSettings != null ? _adminSettings.minPlayersToStart : 2;

        switch (RaceState)
        {
            case SimpleRaceState.Lobby:
                if (_playerCount >= minPlayers && !_countdownStarted)
                {
                    float countdown = _adminSettings != null ? _adminSettings.raceCountdownSeconds : 30f;
                    CountdownTimer = countdown;
                    RaceState = SimpleRaceState.Countdown;
                    _countdownStarted = true;
                    Debug.Log($"[GameNetworkManager] Countdown started: {countdown}s (players: {_playerCount}/{minPlayers})");
                    EnableAllBoatMovement();
                }
                break;

            case SimpleRaceState.Countdown:
                CountdownTimer -= Time.deltaTime;
                if (CountdownTimer <= 0f)
                {
                    CountdownTimer = 0f;
                    RaceTimer = 0f;
                    RaceState = SimpleRaceState.Racing;
                    Debug.Log("[GameNetworkManager] Race started!");
                    EnableAllBoatMovement();
                }
                break;

            case SimpleRaceState.Racing:
                RaceTimer += Time.deltaTime;
                break;
        }
    }

    // ── Connection Methods ─────────────────────────────────────────────────

    private async System.Threading.Tasks.Task<NetworkRunner> CreateRunner()
    {
        await ShutdownRunner();

        // Destroy any pre-existing scene boats (from single-player setup)
        // so they don't duplicate with network-spawned boats
        DestroySceneBoats();

        var runnerGO = new GameObject("FusionRunner");
        var runner = runnerGO.AddComponent<NetworkRunner>();
        runner.ProvideInput = true;
        runner.AddCallbacks(this);
        return runner;
    }

    void DestroySceneBoats()
    {
        var sceneBoats = FindObjectsByType<BoatController>(FindObjectsSortMode.None);
        foreach (var boat in sceneBoats)
        {
            // Only destroy boats that aren't network objects (pre-placed scene boats)
            if (boat.GetComponent<NetworkObject>() == null)
            {
                Debug.Log($"[GameNetworkManager] Destroying pre-existing scene boat: {boat.gameObject.name}");
                Destroy(boat.gameObject);
            }
        }
    }

    public async void HostRoom(string roomName, DifficultyLevel difficulty)
    {
        Debug.Log("[GameNetworkManager] HostRoom starting...");
        Runner = await CreateRunner();
        var sceneManager = Runner.gameObject.AddComponent<NetworkSceneManagerDefault>();

        string session = $"{difficulty}_{roomName}";
        CurrentRoom = session;

        try
        {
            var result = await Runner.StartGame(new StartGameArgs
            {
                GameMode = GameMode.Host,
                SessionName = session,
                Scene = SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex),
                SceneManager = sceneManager,
                PlayerCount = _adminSettings != null ? _adminSettings.maxPlayersPerRace : 20
            });

            if (result.Ok)
            {
                Debug.Log($"[GameNetworkManager] Hosting room: {session}");
                OnConnectedToRoom?.Invoke();
            }
            else
            {
                Debug.LogError($"[GameNetworkManager] Failed to host: {result.ShutdownReason}");
                await ShutdownRunner();
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GameNetworkManager] Host exception: {ex.Message}");
            await ShutdownRunner();
        }
    }

    public async void JoinRoom(string roomName, DifficultyLevel difficulty)
    {
        Debug.Log("[GameNetworkManager] JoinRoom starting...");
        Runner = await CreateRunner();
        var sceneManager = Runner.gameObject.AddComponent<NetworkSceneManagerDefault>();

        string session = $"{difficulty}_{roomName}";
        CurrentRoom = session;

        try
        {
            var result = await Runner.StartGame(new StartGameArgs
            {
                GameMode = GameMode.Client,
                SessionName = session,
                Scene = SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex),
                SceneManager = sceneManager
            });

            if (result.Ok)
            {
                Debug.Log($"[GameNetworkManager] Joined room: {session}");
                OnConnectedToRoom?.Invoke();
            }
            else
            {
                Debug.LogError($"[GameNetworkManager] Failed to join: {result.ShutdownReason}");
                await ShutdownRunner();
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GameNetworkManager] Join exception: {ex.Message}");
            await ShutdownRunner();
        }
    }

    public async void QuickJoin(DifficultyLevel difficulty)
    {
        Debug.Log("[GameNetworkManager] QuickJoin starting...");
        Runner = await CreateRunner();
        var sceneManager = Runner.gameObject.AddComponent<NetworkSceneManagerDefault>();

        string session = $"{difficulty}_quick";
        Debug.Log($"[GameNetworkManager] Starting game: session={session}, mode=AutoHostOrClient");

        try
        {
            var result = await Runner.StartGame(new StartGameArgs
            {
                GameMode = GameMode.AutoHostOrClient,
                SessionName = session,
                Scene = SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex),
                SceneManager = sceneManager,
                PlayerCount = _adminSettings != null ? _adminSettings.maxPlayersPerRace : 20
            });

            Debug.Log($"[GameNetworkManager] StartGame returned. Ok={result.Ok}, ShutdownReason={result.ShutdownReason}");

            if (result.Ok)
            {
                CurrentRoom = session;
                Debug.Log($"[GameNetworkManager] Quick-joined room: {session} (IsHost={Runner.IsServer})");
                OnConnectedToRoom?.Invoke();
            }
            else
            {
                Debug.LogError($"[GameNetworkManager] Quick-join failed: {result.ShutdownReason}");
                await ShutdownRunner();
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GameNetworkManager] Quick-join exception: {ex.Message}\n{ex.StackTrace}");
            await ShutdownRunner();
        }
    }

    public async void LeaveRoom()
    {
        await ShutdownRunner();
        CurrentRoom = null;
        RaceState = SimpleRaceState.Lobby;
        _countdownStarted = false;
        OnDisconnectedFromRoom?.Invoke();
    }

    private async System.Threading.Tasks.Task ShutdownRunner()
    {
        if (Runner != null)
        {
            var runnerGO = Runner.gameObject;
            try { await Runner.Shutdown(); } catch { }
            if (runnerGO != null && runnerGO != gameObject) Destroy(runnerGO);
            Runner = null;
        }
    }

    // ── Boat Spawning ──────────────────────────────────────────────────────

    void SpawnBoatForPlayer(PlayerRef player)
    {
        if (!Runner.IsServer) return;
        if (boatPrefab == null) { Debug.LogError("[GameNetworkManager] boatPrefab not assigned!"); return; }

        int spawnIndex = (_playerCount - 1) % Mathf.Max(1, spawnPoints != null ? spawnPoints.Length : 1);
        Vector3 pos = (spawnPoints != null && spawnPoints.Length > spawnIndex)
            ? spawnPoints[spawnIndex].position
            : new Vector3(spawnIndex * 5f, 0.3f, -20f);

        var boat = Runner.Spawn(boatPrefab, pos, Quaternion.identity, player);
        _spawnedBoats[player] = boat;

        Debug.Log($"[GameNetworkManager] Spawned boat for player {player.PlayerId} at {pos}");
    }

    void DespawnBoatForPlayer(PlayerRef player)
    {
        if (!Runner.IsServer) return;
        if (_spawnedBoats.TryGetValue(player, out var boat))
        {
            Runner.Despawn(boat);
            _spawnedBoats.Remove(player);
        }
    }

    void EnableAllBoatMovement()
    {
        var allBoats = FindObjectsByType<BoatController>(FindObjectsSortMode.None);
        foreach (var boat in allBoats)
            boat.hasCrossedStartLine = true;
    }

    // ── Input Polling ──────────────────────────────────────────────────────

    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        var boatInput = new BoatInput();

        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null)
        {
            if (kb.aKey.isPressed) boatInput.steerInput -= 1f;
            if (kb.dKey.isPressed) boatInput.steerInput += 1f;
            if (kb.wKey.isPressed) boatInput.trimInput += 1f;
            if (kb.sKey.isPressed) boatInput.trimInput -= 1f;
        }

        var mouse = UnityEngine.InputSystem.Mouse.current;
        if (mouse != null)
        {
            float scrollY = mouse.scroll.ReadValue().y;
            if (scrollY > 0.5f) boatInput.trimInput += 5f;
            else if (scrollY < -0.5f) boatInput.trimInput -= 5f;

            var ps = PlayerSettings.Instance;
            if (ps != null && ps.useMouseSteering)
            {
                float mouseX = mouse.delta.ReadValue().x;
                boatInput.steerInput += Mathf.Clamp(mouseX * 0.05f, -1f, 1f);
            }
        }

        // Xbox controller: right stick = steering, left stick = trim
        var gamepad = UnityEngine.InputSystem.Gamepad.current;
        if (gamepad != null)
        {
            boatInput.steerInput += gamepad.rightStick.ReadValue().x;
            boatInput.trimInput += gamepad.leftStick.ReadValue().y;
        }

        boatInput.steerInput = Mathf.Clamp(boatInput.steerInput, -1f, 1f);
        input.Set(boatInput);
    }

    // ── Fusion Callbacks ───────────────────────────────────────────────────

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        _playerCount++;
        Debug.Log($"[GameNetworkManager] Player {player.PlayerId} joined. Total: {_playerCount}");
        SpawnBoatForPlayer(player);
        OnPlayerJoinedRoom?.Invoke(player);
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        _playerCount--;
        Debug.Log($"[GameNetworkManager] Player {player.PlayerId} left. Total: {_playerCount}");
        DespawnBoatForPlayer(player);
        OnPlayerLeftRoom?.Invoke(player);
    }

    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
        Debug.Log($"[GameNetworkManager] Shutdown: {shutdownReason}");
        _playerCount = 0;
        _spawnedBoats.Clear();
        CurrentRoom = null;
        RaceState = SimpleRaceState.Lobby;
        _countdownStarted = false;
        OnDisconnectedFromRoom?.Invoke();
    }

    // Required by INetworkRunnerCallbacks
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    public void OnSceneLoadDone(NetworkRunner runner) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
}
