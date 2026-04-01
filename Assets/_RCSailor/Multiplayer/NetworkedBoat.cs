using UnityEngine;
using Fusion;

/// <summary>
/// Networked wrapper for BoatController.
/// Syncs all visible boat state across the network.
/// The host runs physics; clients receive interpolated state.
/// Each player has input authority over their own boat.
/// </summary>
[RequireComponent(typeof(BoatController))]
public class NetworkedBoat : NetworkBehaviour
{
    // ── Synced State ───────────────────────────────────────────────────────
    [Networked] public float NetHeading { get; set; }
    [Networked] public float NetSpeedKnots { get; set; }
    [Networked] public float NetSailAngle { get; set; }
    [Networked] public float NetHeelAngle { get; set; }
    [Networked] public NetworkBool NetIsPenalized { get; set; }
    [Networked] public float NetPenaltyTime { get; set; }
    [Networked] public NetworkBool NetHasCrossedStart { get; set; }
    [Networked] public NetworkBool NetIsTacking { get; set; }
    [Networked] public NetworkBool NetIsGybing { get; set; }
    [Networked] public int NetFinishPosition { get; set; }
    [Networked] public float NetRaceTime { get; set; }
    [Networked] public NetworkBool NetDNF { get; set; }
    [Networked] public Vector3 NetPosition { get; set; }
    [Networked] public Quaternion NetRotation { get; set; }

    // ── Components ─────────────────────────────────────────────────────────
    private BoatController _boat;
    private AdminSettings _adminSettings;

    // ── Ghost / Visibility ─────────────────────────────────────────────────
    private Renderer[] _renderers;
    private float _ghostAlpha = 1f;
    private WindSystem _windSystem;


