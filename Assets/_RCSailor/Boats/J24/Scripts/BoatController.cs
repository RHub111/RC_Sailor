using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Core boat physics controller for RC Sailor.
/// Handles steering (A/D or mouse), sail trim (W/S or scroll wheel),
/// wind response, heel with over-heel penalty, and tack/gybe quality.
/// Attach this to the root boat GameObject.
/// </summary>
public class BoatController : MonoBehaviour
{
    [Header("Boat Definition")]
    public BoatDefinition boatDef;

    [Header("Sail Transforms")]
    public Transform mainSailPivot;
    public Transform jibPivot;
    public Transform hullTransform;

    // ── Runtime state (public for HUD) ──────────────────────────────────────
    [HideInInspector] public float currentSpeedKnots;
    [HideInInspector] public float currentHeelAngle;
    [HideInInspector] public float currentSailAngle;
    [HideInInspector] public bool isPenalized;
    [HideInInspector] public float penaltyTimeRemaining;
    [HideInInspector] public float heading;
    [HideInInspector] public bool isTacking;
    [HideInInspector] public bool isGybing;
    [HideInInspector] public bool hasCrossedStartLine;

    // Network input (set by NetworkedBoat when in multiplayer)
    [HideInInspector] public bool useNetworkInput;
    [HideInInspector] public float networkSteerInput;
    [HideInInspector] public float networkTrimInput;

    // Internal
    private float _momentum;
    private float _maneuverTimer;
    private float _preManeuverSpeed;
    private float _currentSteerAmount; // 0-1 absolute rudder deflection this frame
    private WindSystem _windSystem;
    private AdminSettings _adminSettings;

    private const float KnotsToUnits = 0.514f;

    void Start()
    {
        _windSystem = FindFirstObjectByType<WindSystem>();
        _adminSettings = Resources.Load<AdminSettings>("AdminSettings");

        if (_windSystem == null) Debug.LogWarning("[BoatController] WindSystem not found!");
        if (_adminSettings == null) Debug.LogWarning("[BoatController] AdminSettings not found in Resources!");

        // Create default BoatDefinition if none assigned (e.g. network-spawned boats)
        if (boatDef == null)
        {
            boatDef = ScriptableObject.CreateInstance<BoatDefinition>();
            Debug.Log("[BoatController] Using default J/24 boat definition.");
        }

        heading = transform.eulerAngles.y;
        currentSailAngle = GetSailMaxAngle();
        _momentum = 1f; // start ready to sail
    }

    void Update()
    {
        // Retry finding WindSystem if not found at Start (network-spawned boats)
        if (_windSystem == null)
            _windSystem = FindFirstObjectByType<WindSystem>();

        if (isPenalized)
        {
            HandlePenalty();
            return;
        }

        HandleSteering();
        HandleSailTrim();
        UpdatePhysics();
        UpdateVisuals();
    }

    // ── Settings Helpers ────────────────────────────────────────────────────

    float GetSailMaxAngle()
    {
        var ps = PlayerSettings.Instance;
        if (ps != null) return ps.sailMaxAngle;
        return boatDef != null ? boatDef.mainSailMaxAngle : 85f;
    }

    float GetSailMinAngle()
    {
        var ps = PlayerSettings.Instance;
        if (ps != null) return ps.sailMinAngle;
        return boatDef != null ? boatDef.mainSailMinAngle : 5f;
    }

    float GetJibOffset()
    {
        var ps = PlayerSettings.Instance;
        if (ps != null) return ps.jibOffset;
        return boatDef != null ? boatDef.jibOffsetAngle : 8f;
    }

    bool UseMouseSteering()
    {
        var ps = PlayerSettings.Instance;
        return ps != null && ps.useMouseSteering;
    }

    bool InvertSteering()
    {
        var ps = PlayerSettings.Instance;
        return ps != null && ps.invertSteering;
    }

    // ── Steering ────────────────────────────────────────────────────────────

