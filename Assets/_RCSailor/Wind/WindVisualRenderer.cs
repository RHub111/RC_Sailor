using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Renders wind effects on the water surface:
/// - Gust patches: dark oval patches drifting with wind (Intermediate+)
/// - Pressure zones: subtle lighter/darker areas (Advanced)
/// - Storm cells: large dark area + sky darkening (Advanced weather)
/// Attach to the same GameObject as WindSystem.
/// </summary>
[RequireComponent(typeof(WindSystem))]
public class WindVisualRenderer : MonoBehaviour
{
    [Header("Gust Patch Settings")]
    [Tooltip("Material for gust patches (auto-created if null)")]
    public Material gustMaterial;
    [Tooltip("Base color of gust dark patches")]
    public Color gustColor = new Color(0f, 0.1f, 0.2f, 0.35f);

    [Header("Pressure Zone Settings")]
    public Color pressureHighColor = new Color(0.1f, 0.3f, 0.5f, 0.15f);  // more wind = darker blue
    public Color pressureLowColor = new Color(0.2f, 0.5f, 0.3f, 0.12f);   // less wind = lighter green

    [Header("Storm Settings")]
    public Color stormWaterColor = new Color(0.02f, 0.05f, 0.1f, 0.5f);
    [Tooltip("How dark the ambient light gets during a storm (0=black, 1=normal)")]
    [Range(0.2f, 1f)] public float stormAmbientMin = 0.4f;

    private WindSystem _windSystem;
    private AdminSettings _adminSettings;
    private Light _sun;
    private float _originalSunIntensity;
    private Color _originalAmbient;

    // Pooled quad objects for gust patches
    private List<GameObject> _gustQuads = new List<GameObject>();
    private List<GameObject> _pressureQuads = new List<GameObject>();
    private GameObject _stormQuad;

    private Material _sharedGustMat;
    private Material _sharedPressureHighMat;
    private Material _sharedPressureLowMat;
    private Material _sharedStormMat;

    void Start()
    {
        _windSystem = GetComponent<WindSystem>();
        _adminSettings = Resources.Load<AdminSettings>("AdminSettings");

        // Find the sun for storm darkening
        var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (var l in lights)
        {
            if (l.type == LightType.Directional)
            {
                _sun = l;
                _originalSunIntensity = l.intensity;
                break;
            }
        }
        _originalAmbient = RenderSettings.ambientLight;

        CreateMaterials();
    }

    void CreateMaterials()
    {
        // Use a transparent unlit shader for water overlays
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Transparent");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        _sharedGustMat = new Material(shader);
        _sharedGustMat.color = gustColor;
        SetTransparent(_sharedGustMat);

        _sharedPressureHighMat = new Material(shader);
        _sharedPressureHighMat.color = pressureHighColor;
        SetTransparent(_sharedPressureHighMat);

        _sharedPressureLowMat = new Material(shader);
        _sharedPressureLowMat.color = pressureLowColor;
        SetTransparent(_sharedPressureLowMat);

        _sharedStormMat = new Material(shader);
        _sharedStormMat.color = stormWaterColor;
        SetTransparent(_sharedStormMat);
    }

    void SetTransparent(Material mat)
    {
        // Force transparent rendering
        mat.SetFloat("_Surface", 1); // URP transparent
        mat.SetFloat("_Blend", 0);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.renderQueue = 3000;
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
    }

    void Update()
    {
        if (_windSystem == null) return;

        UpdateGustVisuals();
        UpdatePressureVisuals();
        UpdateStormVisuals();
    }

    // ── Gust Patches ────────────────────────────────────────────────────────

    void UpdateGustVisuals()
    {
        var patches = _windSystem.ActiveGustPatches;

        // Get user darkness setting
        float darkness = 0.5f;
        var ps = PlayerSettings.Instance;
        if (ps != null) darkness = ps.gustPatchDarkness;
        else if (_adminSettings != null) darkness = _adminSettings.defaultGustPatchDarkness;

        // Grow or shrink pool
        while (_gustQuads.Count < patches.Count)
            _gustQuads.Add(CreateWaterQuad("GustPatch_" + _gustQuads.Count, _sharedGustMat));

        for (int i = 0; i < _gustQuads.Count; i++)
        {
            if (i < patches.Count)
            {
                var patch = patches[i];
                var quad = _gustQuads[i];
                quad.SetActive(true);

                // Position on water surface
                quad.transform.position = new Vector3(patch.position.x, 0.05f, patch.position.z);
                quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

                float diameter = patch.radius * 2f;
                quad.transform.localScale = new Vector3(diameter, diameter * 0.7f, 1f); // oval shape

                // Fade based on lifetime and user darkness
                float lifeFraction = Mathf.Clamp01(patch.lifetime / patch.maxLifetime);
                float fade = Mathf.Sin(lifeFraction * Mathf.PI); // fade in and out
                Color c = gustColor;
                c.a = gustColor.a * darkness * fade * 2f;
                quad.GetComponent<MeshRenderer>().material.color = c;
            }
            else
            {
                _gustQuads[i].SetActive(false);
            }
        }
    }

