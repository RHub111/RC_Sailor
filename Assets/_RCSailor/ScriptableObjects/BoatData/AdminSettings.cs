using UnityEngine;

/// <summary>
/// Master admin configuration asset. Only one exists in the project.
/// The admin (game owner) controls all race and game parameters here.
/// </summary>
[CreateAssetMenu(fileName = "AdminSettings", menuName = "RCSailor/Admin Settings")]
public class AdminSettings : ScriptableObject
{
    [Header("Race Setup")]
    [Tooltip("Maximum players allowed in a single race")]
    [Range(2, 20)] public int maxPlayersPerRace = 20;
    [Tooltip("Seconds to wait for full lobby before starting with fewer players")]
    [Range(5f, 120f)] public float matchmakingWaitSeconds = 30f;
    [Tooltip("Minimum players needed to start a race")]
    [Range(2, 20)] public int minPlayersToStart = 2;
    [Tooltip("Race countdown duration in seconds after min players reached")]
    [Range(10f, 60f)] public float raceCountdownSeconds = 30f;

    [Header("Penalties")]
    [Tooltip("Penalty duration (seconds) for boat-on-boat foul")]
    [Range(1f, 30f)] public float boatFoulPenaltySeconds = 5f;
    [Tooltip("Penalty duration (seconds) for hitting a buoy")]
    [Range(1f, 30f)] public float buoyHitPenaltySeconds = 3f;

    [Header("Sail Limits (applied to all boats unless overridden per boat)")]
    [Tooltip("Maximum degrees sails can be eased out (overrides boat definition if set)")]
    [Range(0f, 90f)] public float globalSailMaxAngle = 85f;
    [Tooltip("Minimum degrees sails can be trimmed in")]
    [Range(0f, 30f)] public float globalSailMinAngle = 5f;
    [Tooltip("Offset of jib vs main when trimming in (degrees). User can adjust within this limit.")]
    [Range(0f, 20f)] public float jibOffsetMaxAllowed = 15f;

    // ── Rudder Drag ──────────────────────────────────────────────────────────
    [Header("Rudder Effect")]
    [Tooltip("Speed penalty multiplier when rudder is fully deflected (0 = no drag, 1 = maximum drag). A boat sailing straight beats one constantly steering.")]
    [Range(0f, 1f)] public float rudderDragStrength = 0.15f;

    // ── Heel & Over-Heel ────────────────────────────────────────────────────
    [Header("Heel Physics")]
    [Tooltip("Maximum heel angle before speed penalty kicks in")]
    [Range(10f, 35f)] public float overHeelThresholdDegrees = 18f;
    [Tooltip("Speed penalty multiplier when fully over-heeled (0 = stopped, 1 = no penalty)")]
    [Range(0f, 1f)] public float overHeelSpeedPenalty = 0.4f;
    [Tooltip("How aggressively over-heel penalty scales (higher = sharper penalty curve)")]
    [Range(1f, 5f)] public float overHeelPenaltyCurve = 2f;

    // ── Tack & Gybe ────────────────────────────────────────────────────────
    [Header("Tack & Gybe")]
    [Tooltip("Base momentum retained during a perfect tack (1 = no loss)")]
    [Range(0.3f, 1f)] public float perfectTackMomentum = 0.85f;
    [Tooltip("Momentum retained during a bad tack (1 = no loss)")]
    [Range(0.1f, 0.8f)] public float badTackMomentum = 0.35f;
    [Tooltip("Duration of a tack in seconds")]
    [Range(0.5f, 4f)] public float tackDurationSeconds = 1.5f;
    [Tooltip("Base momentum retained during a perfect gybe")]
    [Range(0.3f, 1f)] public float perfectGybeMomentum = 0.9f;
    [Tooltip("Momentum retained during a bad gybe")]
    [Range(0.1f, 0.8f)] public float badGybeMomentum = 0.4f;
    [Tooltip("Duration of a gybe in seconds")]
    [Range(0.3f, 3f)] public float gybeDurationSeconds = 0.8f;
    [Tooltip("How much wind speed amplifies tack/gybe penalty (0 = none, 1 = full effect)")]
    [Range(0f, 1f)] public float windSpeedTackEffect = 0.5f;

    // ── Wind Alternation ────────────────────────────────────────────────────
    [Header("Wind Direction Alternation")]
    [Tooltip("How much the wind alternates direction (0% = steady, 50% = large swings)")]
    [Range(0f, 50f)] public float windAlternationPercent = 10f;
    [Tooltip("How fast the wind oscillates direction (seconds per full cycle)")]
    [Range(10f, 300f)] public float windAlternationCycleSeconds = 60f;

    // ── Wind Floor & Ceiling ────────────────────────────────────────────────
    [Header("Wind Speed Limits")]
    [Tooltip("Minimum wind speed — wind will never drop below this")]
    [Range(0f, 10f)] public float windSpeedFloorKnots = 3f;
    [Tooltip("Maximum wind speed — wind will never exceed this")]
    [Range(5f, 40f)] public float windSpeedCeilingKnots = 25f;

    // ── Gust Defaults ───────────────────────────────────────────────────────
    [Header("Gust Settings (defaults for user)")]
    [Tooltip("Default darkness of gust patches on water (0 = invisible, 1 = very dark)")]
    [Range(0f, 1f)] public float defaultGustPatchDarkness = 0.5f;
    [Tooltip("Speed at which gust patches drift with the wind (world units/sec)")]
    [Range(0.5f, 10f)] public float gustDriftSpeed = 3f;
    [Tooltip("How far ahead gusts become visible (world units)")]
    [Range(20f, 200f)] public float gustVisibilityRange = 100f;

