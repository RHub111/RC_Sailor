using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Manages all wind simulation for a race.
/// One WindSystem exists per scene. Boats and UI query it for wind data.
/// Supports alternating direction, drifting gusts, pressure variations, and weather changes.
/// </summary>
public class WindSystem : MonoBehaviour
{
    [Header("Active Wind Settings")]
    public WindSettings settings;

    // ── Runtime state ─────────────────────────────────────────────────────────
    private float _baseDirection;
    private float _baseSpeed;
    private float _currentDirection;
    private float _currentSpeed;
    private float _alternationOffset;
    private float _alternationTimer;

    // Weather state
    private float _weatherSpeedMultiplier = 1f;
    private float _weatherDirectionOffset = 0f;
    private bool _stormActive = false;

    // Drifting gust patches
    private List<GustPatch> _gustPatches = new List<GustPatch>();

    // Pressure variation zones (larger, persistent)
    private List<PressureZone> _pressureZones = new List<PressureZone>();

    // Admin settings reference
    private AdminSettings _adminSettings;

    void Start()
    {
        _adminSettings = Resources.Load<AdminSettings>("AdminSettings");

        if (settings == null)
        {
            Debug.LogWarning("[WindSystem] No WindSettings assigned. Using defaults.");
            settings = ScriptableObject.CreateInstance<WindSettings>();
        }

        _baseDirection = settings.windDirectionDegrees;
        _baseSpeed = settings.windSpeedKnots;
        _currentDirection = _baseDirection;
        _currentSpeed = _baseSpeed;
        _alternationTimer = 0f;

        // Start all enabled routines — difficulty filtering is handled by the visual renderer
        StartCoroutine(WindAlternationRoutine());

        if (settings.enableGusts)
            StartCoroutine(GustSpawnRoutine());

        if (settings.enablePressureVariations)
            StartCoroutine(PressureVariationRoutine());

        if (settings.enableWeatherChanges)
            StartCoroutine(WeatherRoutine());
    }

    void Update()
    {
        // Wind alternation (all levels)
        UpdateAlternation();

        // Apply weather effects
        float weatherSpeed = _baseSpeed * _weatherSpeedMultiplier;

        // Clamp to admin floor/ceiling
        float floor = _adminSettings != null ? _adminSettings.windSpeedFloorKnots : 3f;
        float ceiling = _adminSettings != null ? _adminSettings.windSpeedCeilingKnots : 25f;
        _currentSpeed = Mathf.Clamp(weatherSpeed, floor, ceiling);

        _currentDirection = _baseDirection + _alternationOffset + _weatherDirectionOffset;

        // Update drifting gust patches
        UpdateGustPatches();

        // Update pressure zones
        UpdatePressureZones();
    }

    // ── Wind Alternation (all levels) ───────────────────────────────────────

    void UpdateAlternation()
    {
        float cycleSeconds = _adminSettings != null ? _adminSettings.windAlternationCycleSeconds : 60f;
        float percent = _adminSettings != null ? _adminSettings.windAlternationPercent : 10f;

        _alternationTimer += Time.deltaTime;
        float maxShift = _baseDirection * (percent / 100f);
        if (maxShift < 1f) maxShift = percent; // fallback: use degrees directly if base is small

        _alternationOffset = Mathf.Sin(_alternationTimer * (2f * Mathf.PI / cycleSeconds)) * maxShift;
    }

    IEnumerator WindAlternationRoutine()
    {
        // This runs forever — alternation is handled in Update via sine wave
        // This coroutine exists as a placeholder for future admin-driven alternation patterns
        yield break;
    }

    // ── Gust Patches (Intermediate+) ────────────────────────────────────────

    IEnumerator GustSpawnRoutine()
    {
        // Spawn one immediately so player can see it
        SpawnGustPatch();

        while (true)
        {
            float interval = settings.gustIntervalSeconds + Random.Range(-5f, 5f);
            yield return new WaitForSeconds(Mathf.Max(3f, interval));

            SpawnGustPatch();
        }
    }

