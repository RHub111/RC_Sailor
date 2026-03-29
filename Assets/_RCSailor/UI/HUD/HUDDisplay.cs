using UnityEngine;

/// <summary>
/// Always-visible HUD using Unity's OnGUI system.
/// Shows wind direction arrow, wind speed, boat speed, heel angle,
/// tidal current arrow (optional), and penalty status.
/// </summary>
public class HUDDisplay : MonoBehaviour
{
    private WindSystem _windSystem;
    private BoatController _boat;
    private AdminSettings _adminSettings;

    private GUIStyle _labelStyle;
    private GUIStyle _titleStyle;
    private GUIStyle _penaltyStyle;
    private Texture2D _bgTexture;
    private bool _stylesReady;

    void Start()
    {
        _windSystem = FindFirstObjectByType<WindSystem>();
        _boat = FindFirstObjectByType<BoatController>();
        _adminSettings = Resources.Load<AdminSettings>("AdminSettings");

        if (_windSystem == null) Debug.LogWarning("[HUD] WindSystem not found in scene!");
        if (_boat == null) Debug.LogWarning("[HUD] BoatController not found in scene!");
    }

    void OnGUI()
    {
        if (!_stylesReady) InitStyles();

        DrawWindPanel();
        DrawSpeedPanel();
        DrawHeelIndicator();
        DrawTidalCurrentArrow();
        DrawPenaltyOverlay();
    }

    void InitStyles()
    {
        _bgTexture = new Texture2D(1, 1);
        _bgTexture.SetPixel(0, 0, new Color(0, 0, 0, 0.65f));
        _bgTexture.Apply();

        _labelStyle = new GUIStyle(GUI.skin.label);
        _labelStyle.fontSize = 18;
        _labelStyle.fontStyle = FontStyle.Bold;
        _labelStyle.normal.textColor = Color.white;

        _titleStyle = new GUIStyle(GUI.skin.label);
        _titleStyle.fontSize = 13;
        _titleStyle.fontStyle = FontStyle.Bold;
        _titleStyle.normal.textColor = new Color(0.7f, 0.7f, 0.7f);

        _penaltyStyle = new GUIStyle(GUI.skin.label);
        _penaltyStyle.fontSize = 28;
        _penaltyStyle.fontStyle = FontStyle.Bold;
        _penaltyStyle.alignment = TextAnchor.MiddleCenter;
        _penaltyStyle.normal.textColor = Color.red;

        _stylesReady = true;
    }

    // ── Wind Panel (top-left) ───────────────────────────────────────────────

    void DrawWindPanel()
    {
        // Background
        GUI.DrawTexture(new Rect(10, 10, 160, 130), _bgTexture);

        // Title
        GUI.Label(new Rect(20, 12, 140, 20), "WIND", _titleStyle);

        if (_windSystem != null)
        {
            float windDir = _windSystem.BaseDirection;
            float windSpeed = _windSystem.BaseSpeed;

            // Wind arrow — draw a rotated triangle character
            Matrix4x4 matrixBackup = GUI.matrix;
            Vector2 pivotPoint = new Vector2(90, 72);
            GUIUtility.RotateAroundPivot(windDir, pivotPoint);

            GUIStyle arrowStyle = new GUIStyle(GUI.skin.label);
            arrowStyle.fontSize = 36;
            arrowStyle.fontStyle = FontStyle.Bold;
            arrowStyle.alignment = TextAnchor.MiddleCenter;
            arrowStyle.normal.textColor = Color.cyan;
            GUI.Label(new Rect(65, 47, 50, 50), "\u25B2", arrowStyle);

            GUI.matrix = matrixBackup; // MUST restore before any other drawing

            // Wind speed and direction text
            _labelStyle.normal.textColor = Color.cyan;
            _labelStyle.fontSize = 16;
            GUI.Label(new Rect(20, 105, 140, 25),
                string.Format("{0:F1} kts  {1:F0}\u00B0", windSpeed, windDir));
            _labelStyle.fontSize = 18;
            _labelStyle.normal.textColor = Color.white;
        }
        else
        {
            _labelStyle.normal.textColor = Color.gray;
            GUI.Label(new Rect(20, 60, 140, 25), "No wind data", _labelStyle);
            _labelStyle.normal.textColor = Color.white;
        }
    }

    // ── Speed Panel (top-right) ─────────────────────────────────────────────

