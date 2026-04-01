using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Fixes the existing RaceScene for Batch 2:
/// - Removes the old broken HUD Canvas
/// - Adds PlayerSettings singleton if missing
/// - Ensures HUDDisplay is present
/// Use: RC Sailor > Fix Scene for Batch 2
/// </summary>
public static class RCSailorSceneFixer
{
    [MenuItem("RC Sailor/Fix Scene for Batch 2")]
    public static void FixScene()
    {
        int fixes = 0;

        // ── Remove old HUD Canvas ───────────────────────────────────────────
        var oldCanvas = GameObject.Find("HUD Canvas");
        if (oldCanvas != null)
        {
            Object.DestroyImmediate(oldCanvas);
            Debug.Log("[RC Sailor] Removed old HUD Canvas (was blocking OnGUI HUD).");
            fixes++;
        }

        // ── Add PlayerSettings if missing ───────────────────────────────────
        var existingPS = Object.FindFirstObjectByType<PlayerSettings>();
        if (existingPS == null)
        {
            GameObject psGO = new GameObject("Player Settings");
            psGO.AddComponent<PlayerSettings>();
            Debug.Log("[RC Sailor] Added PlayerSettings to scene.");
            fixes++;
        }

        // ── Ensure HUDDisplay exists ────────────────────────────────────────
        var existingHUD = Object.FindFirstObjectByType<HUDDisplay>();
        if (existingHUD == null)
        {
            GameObject hudGO = new GameObject("HUD Display");
            hudGO.AddComponent<HUDDisplay>();
            Debug.Log("[RC Sailor] Added HUDDisplay to scene.");
            fixes++;
        }

        // ── Remove any stray WindIndicator / WindIndicatorTMP components ────
        var oldWI = Object.FindFirstObjectByType<WindIndicator>();
        if (oldWI != null)
        {
            Object.DestroyImmediate(oldWI);
            Debug.Log("[RC Sailor] Removed old WindIndicator component.");
            fixes++;
        }

        var oldWITMP = Object.FindFirstObjectByType<WindIndicatorTMP>();
        if (oldWITMP != null)
        {
            Object.DestroyImmediate(oldWITMP);
            Debug.Log("[RC Sailor] Removed old WindIndicatorTMP component.");
            fixes++;
        }

        // ── Add WindVisualRenderer to WindSystem if missing ────────────────
        var windSystem = Object.FindFirstObjectByType<WindSystem>();
        if (windSystem != null && windSystem.GetComponent<WindVisualRenderer>() == null)
        {
            windSystem.gameObject.AddComponent<WindVisualRenderer>();
            EditorUtility.SetDirty(windSystem.gameObject);
            Debug.Log("[RC Sailor] Added WindVisualRenderer to WindSystem.");
            fixes++;
        }

        // ── Set hasCrossedStartLine true for testing ──────────────────────
        var boatCtrl = Object.FindFirstObjectByType<BoatController>();
        if (boatCtrl != null)
        {
            boatCtrl.hasCrossedStartLine = true;
            EditorUtility.SetDirty(boatCtrl);
            Debug.Log("[RC Sailor] Set hasCrossedStartLine = true for testing.");
            fixes++;
        }

        // ── Fix camera mode to ThirdPerson ─────────────────────────────────
        var cam = Object.FindFirstObjectByType<RaceCameraController>();
        if (cam != null && cam.currentMode == RaceCameraController.CameraMode.TopDown)
        {
            cam.currentMode = RaceCameraController.CameraMode.ThirdPerson;
            EditorUtility.SetDirty(cam);
            Debug.Log("[RC Sailor] Set camera to ThirdPerson mode.");
            fixes++;
        }

        // ── Ensure boat is tagged correctly ─────────────────────────────────
        var boat = Object.FindFirstObjectByType<BoatController>();
        if (boat != null && !boat.gameObject.CompareTag("Boat"))
        {
            try
            {
                boat.gameObject.tag = "Boat";
                EditorUtility.SetDirty(boat.gameObject);
                Debug.Log("[RC Sailor] Tagged boat as 'Boat'.");
                fixes++;
            }
            catch { Debug.LogWarning("[RC Sailor] Could not set Boat tag — run Setup Tags first."); }
        }

        // ── Save ────────────────────────────────────────────────────────────
        EditorSceneManager.SaveOpenScenes();

        if (fixes > 0)
        {
            EditorUtility.DisplayDialog("RC Sailor — Scene Fixed",
                $"Applied {fixes} fix(es):\n\n" +
                "- Removed old HUD Canvas (was blocking new HUD)\n" +
                "- Added PlayerSettings (enables mouse controls + difficulty)\n" +
                "- Ensured HUDDisplay is present\n\n" +
                "Hit Play to test!",
                "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("RC Sailor", "Scene looks good — no fixes needed.", "OK");
        }
    }
}