    void SpawnGustPatch()
    {
        float visRange = _adminSettings != null ? _adminSettings.gustVisibilityRange : 100f;

        // Spawn upwind so it drifts toward the course
        float windRad = _currentDirection * Mathf.Deg2Rad;
        Vector3 windDir = new Vector3(Mathf.Sin(windRad), 0f, Mathf.Cos(windRad));
        Vector3 spawnPos = -windDir * visRange + new Vector3(Random.Range(-50f, 50f), 0f, Random.Range(-50f, 50f));

        var patch = new GustPatch
        {
            position = spawnPos,
            radius = Random.Range(15f, 35f),
            speedBoost = settings.gustSpeedKnots,
            directionShift = Random.Range(-10f, 10f),
            lifetime = settings.gustDurationSeconds + (visRange / GetGustDriftSpeed()),
            maxLifetime = settings.gustDurationSeconds + (visRange / GetGustDriftSpeed()),
            driftDirection = windDir
        };

        _gustPatches.Add(patch);
    }

    void UpdateGustPatches()
    {
        float driftSpeed = GetGustDriftSpeed();

        for (int i = _gustPatches.Count - 1; i >= 0; i--)
        {
            var patch = _gustPatches[i];

            // Drift with wind
            patch.position += patch.driftDirection * driftSpeed * Time.deltaTime;
            patch.lifetime -= Time.deltaTime;

            if (patch.lifetime <= 0f)
                _gustPatches.RemoveAt(i);
        }
    }

    float GetGustDriftSpeed()
    {
        return _adminSettings != null ? _adminSettings.gustDriftSpeed : 3f;
    }

    // ── Pressure Variations (Advanced) ──────────────────────────────────────

    IEnumerator PressureVariationRoutine()
    {
        // Create initial pressure zones
        for (int i = 0; i < 3; i++)
        {
            SpawnPressureZone();
        }

        while (true)
        {
            yield return new WaitForSeconds(settings.shiftIntervalSeconds);

            // Remove expired zones and add new ones
            if (_pressureZones.Count < 3)
                SpawnPressureZone();
        }
    }

    void SpawnPressureZone()
    {
        var zone = new PressureZone
        {
            position = new Vector3(Random.Range(-80f, 80f), 0f, Random.Range(-80f, 80f)),
            radius = settings.pressurePatchRadius * Random.Range(0.8f, 1.5f),
            speedModifier = Random.Range(-settings.maxPressureVariationKnots, settings.maxPressureVariationKnots),
            lifetime = settings.shiftIntervalSeconds * Random.Range(1.5f, 3f),
            driftSpeed = Random.Range(0.5f, 1.5f)
        };
        _pressureZones.Add(zone);
    }

    void UpdatePressureZones()
    {
        float windRad = _currentDirection * Mathf.Deg2Rad;
        Vector3 windDir = new Vector3(Mathf.Sin(windRad), 0f, Mathf.Cos(windRad));

        for (int i = _pressureZones.Count - 1; i >= 0; i--)
        {
            var zone = _pressureZones[i];
            zone.position += windDir * zone.driftSpeed * Time.deltaTime;
            zone.lifetime -= Time.deltaTime;

            if (zone.lifetime <= 0f)
                _pressureZones.RemoveAt(i);
        }
    }

    // ── Weather Changes (Advanced, per-course) ──────────────────────────────

    IEnumerator WeatherRoutine()
    {
        float elapsed = 0f;
        float duration = settings.weatherTransitionDuration;
        float startSpeed = _baseSpeed;

        // Randomize weather type within admin bounds for variety
        WeatherChangeType activeType = settings.weatherChangeType;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            float buildMax = _adminSettings != null ? _adminSettings.buildingBreezeMaxMultiplier : 2f;
            float dyingMin = _adminSettings != null ? _adminSettings.dyingWindMinFraction : 0.3f;
            float stormIntensity = _adminSettings != null ? _adminSettings.stormIntensity : 0.6f;

            switch (activeType)
            {
                case WeatherChangeType.BuildingBreeze:
                    _weatherSpeedMultiplier = Mathf.Lerp(1f, buildMax, t);
                    break;

                case WeatherChangeType.DyingWind:
                    _weatherSpeedMultiplier = Mathf.Lerp(1f, dyingMin, t);
                    break;

                case WeatherChangeType.Oscillating:
                    // Build and die repeatedly
                    float osc = Mathf.Sin(t * Mathf.PI * 4f) * 0.5f + 0.5f;
                    _weatherSpeedMultiplier = Mathf.Lerp(dyingMin, buildMax, osc);
                    break;

                case WeatherChangeType.StormCell:
                    float stormCurve = Mathf.Sin(t * Mathf.PI);
                    _weatherSpeedMultiplier = 1f + stormCurve * stormIntensity * 1.5f;
                    _weatherDirectionOffset = stormCurve * stormIntensity * 45f;
                    _stormActive = stormCurve > 0.3f;
                    break;
            }

            yield return null;
        }