    void DrawSpeedPanel()
    {
        float panelX = Screen.width - 170;

        // Background
        GUI.DrawTexture(new Rect(panelX, 10, 160, 100), _bgTexture);

        // Title
        GUI.Label(new Rect(panelX + 10, 12, 140, 20), "BOAT SPEED", _titleStyle);

        if (_boat != null)
        {
            // Speed value — color coded from red (0) to green (max)
            float maxSpeed = (_boat.boatDef != null) ? _boat.boatDef.maxSpeedKnots : 7.5f;
            float speedRatio = Mathf.Clamp01(_boat.currentSpeedKnots / maxSpeed);
            Color speedColor = Color.Lerp(Color.red, Color.green, speedRatio);

            GUIStyle speedStyle = new GUIStyle(GUI.skin.label);
            speedStyle.fontSize = 26;
            speedStyle.fontStyle = FontStyle.Bold;
            speedStyle.normal.textColor = speedColor;
            GUI.Label(new Rect(panelX + 10, 35, 140, 35),
                string.Format("{0:F1} kts", _boat.currentSpeedKnots), speedStyle);

            // Sail angle
            _labelStyle.fontSize = 15;
            GUI.Label(new Rect(panelX + 10, 72, 140, 25),
                string.Format("Sail: {0:F0}\u00B0", _boat.currentSailAngle), _labelStyle);
            _labelStyle.fontSize = 18;
        }
        else
        {
            _labelStyle.normal.textColor = Color.gray;
            GUI.Label(new Rect(panelX + 10, 45, 140, 25), "No boat data", _labelStyle);
            _labelStyle.normal.textColor = Color.white;
        }
    }

    // ── Heel Indicator (bottom-center) ──────────────────────────────────────

    void DrawHeelIndicator()
    {
        if (_boat == null) return;

        float centerX = Screen.width / 2f - 60;
        float bottomY = Screen.height - 50;

        GUI.DrawTexture(new Rect(centerX, bottomY, 120, 40), _bgTexture);

        float absHeel = Mathf.Abs(_boat.currentHeelAngle);
        float threshold = _adminSettings != null ? _adminSettings.overHeelThresholdDegrees : 18f;
        Color heelColor = absHeel > threshold ? Color.red : Color.white;

        GUIStyle heelStyle = new GUIStyle(GUI.skin.label);
        heelStyle.fontSize = 18;
        heelStyle.fontStyle = FontStyle.Bold;
        heelStyle.normal.textColor = heelColor;

        string side = _boat.currentHeelAngle > 0.5f ? "S" : _boat.currentHeelAngle < -0.5f ? "P" : "";
        GUI.Label(new Rect(centerX + 10, bottomY + 8, 100, 25),
            string.Format("Heel: {0:F0}\u00B0 {1}", absHeel, side), heelStyle);
    }

    // ── Tidal Current Arrow (bottom-left, optional) ─────────────────────────

    void DrawTidalCurrentArrow()
    {
        var ps = PlayerSettings.Instance;
        if (ps != null && !ps.showTidalCurrentArrow) return;
        if (_adminSettings == null) return;

        var windSettings = _windSystem != null ? _windSystem.settings : null;
        if (windSettings == null || !windSettings.enableTidalCurrent) return;

        float bottomY = Screen.height - 100;

        GUI.DrawTexture(new Rect(10, bottomY, 130, 90), _bgTexture);

        GUIStyle currentTitle = new GUIStyle(GUI.skin.label);
        currentTitle.fontSize = 13;
        currentTitle.fontStyle = FontStyle.Bold;
        currentTitle.normal.textColor = new Color(0.5f, 0.8f, 1f);
        GUI.Label(new Rect(20, bottomY + 2, 110, 20), "CURRENT", currentTitle);

        // Current arrow
        float currentDir = _adminSettings.tidalCurrentDirectionDegrees;
        Matrix4x4 matrixBackup = GUI.matrix;

        GUIStyle arrowStyle = new GUIStyle(GUI.skin.label);
        arrowStyle.fontSize = 28;
        arrowStyle.fontStyle = FontStyle.Bold;
        arrowStyle.alignment = TextAnchor.MiddleCenter;
        arrowStyle.normal.textColor = new Color(0.3f, 0.7f, 1f);

        Vector2 pivotPoint = new Vector2(75, bottomY + 50);
        GUIUtility.RotateAroundPivot(currentDir, pivotPoint);
        GUI.Label(new Rect(55, bottomY + 30, 40, 40), "\u25B2", arrowStyle);
        GUI.matrix = matrixBackup;

        // Current speed
        GUIStyle speedLabel = new GUIStyle(GUI.skin.label);
        speedLabel.fontSize = 14;
        speedLabel.fontStyle = FontStyle.Bold;
        speedLabel.normal.textColor = new Color(0.5f, 0.8f, 1f);
        GUI.Label(new Rect(20, bottomY + 68, 110, 20),
            string.Format("{0:F1} kts", _adminSettings.tidalCurrentSpeedKnots), speedLabel);
    }

    // ── Penalty Overlay ─────────────────────────────────────────────────────

    void DrawPenaltyOverlay()
    {
        if (_boat == null || !_boat.isPenalized) return;

        GUI.Label(new Rect(Screen.width / 2f - 120, 20, 240, 45),
            string.Format("PENALTY: {0:F1}s", _boat.penaltyTimeRemaining), _penaltyStyle);
    }
}
