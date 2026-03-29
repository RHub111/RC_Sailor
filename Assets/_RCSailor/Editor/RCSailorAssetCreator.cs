using UnityEngine;
using UnityEditor;

/// <summary>
/// Creates default data assets needed to run the game.
/// Use: RC Sailor → Create Default Assets
/// </summary>
public static class RCSailorAssetCreator
{
    [MenuItem("RC Sailor/Create Default Assets")]
    public static void CreateDefaultAssets()
    {
        // ── AdminSettings ─────────────────────────────────────────────────────
        string adminPath = "Assets/Resources/AdminSettings.asset";
        AdminSettings admin = AssetDatabase.LoadAssetAtPath<AdminSettings>(adminPath);
        if (admin == null)
        {
            admin = ScriptableObject.CreateInstance<AdminSettings>();
            AssetDatabase.CreateAsset(admin, adminPath);
            Debug.Log("[RC Sailor] Created AdminSettings at " + adminPath);
        }

        // ── BoatDefinition (J/24) ─────────────────────────────────────────────
        string boatPath = "Assets/_RCSailor/ScriptableObjects/BoatData/J24_Definition.asset";
        BoatDefinition boat = AssetDatabase.LoadAssetAtPath<BoatDefinition>(boatPath);
        if (boat == null)
        {
            boat = ScriptableObject.CreateInstance<BoatDefinition>();
            boat.boatName = "J/24";
            boat.mainSailMaxAngle = 85f;
            boat.mainSailMinAngle = 5f;
            boat.jibOffsetAngle = 8f;
            boat.sailTrimSpeed = 40f;
            boat.maxSpeedKnots = 7.5f;
            boat.accelerationRate = 0.8f;
            boat.dragCoefficient = 0.15f;
            boat.turnRate = 45f;
            boat.tackMomentumRetention = 0.6f;
            boat.gybeMomentumRetention = 0.75f;
            boat.maxHeelAngle = 22f;
            boat.heelResponseRate = 1.5f;
            boat.foulDetectionRadius = 2.5f;
            boat.buoyHitRadius = 1.5f;
            AssetDatabase.CreateAsset(boat, boatPath);
            Debug.Log("[RC Sailor] Created J24_Definition at " + boatPath);
        }

        // ── WindSettings (Steady Breeze) ──────────────────────────────────────
        string windPath = "Assets/_RCSailor/ScriptableObjects/WindPresets/SteadyBreeze.asset";
        WindSettings wind = AssetDatabase.LoadAssetAtPath<WindSettings>(windPath);
        if (wind == null)
        {
            wind = ScriptableObject.CreateInstance<WindSettings>();
            wind.presetName = "Steady Breeze";
            wind.windSpeedKnots = 10f;
            wind.windDirectionDegrees = 270f;
            wind.enableWindShifts = false;
            wind.enableGusts = false;
            wind.enablePressureVariations = false;
            wind.enableWeatherChanges = false;
            wind.enableTidalCurrent = false;
            AssetDatabase.CreateAsset(wind, windPath);
            Debug.Log("[RC Sailor] Created SteadyBreeze wind preset at " + windPath);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // ── Auto-assign to scene objects ──────────────────────────────────────
        AssignAssetsToScene(boat, wind);

        EditorUtility.DisplayDialog("RC Sailor",
            "Default assets created and assigned!\n\n" +
            "- AdminSettings (Resources/)\n" +
            "- J24_Definition\n" +
            "- SteadyBreeze wind preset",
            "OK");
    }

    static void AssignAssetsToScene(BoatDefinition boat, WindSettings wind)
    {
        // Assign BoatDefinition to BoatController in the scene
        var boatController = Object.FindFirstObjectByType<BoatController>();
        if (boatController != null && boatController.boatDef == null)
        {
            boatController.boatDef = boat;
            EditorUtility.SetDirty(boatController);
            Debug.Log("[RC Sailor] Assigned J24_Definition to BoatController.");
        }

        // Assign WindSettings to WindSystem in the scene
        var windSystem = Object.FindFirstObjectByType<WindSystem>();
        if (windSystem != null && windSystem.settings == null)
        {
            windSystem.settings = wind;
            EditorUtility.SetDirty(windSystem);
            Debug.Log("[RC Sailor] Assigned SteadyBreeze to WindSystem.");
        }

        // Save scene changes
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
    }
}