        // Reset after weather event
        _weatherSpeedMultiplier = 1f;
        _weatherDirectionOffset = 0f;
        _stormActive = false;
    }

    // ── Public API ──────────────────────────────────────────────────────────

    /// <summary>Returns wind direction (degrees) at a world position, including local variations.</summary>
    public float GetWindDirectionAt(Vector3 worldPos)
    {
        float dir = _currentDirection;

        // Gust direction shifts
        foreach (var patch in _gustPatches)
        {
            float dist = HorizontalDistance(worldPos, patch.position);
            if (dist < patch.radius)
            {
                float influence = 1f - (dist / patch.radius);
                dir += patch.directionShift * influence;
            }
        }

        return dir % 360f;
    }

    /// <summary>Returns wind speed (knots) at a world position, including gusts and pressure.</summary>
    public float GetWindSpeedAt(Vector3 worldPos)
    {
        float speed = _currentSpeed;

        // Gust speed boosts
        foreach (var patch in _gustPatches)
        {
            float dist = HorizontalDistance(worldPos, patch.position);
            if (dist < patch.radius)
            {
                float influence = 1f - (dist / patch.radius);
                speed += patch.speedBoost * influence;
            }
        }

        // Pressure zone modifiers
        foreach (var zone in _pressureZones)
        {
            float dist = HorizontalDistance(worldPos, zone.position);
            if (dist < zone.radius)
            {
                float influence = 1f - (dist / zone.radius);
                speed += zone.speedModifier * influence;
            }
        }

        // Clamp to floor/ceiling
        float floor = _adminSettings != null ? _adminSettings.windSpeedFloorKnots : 3f;
        float ceiling = _adminSettings != null ? _adminSettings.windSpeedCeilingKnots : 25f;
        return Mathf.Clamp(speed, floor, ceiling);
    }

    /// <summary>Returns a normalized Vector3 wind direction for visual effects.</summary>
    public Vector3 GetWindVector()
    {
        float rad = _currentDirection * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
    }

    public float BaseDirection => _currentDirection;
    public float BaseSpeed => _currentSpeed;
    public bool IsStormActive => _stormActive;
    public List<GustPatch> ActiveGustPatches => _gustPatches;
    public List<PressureZone> ActivePressureZones => _pressureZones;

    // ── Network Sync API (called by NetworkedWindSync on clients) ─────────

    /// <summary>Override base wind state from network data (client-side).</summary>
    public void SetNetworkState(float direction, float speed, bool stormActive)
    {
        _currentDirection = direction;
        _currentSpeed = speed;
        _stormActive = stormActive;
    }

    /// <summary>Replace gust patches with network-synced data (client-side).</summary>
    public void SetNetworkGustPatches(List<GustPatch> patches)
    {
        _gustPatches.Clear();
        _gustPatches.AddRange(patches);
    }

    /// <summary>Replace pressure zones with network-synced data (client-side).</summary>
    public void SetNetworkPressureZones(List<PressureZone> zones)
    {
        _pressureZones.Clear();
        _pressureZones.AddRange(zones);
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    float HorizontalDistance(Vector3 a, Vector3 b)
    {
        return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }
}

// ── Data Classes ────────────────────────────────────────────────────────────

[System.Serializable]
public class GustPatch
{
    public Vector3 position;
    public float radius;
    public float speedBoost;
    public float directionShift;
    public float lifetime;
    public float maxLifetime;
    public Vector3 driftDirection;
}

[System.Serializable]
public class PressureZone
{
    public Vector3 position;
    public float radius;
    public float speedModifier;
    public float lifetime;
    public float driftSpeed;
}
