using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// OnGUI lobby interface for multiplayer.
/// Shows room creation, quick-join, player list, countdown, and race results.
/// Consistent with the existing OnGUI HUD approach.
/// Supports Xbox controller: D-pad/left stick to navigate, A button to select.
/// </summary>
public class LobbyUI : MonoBehaviour
{
    private enum Screen { MainMenu, Lobby, Racing, Results }

    private Screen _screen = Screen.MainMenu;
    private string _roomName = "Race1";
    private Texture2D _bgTexture;
    private bool _ready;

    private GameNetworkManager _netManager;
    private AdminSettings _adminSettings;

    // Gamepad menu navigation
    private int _selectedButton;
    private int _buttonCount;
    private float _navCooldown;
    private bool _gamepadAPressed;

    void Start()
    {
        _adminSettings = Resources.Load<AdminSettings>("AdminSettings");
    }

    void Update()
    {
        if (_netManager == null)
            _netManager = GameNetworkManager.Instance;

        // Gamepad navigation
        UpdateGamepadNav();

        // Auto-switch screens based on connection and race state
        if (_netManager != null && _netManager.IsConnected)
        {
            switch (_netManager.RaceState)
            {
                case GameNetworkManager.SimpleRaceState.Lobby:
                    _screen = Screen.Lobby;
                    break;
                case GameNetworkManager.SimpleRaceState.Countdown:
                    _screen = Screen.Lobby; // lobby shows countdown
                    break;
                case GameNetworkManager.SimpleRaceState.Racing:
                    _screen = Screen.Racing;
                    break;
                case GameNetworkManager.SimpleRaceState.Finished:
                    _screen = Screen.Results;
                    break;
            }
        }
        else
        {
            if (_screen != Screen.MainMenu)
                _screen = Screen.MainMenu;
        }
    }

    void OnGUI()
    {
        if (!_ready)
        {
            _bgTexture = new Texture2D(1, 1);
            _bgTexture.SetPixel(0, 0, new Color(0, 0, 0, 0.8f));
            _bgTexture.Apply();
            _ready = true;
        }

        switch (_screen)
        {
            case Screen.MainMenu: DrawMainMenu(); break;
            case Screen.Lobby: DrawLobby(); break;
            case Screen.Racing: break; // HUD takes over
            case Screen.Results: DrawResults(); break;
        }
    }

    // ── Main Menu ──────────────────────────────────────────────────────────

    void DrawMainMenu()
    {
        float sw = UnityEngine.Screen.width;
        float sh = UnityEngine.Screen.height;
        float panelW = sw * 0.4f;
        float panelH = sh * 0.55f;
        float x = (sw - panelW) * 0.5f;
        float y = (sh - panelH) * 0.5f;

        GUI.DrawTexture(new Rect(x, y, panelW, panelH), _bgTexture);

        float cx = x + 20f;
        float cy = y + 15f;
        float lineH = sh * 0.045f;
        float btnW = panelW - 40f;
        float btnH = lineH * 1.1f;

        GUIStyle title = MakeStyle(sh * 0.04f, Color.white, TextAnchor.MiddleCenter);
        GUI.Label(new Rect(cx, cy, btnW, lineH), "RC SAILOR - MULTIPLAYER", title);
        cy += lineH * 1.8f;

        GUIStyle label = MakeStyle(sh * 0.022f, Color.white);
        GUI.Label(new Rect(cx, cy, 100, lineH), "Room:", label);
        _roomName = GUI.TextField(new Rect(cx + 80, cy, btnW - 80, btnH), _roomName);
        cy += lineH * 1.5f;

        // Difficulty selection
        var ps = PlayerSettings.Instance;
        string diffText = ps != null ? ps.difficulty.ToString() : "Beginner";
        GUI.Label(new Rect(cx, cy, btnW, lineH), $"Difficulty: {diffText}", label);
        cy += lineH * 1.5f;

        DifficultyLevel diff = ps != null ? ps.difficulty : DifficultyLevel.Beginner;

        _buttonCount = 3; // 3 buttons on main menu

        if (GamepadButton(new Rect(cx, cy, btnW, btnH), "QUICK JOIN", 0))
        {
            if (_netManager != null)
            {
                Debug.Log("[LobbyUI] Quick Join clicked");
                _netManager.QuickJoin(diff);
            }
            else
                Debug.LogWarning("[LobbyUI] NetManager is null!");
        }
        cy += lineH * 1.5f;

        if (GamepadButton(new Rect(cx, cy, btnW, btnH), $"HOST ROOM: {_roomName}", 1))
        {
            if (_netManager != null)
            {
                Debug.Log("[LobbyUI] Host Room clicked");
                _netManager.HostRoom(_roomName, diff);
            }
            else
                Debug.LogWarning("[LobbyUI] NetManager is null!");
        }
        cy += lineH * 1.5f;

        if (GamepadButton(new Rect(cx, cy, btnW, btnH), $"JOIN ROOM: {_roomName}", 2))
        {
            if (_netManager != null)
            {
                Debug.Log("[LobbyUI] Join Room clicked");
                _netManager.JoinRoom(_roomName, diff);
            }
            else
                Debug.LogWarning("[LobbyUI] NetManager is null!");
        }
        cy += lineH * 2f;

        GUIStyle hint = MakeStyle(sh * 0.018f, new Color(0.6f, 0.6f, 0.6f));
        int minPlayers = _adminSettings != null ? _adminSettings.minPlayersToStart : 2;
        int maxPlayers = _adminSettings != null ? _adminSettings.maxPlayersPerRace : 20;
        GUI.Label(new Rect(cx, cy, btnW, lineH), $"Players: {minPlayers}-{maxPlayers} | Matchmaking by difficulty", hint);
    }

