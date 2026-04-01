using UnityEngine;

/// <summary>
/// Always-visible HUD using Unity's OnGUI system.
/// All positions are percentage-based to work at any resolution.
/// </summary>
public class HUDDisplay : MonoBehaviour
{
    private WindSystem _windSystem;
    private BoatController _boat;
    private AdminSettings _adminSettings;
    private Texture2D _bgTexture;
    private bool _ready;

    void Start()
    {
        _windSystem = FindFirstObjectByType<WindSystem>();
        _adminSettings = Resources.Load<AdminSettings>("AdminSettings");
        FindLocalBoat();
    }

    void FindLocalBoat()
    {
        // In multiplayer, find the boat with a NetworkedBoat that has input authority
        // In singleplayer, just find any BoatController
        var allBoats = FindObjectsByType<BoatController>(FindObjectsSortMode.None);
        foreach (var b in allBoats)
        {
            var nb = b.GetComponent<NetworkedBoat>();
            if (nb == null || nb.HasInputAuthority)
            {
                _boat = b;
                return;
            }
        }
        // Fallback
        if (allBoats.Length > 0) _boat = allBoats[0];
    }

    void OnGUI()
    {
        if (!_ready)
        {
            _bgTexture = new Texture2D(1, 1);
            _bgTexture.SetPixel(0, 0, new Color(0, 0, 0, 0.65f));
            _bgTexture.Apply();
            _ready = true;
        }

        // Keep looking for our boat if we don't have one yet
        if (_boat == null) FindLocalBoat();
        if (_windSystem == null) _windSystem = FindFirstObjectByType<WindSystem>();

        float sw = Screen.width;
        float sh = Screen.height;
        float margin = sw * 0.01f;
        float panelW = sw * 0.12f;
        float panelH = sh * 0.15f;
        float fontSize = Mathf.Max(12, sh * 0.022f);
        float titleSize = Mathf.Max(10, sh * 0.016f);
        float bigSize = Mathf.Max(14, sh * 0.032f);
        float arrowSize = Mathf.Max(20, sh * 0.045f);

        DrawWindPanel(margin, margin, panelW, panelH, fontSize, titleSize, arrowSize);
        DrawSpeedPanel(sw - panelW - margin, margin, panelW, panelH, fontSize, titleSize, bigSize);
        DrawHeelIndicator(sw, sh, fontSize);
        DrawTidalCurrentArrow(margin, sh, panelW, fontSize, titleSize, arrowSize);
        DrawPenaltyOverlay(sw, sh);
    }

    void DrawWindPanel(float x, float y, float w, float h, float fontSize, float titleSize, float arrowSize)
    {
        GUI.DrawTexture(new Rect(x, y, w, h), _bgTexture);

        GUIStyle title = MakeStyle(titleSize, new Color(0.7f, 0.7f, 0.7f));
        GUI.Label(new Rect(x + 8, y + 4, w, 20), "WIND", title);

        if (_windSystem != null)
        {
            // Show wind at the boat's position (includes gusts and pressure)
            Vector3 boatPos = _boat != null ? _boat.transform.position : Vector3.zero;
            float windDir = _windSystem.GetWindDirectionAt(boatPos);
            float windSpeed = _windSystem.GetWindSpeedAt(boatPos);

            // Arrow
            Matrix4x4 backup = GUI.matrix;
            float arrowCenterX = x + w * 0.5f;
            float arrowCenterY = y + h * 0.45f;
            GUIUtility.RotateAroundPivot(windDir, new Vector2(arrowCenterX, arrowCenterY));
            GUIStyle arrow = MakeStyle(arrowSize, Color.cyan, TextAnchor.MiddleCenter);
            GUI.Label(new Rect(arrowCenterX - 20, arrowCenterY - 20, 40, 40), "\u25B2", arrow);
            GUI.matrix = backup;

            // Speed text
            GUIStyle info = MakeStyle(fontSize, Color.cyan);
            GUI.Label(new Rect(x + 8, y + h - fontSize * 1.8f, w - 16, fontSize * 1.5f),
                string.Format("{0:F1} kts  {1:F0}\u00B0", windSpeed, windDir), info);
        }
    }

    void DrawSpeedPanel(float x, float y, float w, float h, float fontSize, float titleSize, float bigSize)
    {
        GUI.DrawTexture(new Rect(x, y, w, h), _bgTexture);

        GUIStyle title = MakeStyle(titleSize, new Color(0.7f, 0.7f, 0.7f));
        GUI.Label(new Rect(x + 8, y + 4, w, 20), "BOAT SPEED", title);

        if (_boat != null)
        {
            float maxSpeed = (_boat.boatDef != null) ? _boat.boatDef.maxSpeedKnots : 7.5f;
            float ratio = Mathf.Clamp01(_boat.currentSpeedKnots / maxSpeed);
            Color speedColor = Color.Lerp(Color.red, Color.green, ratio);

            GUIStyle speedStyle = MakeStyle(bigSize, speedColor);
            GUI.Label(new Rect(x + 8, y + h * 0.28f, w - 16, bigSize * 1.5f),
                string.Format("{0:F1} kts", _boat.currentSpeedKnots), speedStyle);

            GUIStyle sailStyle = MakeStyle(fontSize, Color.white);
            GUI.Label(new Rect(x + 8, y + h - fontSize * 1.8f, w - 16, fontSize * 1.5f),
                string.Format("Sail: {0:F0}\u00B0", _boat.currentSailAngle), sailStyle);
        }
    }