    // ── Difficulty: Trim Forgiveness ────────────────────────────────────────
    [Header("Trim Forgiveness per Difficulty")]
    [Tooltip("Beginner: how forgiving sail trim is (0 = precise required, 1 = very forgiving)")]
    [Range(0f, 1f)] public float beginnerTrimForgiveness = 0.8f;
    [Tooltip("Intermediate: how forgiving sail trim is")]
    [Range(0f, 1f)] public float intermediateTrimForgiveness = 0.5f;
    [Tooltip("Advanced: how forgiving sail trim is")]
    [Range(0f, 1f)] public float advancedTrimForgiveness = 0.15f;

    // ── Tidal Current ───────────────────────────────────────────────────────
    [Header("Tidal Current")]
    [Tooltip("Base tidal current speed in knots")]
    [Range(0f, 5f)] public float tidalCurrentSpeedKnots = 1f;
    [Tooltip("Tidal current direction in degrees")]
    [Range(0f, 360f)] public float tidalCurrentDirectionDegrees = 90f;
    [Tooltip("How much stronger current is near shore vs deep water (multiplier)")]
    [Range(1f, 3f)] public float shoreCurrentMultiplier = 1.8f;

    // ── Weather (per-course, these are global defaults) ─────────────────────
    [Header("Weather Defaults")]
    [Tooltip("Storm cell intensity: 0 = mild, 1 = scary")]
    [Range(0f, 1f)] public float stormIntensity = 0.6f;
    [Tooltip("How much wind can build during a building breeze (multiplier of base speed)")]
    [Range(1f, 3f)] public float buildingBreezeMaxMultiplier = 2f;
    [Tooltip("How much wind can die during dying wind (fraction of base speed remaining)")]
    [Range(0.1f, 1f)] public float dyingWindMinFraction = 0.3f;

    [Header("AI Opponents")]
    public bool aiOpponentsEnabled = true;
    public AIDifficulty defaultAIDifficulty = AIDifficulty.Intermediate;

    [Header("Ranking")]
    [Tooltip("Points awarded per win at Beginner difficulty")]
    public int beginnerWinPoints = 1;
    [Tooltip("Points awarded per win at Intermediate difficulty")]
    public int intermediateWinPoints = 2;
    [Tooltip("Points awarded per win at Advanced difficulty")]
    public int advancedWinPoints = 3;
    [Tooltip("Points awarded per race completed (any position)")]
    public int participationPoints = 0;

    [Header("Prize Money")]
    [Tooltip("In-game currency awarded for 1st place")]
    public int firstPlacePrize = 500;
    [Tooltip("In-game currency awarded for 2nd place")]
    public int secondPlacePrize = 200;
    [Tooltip("In-game currency awarded for 3rd place")]
    public int thirdPlacePrize = 100;
    [Tooltip("In-game currency awarded for finishing (any place)")]
    public int finishPrize = 25;

    [Header("Countdown")]
    [Tooltip("Duration of pre-start countdown in seconds")]
    [Range(30f, 120f)] public float startCountdownSeconds = 60f;

    [Header("Server")]
    public ServerType serverType = ServerType.PhotonFusion;
    public string photonAppId = "13455bfb-baec-40e2-a66a-79d4992ca414";

    // ── Batch 3: Multiplayer & Racing Rules ──────────────────────────────────

    [Header("Boat Visibility")]
    [Tooltip("Distance at which other boats become fully visible")]
    [Range(20f, 200f)] public float boatVisibilityRange = 100f;
    [Tooltip("Distance at which ghost effect starts (beyond full visibility)")]
    [Range(50f, 300f)] public float boatGhostRange = 150f;

    [Header("Collision Physics")]
    [Tooltip("Bounce intensity on boat-to-boat collision (0 = no bounce, 1 = full bounce)")]
    [Range(0f, 1f)] public float bounceIntensity = 0.5f;

    [Header("Rule Enforcement Mode per Difficulty")]
    [Tooltip("Beginner: Auto, Protest, or Both")]
    public RuleEnforcementMode beginnerRuleMode = RuleEnforcementMode.Auto;
    [Tooltip("Intermediate: Auto, Protest, or Both")]
    public RuleEnforcementMode intermediateRuleMode = RuleEnforcementMode.Both;
    [Tooltip("Advanced: Auto, Protest, or Both")]
    public RuleEnforcementMode advancedRuleMode = RuleEnforcementMode.Protest;

    [Header("Penalty Execution per Difficulty")]
    [Tooltip("Beginner: Is the 360 penalty turn executed automatically?")]
    public bool beginnerAutoPenaltyTurn = true;
    [Tooltip("Intermediate: Is the 360 penalty turn executed automatically?")]
    public bool intermediateAutoPenaltyTurn = true;
    [Tooltip("Advanced: Is the 360 penalty turn executed automatically?")]
    public bool advancedAutoPenaltyTurn = false;

    [Header("Disconnect Policy")]
    [Tooltip("Seconds to wait before marking a disconnected player as DNF")]
    [Range(5f, 120f)] public float disconnectDNFDelaySeconds = 30f;
}

public enum AIDifficulty
{
    Beginner,
    Intermediate,
    Advanced
}

public enum ServerType
{
    PhotonFusion,
    UnityRelay,
    Custom
}

public enum RuleEnforcementMode
{
    Auto,
    Protest,
    Both
}