    // ── Lobby ──────────────────────────────────────────────────────────────

    void DrawLobby()
    {
        float sw = UnityEngine.Screen.width;
        float sh = UnityEngine.Screen.height;
        float panelW = sw * 0.35f;
        float panelH = sh * 0.3f;
        float x = (sw - panelW) * 0.5f;
        float y = sh * 0.02f;

        GUI.DrawTexture(new Rect(x, y, panelW, panelH), _bgTexture);

        float cx = x + 15f;
        float cy = y + 10f;
        float lineH = sh * 0.04f;
        float btnW = panelW - 30f;

        GUIStyle title = MakeStyle(sh * 0.03f, Color.cyan, TextAnchor.MiddleCenter);
        int playerCount = _netManager != null ? _netManager.PlayerCount : 0;
        int minPlayers = _adminSettings != null ? _adminSettings.minPlayersToStart : 2;
        GUI.Label(new Rect(cx, cy, btnW, lineH), $"LOBBY — {playerCount} Players", title);
        cy += lineH * 1.3f;

        if (_netManager != null && _netManager.RaceState == GameNetworkManager.SimpleRaceState.Countdown)
        {
            GUIStyle countdown = MakeStyle(sh * 0.05f, Color.yellow, TextAnchor.MiddleCenter);
            GUI.Label(new Rect(cx, cy, btnW, lineH * 1.5f),
                $"RACE STARTS IN: {_netManager.CountdownTimer:F0}s", countdown);
            cy += lineH * 2f;
        }
        else
        {
            GUIStyle waiting = MakeStyle(sh * 0.022f, Color.white, TextAnchor.MiddleCenter);
            GUI.Label(new Rect(cx, cy, btnW, lineH),
                $"Waiting for {minPlayers} players to start...", waiting);
            cy += lineH * 1.5f;
        }

        string roomInfo = _netManager != null ? _netManager.CurrentRoom ?? "---" : "---";
        bool isHost = _netManager != null && _netManager.IsHost;
        GUIStyle info = MakeStyle(sh * 0.018f, new Color(0.7f, 0.7f, 0.7f));
        GUI.Label(new Rect(cx, cy, btnW, lineH), $"Room: {roomInfo} | {(isHost ? "HOST" : "CLIENT")}", info);
        cy += lineH * 1.3f;

        _buttonCount = 1;
        if (GamepadButton(new Rect(cx, cy, btnW, lineH), "LEAVE ROOM", 0))
        {
            if (_netManager != null) _netManager.LeaveRoom();
            _screen = Screen.MainMenu;
        }
    }