    void HandleSteering()
    {
        float steerInput;

        if (useNetworkInput)
        {
            // Multiplayer: input comes from NetworkedBoat
            steerInput = networkSteerInput;
        }
        else
        {
            // Singleplayer: read local input
            steerInput = GetKeyboardSteerInput();
            if (UseMouseSteering())
            {
                steerInput += GetMouseSteerInput();
            }
            steerInput += GetGamepadSteerInput();
            steerInput = Mathf.Clamp(steerInput, -1f, 1f);
        }

        // Track rudder deflection for drag calculation
        _currentSteerAmount = Mathf.Abs(steerInput);

        if (steerInput != 0f)
        {
            float turnRate = boatDef != null ? boatDef.turnRate : 45f;

            // Rudder only works with water flow — turn rate scales with speed
            float maxSpeed = boatDef != null ? boatDef.maxSpeedKnots : 7.5f;
            float speedFraction = Mathf.Clamp01(currentSpeedKnots / maxSpeed);
            float steeringEffectiveness = speedFraction; // linear: 25% speed = 25% turning, 50% speed = 50% turning
            float turnAmount = turnRate * steerInput * steeringEffectiveness * Time.deltaTime;

            float windDir = GetWindDirection();
            float oldAngleToWind = Mathf.DeltaAngle(heading, windDir);
            heading += turnAmount;
            float newAngleToWind = Mathf.DeltaAngle(heading, windDir);

            // Detect tack: crossing head-to-wind
            if (!isTacking && Mathf.Sign(oldAngleToWind) != Mathf.Sign(newAngleToWind)
                && Mathf.Abs(oldAngleToWind) < 45f)
            {
                StartTack(Mathf.Abs(oldAngleToWind));
            }

            // Detect gybe: crossing dead downwind
            float oldRunAngle = Mathf.DeltaAngle(heading - turnAmount, windDir + 180f);
            float newRunAngle = Mathf.DeltaAngle(heading, windDir + 180f);
            if (!isGybing && Mathf.Sign(oldRunAngle) != Mathf.Sign(newRunAngle)
                && Mathf.Abs(oldRunAngle) < 30f)
            {
                StartGybe(Mathf.Abs(oldRunAngle));
            }
        }

        transform.rotation = Quaternion.Euler(0f, heading, 0f);
    }

    float GetKeyboardSteerInput()
    {
        var kb = Keyboard.current;
        if (kb == null) return 0f;

        float input = 0f;
        bool invert = InvertSteering();
        if (kb.aKey.isPressed) input = invert ? 1f : -1f;
        if (kb.dKey.isPressed) input = invert ? -1f : 1f;
        return input;
    }

    float GetMouseSteerInput()
    {
        var mouse = Mouse.current;
        if (mouse == null) return 0f;

        float mouseX = mouse.delta.ReadValue().x;
        float sensitivity = 0.05f;
        float input = Mathf.Clamp(mouseX * sensitivity, -1f, 1f);
        return InvertSteering() ? -input : input;
    }

    // ── Tack & Gybe (quality-based) ────────────────────────────────────────

    void StartTack(float entryAngleToWind)
    {
        isTacking = true;
        _preManeuverSpeed = currentSpeedKnots;

        float duration = _adminSettings != null ? _adminSettings.tackDurationSeconds : 1.5f;
        _maneuverTimer = duration;

        // Tack quality: entering at ~35-45 degrees to wind with good speed = good tack
        float idealEntry = 40f;
        float entryQuality = 1f - Mathf.Clamp01(Mathf.Abs(entryAngleToWind - idealEntry) / 30f);
        float maxSpeed = boatDef != null ? boatDef.maxSpeedKnots : 7.5f;
        float speedQuality = Mathf.Clamp01(_preManeuverSpeed / maxSpeed);
        float tackQuality = (entryQuality + speedQuality) * 0.5f;

        // Wind speed effect: higher wind = more forgiving (boat recovers faster)
        float windSpeed = _windSystem != null ? _windSystem.GetWindSpeedAt(transform.position) : 10f;
        float windEffect = _adminSettings != null ? _adminSettings.windSpeedTackEffect : 0.5f;
        float windBonus = Mathf.Lerp(0f, 0.15f, (windSpeed / 15f) * windEffect);

        float perfectMom = _adminSettings != null ? _adminSettings.perfectTackMomentum : 0.85f;
        float badMom = _adminSettings != null ? _adminSettings.badTackMomentum : 0.35f;

        float momentumRetention = Mathf.Lerp(badMom, perfectMom, tackQuality) + windBonus;
        _momentum *= Mathf.Clamp01(momentumRetention);
    }

