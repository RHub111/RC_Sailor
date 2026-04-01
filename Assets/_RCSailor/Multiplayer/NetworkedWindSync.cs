using System.Collections.Generic;
using UnityEngine;
using Fusion;

/// <summary>
/// Syncs wind state from host to all clients so everyone sees the same wind.
/// Host runs the WindSystem simulation; clients receive the authoritative state.
/// Gust patches and pressure zones are synced as networked arrays.
/// </summary>
public class NetworkedWindSync : NetworkBehaviour
{
    private const int MaxGusts = 8;
    private const int MaxPressureZones = 6;

    // ── Synced base wind ───────────────────────────────────────────────────
    [Networked] public float NetWindDirection { get; set; }
    [Networked] public float NetWindSpeed { get; set; }
    [Networked] public NetworkBool NetStormActive { get; set; }

    // ── Synced gust data (flattened — Fusion doesn't support nested structs well) ──
    [Networked, Capacity(MaxGusts)] public NetworkArray<float> GustX => default;
    [Networked, Capacity(MaxGusts)] public NetworkArray<float> GustZ => default;
    [Networked, Capacity(MaxGusts)] public NetworkArray<float> GustRadius => default;
    [Networked, Capacity(MaxGusts)] public NetworkArray<float> GustSpeedBoost => default;
    [Networked, Capacity(MaxGusts)] public NetworkArray<float> GustDirShift => default;
    [Networked] public int GustCount { get; set; }

    // ── Synced pressure zone data ──────────────────────────────────────────
    [Networked, Capacity(MaxPressureZones)] public NetworkArray<float> PressureX => default;
    [Networked, Capacity(MaxPressureZones)] public NetworkArray<float> PressureZ => default;
    [Networked, Capacity(MaxPressureZones)] public NetworkArray<float> PressureRadius => default;
    [Networked, Capacity(MaxPressureZones)] public NetworkArray<float> PressureSpeedMod => default;
    [Networked] public int PressureCount { get; set; }

    private WindSystem _windSystem;

    public override void Spawned()
    {
        _windSystem = FindFirstObjectByType<WindSystem>();

        if (!HasStateAuthority && _windSystem != null)
        {
            // Clients: disable local wind simulation — we'll override with network data
            _windSystem.enabled = false;
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (HasStateAuthority)
        {
            // Host: push local wind state to network
            SyncFromHost();
        }
        else
        {
            // Client: apply network state to local wind system
            SyncToClient();
        }
    }

    void SyncFromHost()
    {
        if (_windSystem == null) return;

        NetWindDirection = _windSystem.BaseDirection;
        NetWindSpeed = _windSystem.BaseSpeed;
        NetStormActive = _windSystem.IsStormActive;

        // Sync gust patches
        var gusts = _windSystem.ActiveGustPatches;
        int gustCount = Mathf.Min(gusts.Count, MaxGusts);
        GustCount = gustCount;

        for (int i = 0; i < gustCount; i++)
        {
            GustX.Set(i, gusts[i].position.x);
            GustZ.Set(i, gusts[i].position.z);
            GustRadius.Set(i, gusts[i].radius);
            GustSpeedBoost.Set(i, gusts[i].speedBoost);
            GustDirShift.Set(i, gusts[i].directionShift);
        }

        // Sync pressure zones
        var zones = _windSystem.ActivePressureZones;
        int pressureCount = Mathf.Min(zones.Count, MaxPressureZones);
        PressureCount = pressureCount;

        for (int i = 0; i < pressureCount; i++)
        {
            PressureX.Set(i, zones[i].position.x);
            PressureZ.Set(i, zones[i].position.z);
            PressureRadius.Set(i, zones[i].radius);
            PressureSpeedMod.Set(i, zones[i].speedModifier);
        }
    }

    void SyncToClient()
    {
        if (_windSystem == null) return;

        // Override wind system's public state for client-side queries
        _windSystem.SetNetworkState(NetWindDirection, NetWindSpeed, NetStormActive);

        // Rebuild gust patches from network data
        var gusts = new List<GustPatch>();
        for (int i = 0; i < GustCount; i++)
        {
            gusts.Add(new GustPatch
            {
                position = new Vector3(GustX[i], 0f, GustZ[i]),
                radius = GustRadius[i],
                speedBoost = GustSpeedBoost[i],
                directionShift = GustDirShift[i],
                lifetime = 999f, // kept alive by host sync
                maxLifetime = 999f,
                driftDirection = Vector3.zero // not needed on client
            });
        }
        _windSystem.SetNetworkGustPatches(gusts);

        // Rebuild pressure zones
        var zones = new List<PressureZone>();
        for (int i = 0; i < PressureCount; i++)
        {
            zones.Add(new PressureZone
            {
                position = new Vector3(PressureX[i], 0f, PressureZ[i]),
                radius = PressureRadius[i],
                speedModifier = PressureSpeedMod[i],
                lifetime = 999f,
                driftSpeed = 0f
            });
        }
        _windSystem.SetNetworkPressureZones(zones);
    }
}