    // ── Results ────────────────────────────────────────────────────────────

    void DrawResults()
    {
        float sw = UnityEngine.Screen.width;
        float sh = UnityEngine.Screen.height;
        float panelW = sw * 0.45f;
        float panelH = sh * 0.5f;
        float x = (sw - panelW) * 0.5f;
        float y = (sh - panelH) * 0.5f;

        GUI.DrawTexture(new Rect(x, y, panelW, panelH), _bgTexture);

        float cx = x + 20f;
        float cy = y + 15f;
        float lineH = sh * 0.04f;
        float btnW = panelW - 40f;

        GUIStyle title = MakeStyle(sh * 0.035f, Color.yellow, TextAnchor.MiddleCenter);
        GUI.Label(new Rect(cx, cy, btnW, lineH), "RACE RESULTS", title);
        cy += lineH * 1.5f;

        var rsm = RaceStateManager.Instance;
        if (rsm != null)
        {
            GUIStyle row = MakeStyle(sh * 0.025f, Color.white);
            GUIStyle dnfRow = MakeStyle(sh * 0.025f, Color.red);

            foreach (var record in rsm.GetFinishRecords())
            {
                if (record.position > 0)
                {
                    GUI.Label(new Rect(cx, cy, btnW, lineH),
                        $"#{record.position}  Player {record.player.PlayerId}  —  {record.time:F1}s", row);
                }
                else
                {
                    GUI.Label(new Rect(cx, cy, btnW, lineH),
                        $"DNF  Player {record.player.PlayerId}", dnfRow);
                }
                cy += lineH;
            }
        }

        cy += lineH;
        _buttonCount = 1;
        if (GamepadButton(new Rect(cx, cy, btnW, lineH * 1.2f), "RETURN TO LOBBY", 0))
        {
            if (rsm != null && _netManager != null && _netManager.IsHost)
                rsm.ReturnToLobby();
            _screen = Screen.Lobby;
        }
    }

    GUIStyle MakeStyle(float size, Color color, TextAnchor align = TextAnchor.MiddleLeft)
    {
        GUIStyle s = new GUIStyle(GUI.skin.label);
        s.fontSize = (int)size;
        s.fontStyle = FontStyle.Bold;
        s.normal.textColor = color;
        s.alignment = align;
        return s;
    }

    // ── Gamepad Navigation ────────────────────────────────────────────────

    void UpdateGamepadNav()
    {
        var gp = Gamepad.current;
        if (gp == null) return;

        _navCooldown -= Time.deltaTime;

        // D-pad or left stick up/down to move selection
        float navY = 0f;
        if (gp.dpad.up.isPressed) navY = 1f;
        else if (gp.dpad.down.isPressed) navY = -1f;
        else navY = -gp.leftStick.ReadValue().y; // stick down = next

        if (Mathf.Abs(navY) > 0.5f && _navCooldown <= 0f)
        {
            _selectedButton += navY < 0f ? 1 : -1;
            _selectedButton = Mathf.Clamp(_selectedButton, 0, Mathf.Max(0, _buttonCount - 1));
            _navCooldown = 0.2f;
        }

        // A button press (single fire)
        _gamepadAPressed = gp.buttonSouth.wasPressedThisFrame;
    }

    /// <summary>
    /// Draws a button that supports both mouse click and gamepad A button.
    /// Call this instead of GUI.Button for menu items.
    /// </summary>
    bool GamepadButton(Rect rect, string text, int buttonIndex)
    {
        bool isSelected = (_selectedButton == buttonIndex) && Gamepad.current != null;

        if (isSelected)
        {
            // Draw highlight behind selected button
            if (_bgTexture != null)
            {
                var highlight = new Texture2D(1, 1);
                highlight.SetPixel(0, 0, new Color(0.3f, 0.5f, 1f, 0.4f));
                highlight.Apply();
                GUI.DrawTexture(rect, highlight);
            }
        }

        bool clicked = GUI.Button(rect, text);
        bool gamepadActivated = isSelected && _gamepadAPressed;

        return clicked || gamepadActivated;
    }
}
