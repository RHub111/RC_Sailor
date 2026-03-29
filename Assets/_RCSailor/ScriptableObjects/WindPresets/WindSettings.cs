using UnityEngine;

/// <summary>
/// Defines a wind configuration for a race.
/// Admins can create named presets; users pick from them based on difficulty.
/// </summary>
[CreateAssetMenu(fileName = "NewWindPreset", menuName = "RCSailor/Wind Settings")]
public class WindSettings : ScriptableObject
{
    [Header("Identity")]
    public string presetName = "Steady Breeze";

    [Header("Base Wind")]
    [Tooltip("Base wind speed in knots")]
    [Range(0f, 30f)] public float windSpeedKnots = 10f;
    [Tooltip("Base wind direction in degrees (0 = North, 90 = East)")]
    [Range(0f, 360f)] public float windDirectionDegrees = 270f;

    [Header("Wind Shifts")]
    public bool enableWindShifts = false;
    [Tooltip("Maximum shift amount in degrees")]
    [Range(0f, 45f)] public float maxShiftDegrees = 15f;
    [Tooltip("How often a shift occurs (seconds between shifts)")]
    public float shiftIntervalSeconds = 30f;
    [Tooltip("How smoothly shifts transition")]
    public float shiftTransitionSeconds = 5f;

    [Header("Pressure Variations")]
    public bool enablePressureVariations = false;
    [Tooltip("Maximum change in wind speed during pressure variations (knots)")]
    [Range(0f, 10f)] public float maxPressureVariationKnots = 3f;
    [Tooltip("Visual dark patch size on water (world units)")]
    public float pressurePatchRadius = 20f;

    [Header("Gusts")]
    public bool enableGusts = false;
    [Tooltip("Extra speed added during a gust (knots)")]
    [Range(0f, 15f)] public float gustSpeedKnots = 5f;
    [Tooltip("How long a gust lasts (seconds)")]
    public float gustDurationSeconds = 4f;
    [Tooltip("Average time between gusts (seconds)")]
    public float gustIntervalSeconds = 20f;

    [Header("Weather Changes During Race")]
    public bool enableWeatherChanges = false;
    public WeatherChangeType weatherChangeType = WeatherChangeType.BuildingBreeze;
    [Tooltip("How long the full weather transition takes (seconds)")]
    public float weatherTransitionDuration = 180f;

    [Header("Tidal Current")]
    public bool enableTidalCurrent = false;
    [Tooltip("Current speed in knots")]
    [Range(0f, 5f)] public float currentSpeedKnots = 1f;
    [Tooltip("Current direction in degrees")]
    [Range(0f, 360f)] public float currentDirectionDegrees = 90f;
}

public enum WeatherChangeType
{
    BuildingBreeze,
    DyingWind,
    StormCell,
    Oscillating
}