    void StartGybe(float entryAngleToRun)
    {
        isGybing = true;
        _preManeuverSpeed = currentSpeedKnots;

        float duration = _adminSettings != null ? _adminSettings.gybeDurationSeconds : 0.8f;
        _maneuverTimer = duration;

        // Gybe quality: smooth entry near dead downwind = good gybe
        float gybeQuality = 1f - Mathf.Clamp01(entryAngleToRun / 25f);
        float maxSpeed = boatDef != null ? boatDef.maxSpeedKnots : 7.5f;
        float speedQuality = Mathf.Clamp01(_preManeuverSpeed / maxSpeed);
        float quality = (gybeQuality + speedQuality) * 0.5f;

        float windSpeed = _windSystem != null ? _windSystem.GetWindSpeedAt(transform.position) : 10f;
        float windEffect = _adminSettings != null ? _adminSettings.windSpeedTackEffect : 0.5f;
        // In gybes, more wind = more dangerous (opposite of tack)
        float windPenalty = Mathf.Lerp(0f, -0.15f, (windSpeed / 15f) * windEffect);

        float perfectMom = _adminSettings != null ? _adminSettings.perfectGybeMomentum : 0.9f;
        float badMom = _adminSettings != null ? _adminSettings.badGybeMomentum : 0.4f;

        float momentumRetention = Mathf.Lerp(badMom, perfectMom, quality) + windPenalty;
        _momentum *= Mathf.Clamp01(momentumRetention);
    }

    // ── Sail Trim ───────────────────────────────────────────────────────────

    void HandleSailTrim()
    {
        float trimInput;

        if (useNetworkInput)
        {
            trimInput = networkTrimInput;
        }
        else
        {
            trimInput = 0f;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed) trimInput += 1f;
                if (kb.sKey.isPressed) trimInput -= 1f;
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (scrollY > 0.5f) trimInput += 5f;
                else if (scrollY < -0.5f) trimInput -= 5f;
            }