    void DrawHeelIndicator(float sw, float sh, float fontSize)
    {
        if (_boat == null) return;

        float w = sw * 0.09f;
        float h = sh * 0.045f;
        float x = (sw - w) * 0.5f;
        float y = sh - h - sh * 0.02f;

        GUI.DrawTexture(new Rect(x, y, w, h), _bgTexture);

        float absHeel = Mathf.Abs(_boat.currentHeelAngle);
        float threshold = _adminSettings != null ? _adminSettings.overHeelThresholdDegrees : 18f;
        Color heelColor = absHeel > threshold ? Color.red : Color.white;

        string side = _boat.currentHeelAngle > 0.5f ? "S" : _boat.currentHeelAngle < -0.5f ? "P" : "";
        GUIStyle style = MakeStyle(fontSize, heelColor, TextAnchor.MiddleCenter);
        GUI.Label(new Rect(x, y, w, h),
            string.Format("Heel: {0:F0}\u00B0 {1}", absHeel, side), style);
    }

    void DrawTidalCurrentArrow(float margin, float sh, float panelW, float fontSize, float titleSize, float arrowSize)
    {
        var ps = PlayerSettings.Instance;
        if (ps != null && !ps.showTidalCurrentArrow) return;
        if (_adminSettings == null) return;

        var windSettings = _windSystem != null ? _windSystem.settings : null;
        if (windSettings == null || !windSettings.enableTidalCurrent) return;

        float w = panelW;
        float h = sh * 0.12f;
        float x = margin;
        float y = sh - h - sh * 0.02f;

        GUI.DrawTexture(new Rect(x, y, w, h), _bgTexture);

        GUIStyle title = MakeStyle(titleSize, new Color(0.5f, 0.8f, 1f));
        GUI.Label(new Rect(x + 8, y + 4, w, 20), "CURRENT", title);

        float currentDir = _adminSettings.tidalCurrentDirectionDegrees;
        Matrix4x4 backup = GUI.matrix;
        float cx = x + w * 0.5f;
        float cy = y + h * 0.5f;
        GUIUtility.RotateAroundPivot(currentDir, new Vector2(cx, cy));
        GUIStyle arrow = MakeStyle(arrowSize * 0.8f, new Color(0.3f, 0.7f, 1f), TextAnchor.MiddleCenter);
        GUI.Label(new Rect(cx - 20, cy - 20, 40, 40), "\u25B2", arrow);
        GUI.matrix = backup;

        GUIStyle info = MakeStyle(fontSize * 0.85f, new Color(0.5f, 0.8f, 1f));
        GUI.Label(new Rect(x + 8, y + h - fontSize * 1.5f, w - 16, fontSize * 1.5f),
            string.Format("{0:F1} kts", _adminSettings.tidalCurrentSpeedKnots), info);
    }

    void DrawPenaltyOverlay(float sw, float sh)
    {
        float penaltySize = Mathf.Max(18, sh * 0.035f);
        float smallSize = Mathf.Max(14, sh * 0.022f);

        // Our own penalty — big red overlay
        if (_boat != null && _boat.isPenalized)
        {
            var nb = _boat.GetComponent<NetworkedBoat>();
            string rule = (nb != null && !string.IsNullOrEmpty(nb.lastPenaltyRule)) ? nb.lastPenaltyRule : "PENALTY";

            GUIStyle style = MakeStyle(penaltySize, Color.red, TextAnchor.MiddleCenter);
            GUI.Label(new Rect(sw * 0.2f, sh * 0.02f, sw * 0.6f, penaltySize * 2f),
                string.Format("{0}: {1:F1}s", rule, _boat.penaltyTimeRemaining), style);
        }

        // Other boats' penalties — smaller notification at top
        float notifyY = sh * 0.08f;
        var allBoats = FindObjectsByType<NetworkedBoat>(FindObjectsSortMode.None);
        foreach (var nb in allBoats)
        {
            if (nb.HasInputAuthority) continue; // skip our own boat
            if (nb.penaltyNotificationTimer <= 0f) continue;

            nb.penaltyNotificationTimer -= Time.deltaTime;

            GUIStyle otherStyle = MakeStyle(smallSize, Color.yellow, TextAnchor.MiddleCenter);
            GUI.Label(new Rect(sw * 0.3f, notifyY, sw * 0.4f, smallSize * 1.5f),
                string.Format("Player {0}: {1}", nb.Object.InputAuthority.PlayerId, nb.lastPenaltyRule), otherStyle);
            notifyY += smallSize * 1.8f;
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
}