    // ── Pressure Zones ──────────────────────────────────────────────────────

    void UpdatePressureVisuals()
    {
        var zones = _windSystem.ActivePressureZones;

        while (_pressureQuads.Count < zones.Count)
            _pressureQuads.Add(CreateWaterQuad("PressureZone_" + _pressureQuads.Count, _sharedPressureHighMat));

        for (int i = 0; i < _pressureQuads.Count; i++)
        {
            if (i < zones.Count)
            {
                var zone = zones[i];
                var quad = _pressureQuads[i];
                quad.SetActive(true);

                quad.transform.position = new Vector3(zone.position.x, 0.04f, zone.position.z);
                quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

                float diameter = zone.radius * 2f;
                quad.transform.localScale = new Vector3(diameter, diameter, 1f);

                // High pressure (more wind) = darker, low pressure = lighter
                Material mat = zone.speedModifier > 0 ? _sharedPressureHighMat : _sharedPressureLowMat;
                var renderer = quad.GetComponent<MeshRenderer>();
                renderer.material = mat;

                // Fade edges based on lifetime
                float lifeFraction = Mathf.Clamp01(zone.lifetime / (zone.lifetime + 10f));
                Color c = mat.color;
                c.a = mat.color.a * lifeFraction;
                renderer.material.color = c;
            }
            else
            {
                _pressureQuads[i].SetActive(false);
            }
        }
    }

    // ── Storm Visuals ───────────────────────────────────────────────────────

    void UpdateStormVisuals()
    {
        bool stormActive = _windSystem.IsStormActive;
        float stormIntensity = _adminSettings != null ? _adminSettings.stormIntensity : 0.6f;

        if (stormActive)
        {
            // Dark water overlay — large quad covering the course
            if (_stormQuad == null)
                _stormQuad = CreateWaterQuad("StormOverlay", _sharedStormMat);

            _stormQuad.SetActive(true);
            _stormQuad.transform.position = new Vector3(0f, 0.06f, 0f);
            _stormQuad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            _stormQuad.transform.localScale = new Vector3(300f, 300f, 1f);

            Color c = stormWaterColor;
            c.a = stormWaterColor.a * stormIntensity;
            _stormQuad.GetComponent<MeshRenderer>().material.color = c;

            // Darken the sky — reduce sun intensity and ambient
            if (_sun != null)
            {
                float targetIntensity = Mathf.Lerp(_originalSunIntensity, _originalSunIntensity * stormAmbientMin, stormIntensity);
                _sun.intensity = Mathf.MoveTowards(_sun.intensity, targetIntensity, Time.deltaTime * 2f);
            }

            Color targetAmbient = Color.Lerp(_originalAmbient, _originalAmbient * stormAmbientMin, stormIntensity);
            RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, targetAmbient, Time.deltaTime * 2f);
        }
        else
        {
            // Restore normal lighting
            if (_stormQuad != null)
                _stormQuad.SetActive(false);

            if (_sun != null)
                _sun.intensity = Mathf.MoveTowards(_sun.intensity, _originalSunIntensity, Time.deltaTime * 2f);

            RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, _originalAmbient, Time.deltaTime * 2f);
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    GameObject CreateWaterQuad(string name, Material mat)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = name;
        quad.transform.SetParent(transform);

        // Remove collider — these are visual only
        var col = quad.GetComponent<Collider>();
        if (col != null) Destroy(col);

        quad.GetComponent<MeshRenderer>().material = mat;
        quad.SetActive(false);
        return quad;
    }

    void OnDestroy()
    {
        // Restore lighting on scene unload
        if (_sun != null) _sun.intensity = _originalSunIntensity;
        RenderSettings.ambientLight = _originalAmbient;
    }
}
