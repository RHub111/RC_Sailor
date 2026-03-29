using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Builds the basic HUD overlay for the race scene.
/// Use: RC Sailor → Build HUD
/// </summary>
public static class RCSailorHUDBuilder
{
    [MenuItem("RC Sailor/Build HUD")]
    public static void BuildHUD()
    {
        // Remove old HUD if it exists
        var old = GameObject.Find("HUD Canvas");
        if (old != null) Object.DestroyImmediate(old);

        // ── Canvas ────────────────────────────────────────────────────────────
        GameObject canvasGO = new GameObject("HUD Canvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGO.AddComponent<GraphicRaycaster>();

        // ── Wind Panel (top-left) ─────────────────────────────────────────────
        GameObject windPanel = CreatePanel(canvasGO.transform, "Wind Panel",
            new Vector2(130, 110), new Vector2(0f, 1f), new Vector2(75f, -65f));

        GameObject windTitleGO = CreateTMPLabel(windPanel.transform, "WindTitle", "WIND",
            new Vector2(0, 38), 14, Color.white);

        GameObject arrowGO = CreateTMPLabel(windPanel.transform, "WindArrow", "▲",
            new Vector2(0, 10), 32, Color.cyan);

        GameObject windSpeedGO = CreateTMPLabel(windPanel.transform, "WindSpeed", "10.0 kts",
            new Vector2(0, -35), 16, Color.cyan);

        // ── Boat Speed Panel (top-right) ──────────────────────────────────────
        GameObject speedPanel = CreatePanel(canvasGO.transform, "Speed Panel",
            new Vector2(130, 110), new Vector2(1f, 1f), new Vector2(-75f, -65f));

        CreateTMPLabel(speedPanel.transform, "SpeedTitle", "SPEED",
            new Vector2(0, 38), 14, Color.white);

        GameObject boatSpeedGO = CreateTMPLabel(speedPanel.transform, "BoatSpeed", "0.0 kts",
            new Vector2(0, -5), 28, Color.green);

        // ── Wind Indicator Component ──────────────────────────────────────────
        var windIndicator = canvasGO.AddComponent<WindIndicatorTMP>();
        windIndicator.arrowImage = arrowGO.GetComponent<RectTransform>();
        windIndicator.windSpeedText = windSpeedGO.GetComponent<TextMeshProUGUI>();
        windIndicator.boatSpeedText = boatSpeedGO.GetComponent<TextMeshProUGUI>();

        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("RC Sailor", "HUD built successfully!", "OK");
    }

    static GameObject CreatePanel(Transform parent, string name, Vector2 size,
        Vector2 anchor, Vector2 anchoredPos)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.55f);
        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = size;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        return go;
    }

    static GameObject CreateTMPLabel(Transform parent, string name, string text,
        Vector2 anchoredPos, float fontSize, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(120, 40);
        rect.anchoredPosition = anchoredPos;
        return go;
    }
}
