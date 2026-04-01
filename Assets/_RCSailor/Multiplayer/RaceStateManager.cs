using System.Collections.Generic;
using UnityEngine;
using Fusion;

/// <summary>
/// Manages the race lifecycle across the network.
/// States: Lobby → Countdown → Racing → Finished
/// Host-authoritative: only the host advances state.
/// </summary>
public class RaceStateManager : NetworkBehaviour
{
    public enum RaceState { Lobby, Countdown, Racing, Finished }

    // ── Synced State ───────────────────────────────────────────────────────
    [Networked] public RaceState CurrentState { get; set; }
    [Networked] public float CountdownTimer { get; set; }
    [Networked] public float RaceTimer { get; set; }
    [Networked] public int FinisherCount { get; set; }

    // ── Local ──────────────────────────────────────────────────────────────
    private AdminSettings _adminSettings;
    private int _connectedPlayers;
    private List<FinishRecord> _finishRecords = new List<FinishRecord>();

    // Events for UI
    public static RaceStateManager Instance { get; private set; }

    public override void Spawned()
    {
        Instance = this;
        _adminSettings = Resources.Load<AdminSettings>("AdminSettings");

        if (HasStateAuthority)
        {
            CurrentState = RaceState.Lobby;
            CountdownTimer = 0f;
            RaceTimer = 0f;
            FinisherCount = 0;
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority) return;

        switch (CurrentState)
        {
            case RaceState.Lobby:
                UpdateLobby();
                break;
            case RaceState.Countdown:
                UpdateCountdown();
                break;
            case RaceState.Racing:
                UpdateRacing();
                break;
            case RaceState.Finished:
                break;
        }
    }

    // ── State Updates (Host only) ──────────────────────────────────────────

    void UpdateLobby()
    {
        _connectedPlayers = GameNetworkManager.Instance != null ? GameNetworkManager.Instance.PlayerCount : 0;
        int minPlayers = _adminSettings != null ? _adminSettings.minPlayersToStart : 2;

        if (_connectedPlayers >= minPlayers)
        {
            float countdown = _adminSettings != null ? _adminSettings.raceCountdownSeconds : 30f;
            CountdownTimer = countdown;
            CurrentState = RaceState.Countdown;
            Debug.Log($"[RaceStateManager] Min players ({minPlayers}) reached. Countdown: {countdown}s");
        }
    }

    void UpdateCountdown()
    {
        CountdownTimer -= Runner.DeltaTime;

        if (CountdownTimer <= 0f)
        {
            CountdownTimer = 0f;
            RaceTimer = 0f;
            CurrentState = RaceState.Racing;
            Debug.Log("[RaceStateManager] Race started!");

            // Enable all boats to cross start line
            EnableAllBoats();
        }
    }

    void UpdateRacing()
    {
        RaceTimer += Runner.DeltaTime;

        // Check if all players finished or DNF
        int totalBoats = GameNetworkManager.Instance != null ? GameNetworkManager.Instance.PlayerCount : 0;
        if (FinisherCount >= totalBoats && totalBoats > 0)
        {
            CurrentState = RaceState.Finished;
            Debug.Log("[RaceStateManager] Race finished! All boats accounted for.");
        }
    }

    // ── Public API ─────────────────────────────────────────────────────────

    /// <summary>Called when a boat crosses the finish line (host only).</summary>
    public void RecordFinish(PlayerRef player, float raceTime)
    {
        if (!HasStateAuthority) return;

        FinisherCount++;
        _finishRecords.Add(new FinishRecord
        {
            player = player,
            position = FinisherCount,
            time = raceTime
        });

        // Update the boat's networked finish data
        foreach (var obj in Runner.GetAllNetworkObjects())
        {
            var nb = obj.GetComponent<NetworkedBoat>();
            if (nb != null && obj.InputAuthority == player)
            {
                nb.SetFinishPosition(FinisherCount, raceTime);
                break;
            }
        }

        Debug.Log($"[RaceStateManager] Player {player.PlayerId} finished in position {FinisherCount}, time: {raceTime:F1}s");
    }

    /// <summary>Called when a player disconnects or is marked DNF.</summary>
    public void RecordDNF(PlayerRef player)
    {
        if (!HasStateAuthority) return;

        FinisherCount++;
        _finishRecords.Add(new FinishRecord
        {
            player = player,
            position = -1, // DNF
            time = -1f
        });

        foreach (var obj in Runner.GetAllNetworkObjects())
        {
            var nb = obj.GetComponent<NetworkedBoat>();
            if (nb != null && obj.InputAuthority == player)
            {
                nb.SetDNF();
                break;
            }
        }
    }

    /// <summary>Force restart from lobby (host only).</summary>
    public void ReturnToLobby()
    {
        if (!HasStateAuthority) return;

        CurrentState = RaceState.Lobby;
        CountdownTimer = 0f;
        RaceTimer = 0f;
        FinisherCount = 0;
        _finishRecords.Clear();
    }

    public List<FinishRecord> GetFinishRecords() => _finishRecords;

    void EnableAllBoats()
    {
        foreach (var obj in Runner.GetAllNetworkObjects())
        {
            var nb = obj.GetComponent<NetworkedBoat>();
            if (nb != null)
            {
                nb.NetHasCrossedStart = true;
            }
        }
    }

    // ── Data ───────────────────────────────────────────────────────────────

    public struct FinishRecord
    {
        public PlayerRef player;
        public int position;
        public float time;
    }
}