            trimInput += GetGamepadTrimInput();
        }

        float sailMin = GetSailMinAngle();
        float sailMax = GetSailMaxAngle();
        float trimSpeed = boatDef != null ? boatDef.sailTrimSpeed : 40f;

        if (trimInput != 0f)
        {
            currentSailAngle += trimInput * trimSpeed * Time.deltaTime;
            currentSailAngle = Mathf.Clamp(currentSailAngle, sailMin, sailMax);
        }

        // Determine which side the sails go based on wind
        float windDir = GetWindDirection();
        float angleToWind = Mathf.DeltaAngle(heading, windDir);
        float sideMultiplier = angleToWind > 0f ? 1f : -1f;

        if (mainSailPivot != null)
            mainSailPivot.localRotation = Quaternion.Euler(0f, currentSailAngle * sideMultiplier, 0f);

        if (jibPivot != null)
        {
            float jibAngle = Mathf.Max(sailMin, currentSailAngle - GetJibOffset());
            jibPivot.localRotation = Quaternion.Euler(0f, jibAngle * sideMultiplier, 0f);
        }
    }

    // ── Physics ─────────────────────────────────────────────────────────────

    void UpdatePhysics()
    {
        // Handle maneuver timer
        if (isTacking || isGybing)
        {
            _maneuverTimer -= Time.deltaTime;
            if (_maneuverTimer <= 0f)
            {
                isTacking = false;
                isGybing = false;
            }
        }

        float windSpeedKnots = _windSystem != null ? _windSystem.GetWindSpeedAt(transform.position) : 10f;
        float windDir = GetWindDirection();
        float angleToWind = Mathf.Abs(Mathf.DeltaAngle(heading, windDir));

        float sailEfficiency = CalculateSailEfficiency(angleToWind);
        float maxSpeed = boatDef != null ? boatDef.maxSpeedKnots : 7.5f;
        float targetSpeed = maxSpeed * sailEfficiency * (windSpeedKnots / 10f);
        targetSpeed = Mathf.Min(targetSpeed, maxSpeed);

        // Apply over-heel speed penalty
        float heelPenalty = CalculateOverHeelPenalty();
        targetSpeed *= heelPenalty;

        // Rudder drag — deflected rudder acts as a brake
        // A boat sailing straight will always beat one constantly steering
        float rudderDrag = _adminSettings != null ? _adminSettings.rudderDragStrength : 0.15f;
        float rudderPenalty = 1f - (_currentSteerAmount * rudderDrag);
        targetSpeed *= rudderPenalty;

        // Boat coasts to a stop gradually (allows tacking through the maneuver)
        float accelRate = boatDef != null ? boatDef.accelerationRate : 0.8f;
        float rate;
        if (targetSpeed * _momentum >= currentSpeedKnots)
        {
            // Accelerating — moderate ramp up
            rate = accelRate * 3f;
        }
        else
        {
            // Decelerating — slow coast down (like real boat momentum through water)
            rate = accelRate * 0.8f;
        }

        currentSpeedKnots = Mathf.MoveTowards(
            currentSpeedKnots,
            targetSpeed * _momentum,
            rate * Time.deltaTime
        );

        // After crossing the start line, boat never fully stops
        if (hasCrossedStartLine)
        {
            currentSpeedKnots = Mathf.Max(currentSpeedKnots, 0.1f);
        }

        // Recover momentum after maneuver
        _momentum = Mathf.MoveTowards(_momentum, 1f, Time.deltaTime * 0.3f);

        // Apply tidal current
        Vector3 currentOffset = GetTidalCurrentOffset();

        // Move boat forward + current
        float speedUnits = currentSpeedKnots * KnotsToUnits;
        transform.position += transform.forward * speedUnits * Time.deltaTime + currentOffset * Time.deltaTime;

        // Update heel — dramatic and realistic
        float maxHeel = boatDef != null ? boatDef.maxHeelAngle : 22f;
        float windPressure = Mathf.Clamp01(windSpeedKnots / 15f);
        float sailLoad = Mathf.Clamp01(1f - (currentSailAngle / GetSailMaxAngle()));
        float targetHeel = maxHeel * (currentSpeedKnots / Mathf.Max(0.1f, maxSpeed)) * windPressure * (0.5f + sailLoad * 0.5f);
        targetHeel = Mathf.Clamp(targetHeel, 0f, maxHeel);

        float windSide = Mathf.DeltaAngle(heading, windDir) > 0f ? 1f : -1f;
        float heelResponse = boatDef != null ? boatDef.heelResponseRate : 1.5f;
        currentHeelAngle = Mathf.MoveTowards(currentHeelAngle, targetHeel * windSide,
            heelResponse * Time.deltaTime * 10f);
    }

    float CalculateOverHeelPenalty()
    {
        float absHeel = Mathf.Abs(currentHeelAngle);
        float threshold = _adminSettings != null ? _adminSettings.overHeelThresholdDegrees : 18f;

        if (absHeel <= threshold) return 1f;

        float maxHeel = boatDef != null ? boatDef.maxHeelAngle : 22f;
        if (maxHeel <= threshold) return 1f;

        float overHeelFraction = Mathf.Clamp01((absHeel - threshold) / (maxHeel - threshold));
        float curve = _adminSettings != null ? _adminSettings.overHeelPenaltyCurve : 2f;
        float minSpeed = _adminSettings != null ? _adminSettings.overHeelSpeedPenalty : 0.4f;

        float penalty = 1f - Mathf.Pow(overHeelFraction, curve) * (1f - minSpeed);
        return Mathf.Clamp01(penalty);
    }

    /// <summary>
    /// Returns 0-1 efficiency based on angle to wind and sail trim.
    /// Sails fully eased out produce very little power (boat can stop).
    /// Heading into the wind produces zero power (in irons).
    /// </summary>
    float CalculateSailEfficiency(float angleToWind)
    {
        float sailMin = GetSailMinAngle();
        float sailMax = GetSailMaxAngle();
        float trimNormalized = Mathf.InverseLerp(sailMin, sailMax, currentSailAngle);

        float idealTrim;
        float baseEfficiency;

        if (angleToWind < 30f)       { baseEfficiency = 0f;    idealTrim = 0.1f; }  // in irons
        else if (angleToWind < 60f)  { baseEfficiency = 0.85f; idealTrim = 0.2f; }  // close hauled
        else if (angleToWind < 100f) { baseEfficiency = 1.0f;  idealTrim = 0.45f; } // beam reach
        else if (angleToWind < 150f) { baseEfficiency = 0.9f;  idealTrim = 0.7f; }  // broad reach
        else                         { baseEfficiency = 0.75f; idealTrim = 0.9f; }  // run

        // Trim error — how far off from ideal
        float trimError = Mathf.Abs(trimNormalized - idealTrim);

        // Get forgiveness from difficulty
        float forgiveness = 0.5f;
        var ps = PlayerSettings.Instance;
        if (ps != null && _adminSettings != null)
        {
            forgiveness = DifficultyConfig.GetTrimForgiveness(ps.difficulty, _adminSettings);
        }

        // Higher forgiveness = wider acceptable trim range
        float penaltyScale = Mathf.Lerp(1.5f, 0.5f, forgiveness);
        float trimPenalty = 1f - (trimError * penaltyScale);
        trimPenalty = Mathf.Clamp01(trimPenalty);

        // Sails fully eased out = luffing = very little power regardless of angle
        // This lets players stop by easing sails all the way out
        float luffingFactor = 1f;
        if (trimNormalized > 0.85f)
        {
            // Sails past 85% eased → rapidly lose power
            luffingFactor = Mathf.Lerp(1f, 0f, (trimNormalized - 0.85f) / 0.15f);
        }

        return baseEfficiency * trimPenalty * luffingFactor;
    }

    // ── Tidal Current ───────────────────────────────────────────────────────

    Vector3 GetTidalCurrentOffset()
    {
        if (_adminSettings == null) return Vector3.zero;

        var windSettings = _windSystem != null ? _windSystem.settings : null;
        if (windSettings == null || !windSettings.enableTidalCurrent) return Vector3.zero;

        float currentSpeed = _adminSettings.tidalCurrentSpeedKnots;

        // Variable current for intermediate+
        var ps = PlayerSettings.Instance;
        DifficultyLevel diff = ps != null ? ps.difficulty : DifficultyLevel.Beginner;

        if (DifficultyConfig.VariableTidalCurrent(diff))
        {
            float distFromCenter = new Vector2(transform.position.x, transform.position.z).magnitude;
            float shoreProximity = Mathf.Clamp01(1f - (distFromCenter / 150f));
            currentSpeed *= Mathf.Lerp(1f, _adminSettings.shoreCurrentMultiplier, shoreProximity);
        }

        float dirRad = _adminSettings.tidalCurrentDirectionDegrees * Mathf.Deg2Rad;
        Vector3 currentDir = new Vector3(Mathf.Sin(dirRad), 0f, Mathf.Cos(dirRad));
        return currentDir * currentSpeed * KnotsToUnits;
    }

    // ── Visuals ─────────────────────────────────────────────────────────────

    void UpdateVisuals()
    {
        if (hullTransform != null)
        {
            Vector3 hullEuler = hullTransform.localEulerAngles;
            hullEuler.z = -currentHeelAngle;
            hullTransform.localEulerAngles = hullEuler;
        }
    }

    // ── Penalties ───────────────────────────────────────────────────────────

    public void ApplyPenalty(float seconds)
    {
        isPenalized = true;
        penaltyTimeRemaining = seconds;
        currentSpeedKnots = 0f;
    }

    void HandlePenalty()
    {
        penaltyTimeRemaining -= Time.deltaTime;
        currentSpeedKnots = 0f;
        if (penaltyTimeRemaining <= 0f)
        {
            isPenalized = false;
            penaltyTimeRemaining = 0f;
        }
    }

    // ── Gamepad Input ──────────────────────────────────────────────────────

    float GetGamepadSteerInput()
    {
        var gamepad = UnityEngine.InputSystem.Gamepad.current;
        if (gamepad == null) return 0f;

        // Right stick X axis = steering
        float input = gamepad.rightStick.ReadValue().x;
        return InvertSteering() ? -input : input;
    }

    float GetGamepadTrimInput()
    {
        var gamepad = UnityEngine.InputSystem.Gamepad.current;
        if (gamepad == null) return 0f;

        // Left stick Y axis = sail trim (up = trim out, down = trim in)
        float y = gamepad.leftStick.ReadValue().y;
        return y; // positive = out, negative = in
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    float GetWindDirection()
    {
        return _windSystem != null ? _windSystem.GetWindDirectionAt(transform.position) : 0f;
    }
}