    public override void Spawned()
    {
        _boat = GetComponent<BoatController>();
        _adminSettings = Resources.Load<AdminSettings>("AdminSettings");
        _renderers = GetComponentsInChildren<Renderer>();
        _windSystem = FindFirstObjectByType<WindSystem>();

        Debug.Log($"[NetworkedBoat] Spawned. InputAuthority={HasInputAuthority}, StateAuthority={HasStateAuthority}, Id={Object.Id}, Position={transform.position}");

        if (!HasStateAuthority)
        {
            // Client: disable local physics for ALL boats.
            // Host drives all simulation; clients only display network-synced state via Render().
            // Without this, BoatController.Update() reads local keyboard on every boat,
            // making all boats move identically (the "same boat" bug).
            _boat.enabled = false;
            Debug.Log($"[NetworkedBoat] Disabled BoatController on client boat (Id={Object.Id})");
        }

        if (HasInputAuthority)
        {
            // This is our local boat — attach camera
            var cam = FindFirstObjectByType<RaceCameraController>();
            if (cam != null)
            {
                cam.target = transform;
                Debug.Log("[NetworkedBoat] Camera target set to our boat.");
            }
            else
            {
                // No camera controller in scene — create one on the main camera
                var mainCam = Camera.main;
                if (mainCam == null)
                {
                    var camGO = new GameObject("Main Camera");
                    mainCam = camGO.AddComponent<Camera>();
                    camGO.tag = "MainCamera";
                    camGO.AddComponent<AudioListener>();
                }
                cam = mainCam.GetComponent<RaceCameraController>();
                if (cam == null)
                    cam = mainCam.gameObject.AddComponent<RaceCameraController>();
                cam.target = transform;
                Debug.Log("[NetworkedBoat] Created RaceCameraController and set target.");
            }
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (HasStateAuthority)
        {
            if (HasInputAuthority)
            {
                // Local player on host: use local input directly (no network routing needed)
                _boat.useNetworkInput = false;
            }
            else
            {
                // Remote player's boat on host: apply their network input
                if (GetInput(out BoatInput input))
                {
                    ApplyInputToBoat(input);
                }
            }

            // Sync transform to network
            NetPosition = transform.position;
            NetRotation = transform.rotation;

            // Sync state from BoatController to network
            NetHeading = _boat.heading;
            NetSpeedKnots = _boat.currentSpeedKnots;
            NetSailAngle = _boat.currentSailAngle;
            NetHeelAngle = _boat.currentHeelAngle;
            NetIsPenalized = _boat.isPenalized;
            NetPenaltyTime = _boat.penaltyTimeRemaining;
            NetHasCrossedStart = _boat.hasCrossedStartLine;
            NetIsTacking = _boat.isTacking;
            NetIsGybing = _boat.isGybing;
        }
    }

    public override void Render()
    {
        if (!HasStateAuthority)
        {
            // Client: apply network state to local BoatController fields (for HUD display)
            _boat.heading = NetHeading;
            _boat.currentSpeedKnots = NetSpeedKnots;
            _boat.currentSailAngle = NetSailAngle;
            _boat.currentHeelAngle = NetHeelAngle;
            _boat.isPenalized = NetIsPenalized;
            _boat.penaltyTimeRemaining = NetPenaltyTime;
            _boat.hasCrossedStartLine = NetHasCrossedStart;
            _boat.isTacking = NetIsTacking;
            _boat.isGybing = NetIsGybing;

            // Apply synced position and rotation from host
            transform.position = NetPosition;
            transform.rotation = NetRotation;

            // Update visuals that BoatController.Update() normally handles
            // (since BoatController is disabled on client boats)
            UpdateClientVisuals();
        }

        // Ghost/visibility effect based on distance from local player
        UpdateVisibility();
    }

    /// <summary>
    /// Applies sail rotation and hull heel on client boats where BoatController is disabled.
    /// </summary>
    void UpdateClientVisuals()
    {
        // Hull heel
        if (_boat.hullTransform != null)
        {
            Vector3 hullEuler = _boat.hullTransform.localEulerAngles;
            hullEuler.z = -NetHeelAngle;
            _boat.hullTransform.localEulerAngles = hullEuler;
        }

        // Sail angle — determine which side based on heading vs wind
        if (_windSystem == null) _windSystem = FindFirstObjectByType<WindSystem>();
        if (_windSystem != null)
        {
            float windDir = _windSystem.GetWindDirectionAt(transform.position);
            float angleToWind = Mathf.DeltaAngle(NetHeading, windDir);
            float sideMultiplier = angleToWind > 0f ? 1f : -1f;

            if (_boat.mainSailPivot != null)
                _boat.mainSailPivot.localRotation = Quaternion.Euler(0f, NetSailAngle * sideMultiplier, 0f);

            if (_boat.jibPivot != null)
            {
                float jibOffset = _boat.boatDef != null ? _boat.boatDef.jibOffsetAngle : 8f;
                float jibAngle = Mathf.Max(5f, NetSailAngle - jibOffset);
                _boat.jibPivot.localRotation = Quaternion.Euler(0f, jibAngle * sideMultiplier, 0f);
            }
        }
    }

    void ApplyInputToBoat(BoatInput input)
    {
        // Feed network input into the BoatController
        // BoatController.Update() handles its own physics,
        // but we override the input sources here
        _boat.networkSteerInput = input.steerInput;
        _boat.networkTrimInput = input.trimInput;
        _boat.useNetworkInput = true;
    }

    void UpdateVisibility()
    {
        if (HasInputAuthority) return; // own boat always fully visible

        // Find our local boat for distance check
        if (_localBoatCache == null)
        {
            var allBoats = FindObjectsByType<NetworkedBoat>(FindObjectsSortMode.None);
            foreach (var b in allBoats)
            {
                if (b.HasInputAuthority) { _localBoatCache = b; break; }
            }
        }

        if (_localBoatCache == null) return; // haven't found local boat yet

        float dist = Vector3.Distance(transform.position, _localBoatCache.transform.position);
        float visRange = _adminSettings != null ? _adminSettings.boatVisibilityRange : 100f;
        float ghostRange = _adminSettings != null ? _adminSettings.boatGhostRange : 150f;

        float targetAlpha;
        if (dist <= visRange)
            targetAlpha = 1f;
        else if (dist <= ghostRange)
            targetAlpha = Mathf.Lerp(1f, 0.15f, (dist - visRange) / (ghostRange - visRange));
        else
            targetAlpha = 0.15f; // always at least faintly visible

        _ghostAlpha = Mathf.MoveTowards(_ghostAlpha, targetAlpha, Time.deltaTime * 3f);

        foreach (var r in _renderers)
        {
            if (r == null) continue;
            Color c = r.material.color;
            c.a = _ghostAlpha;
            r.material.color = c;
            r.enabled = true; // always keep renderers on
        }
    }

    private NetworkedBoat _localBoatCache;

    // ── Penalty RPC ───────────────────────────────────────────────────────

    // Persistent penalty info for HUD display (set by RPC, read by HUDDisplay)
    [HideInInspector] public string lastPenaltyRule;
    [HideInInspector] public float penaltyNotificationTimer;

    /// <summary>
    /// Broadcast from host to all clients when a boat is penalized.
    /// Each client checks "is this my boat?" to show the appropriate UI.
    /// </summary>
    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_Penalize(PlayerRef penalizedPlayer, string rule, float duration)
    {
        bool isMe = Object.InputAuthority == penalizedPlayer;

        lastPenaltyRule = rule;
        penaltyNotificationTimer = duration + 1f; // show notification slightly longer than penalty

        if (isMe)
        {
            Debug.Log($"[NetworkedBoat] YOU are penalized: {rule} ({duration}s)");
        }
        else
        {
            Debug.Log($"[NetworkedBoat] Player {penalizedPlayer.PlayerId} penalized: {rule}");
        }
    }

    // ── Public API for RaceStateManager ────────────────────────────────────

    public void SetFinishPosition(int position, float time)
    {
        NetFinishPosition = position;
        NetRaceTime = time;
    }

    public void SetDNF()
    {
        NetDNF = true;
    }
}
