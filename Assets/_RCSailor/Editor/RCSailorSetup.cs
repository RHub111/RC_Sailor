using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor utility — builds the RC Sailor race scene from scratch.
/// Use: top menu → RC Sailor → Setup Race Scene
/// </summary>
public static class RCSailorSetup
{
    [MenuItem("RC Sailor/Setup Race Scene")]
    public static void SetupRaceScene()
    {
        // Create a new scene
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ── Lighting ─────────────────────────────────────────────────────────
        GameObject sunGO = new GameObject("Directional Light (Sun)");
        var sun = sunGO.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.2f;
        sun.color = new Color(1f, 0.95f, 0.85f);
        sunGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // ── Water Plane ───────────────────────────────────────────────────────
        GameObject water = GameObject.CreatePrimitive(PrimitiveType.Plane);
        water.name = "Water";
        water.transform.localScale = new Vector3(50f, 1f, 50f); // 500x500 units
        water.tag = "Water";

        // Assign a blue material so it looks like water
        var waterMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        waterMat.color = new Color(0.05f, 0.35f, 0.6f, 1f);
        waterMat.SetFloat("_Smoothness", 0.85f);
        water.GetComponent<Renderer>().material = waterMat;
        AssetDatabase.CreateAsset(waterMat, "Assets/_RCSailor/Water/WaterMaterial.mat");

        // ── Wind System ───────────────────────────────────────────────────────
        GameObject windGO = new GameObject("Wind System");
        windGO.AddComponent<WindSystem>();
        windGO.AddComponent<WindVisualRenderer>();

        // ── Race Manager ──────────────────────────────────────────────────────
        GameObject raceGO = new GameObject("Race Manager");
        // RaceManager will be added in a later phase

        // ── Player Settings (singleton) ─────────────────────────────────────
        GameObject playerSettingsGO = new GameObject("Player Settings");
        playerSettingsGO.AddComponent<PlayerSettings>();

        // ── HUD Display ─────────────────────────────────────────────────────
        GameObject hudGO = new GameObject("HUD Display");
        hudGO.AddComponent<HUDDisplay>();

        // ── Placeholder Boat ──────────────────────────────────────────────────
        GameObject boat = CreatePlaceholderBoat();
        boat.transform.position = new Vector3(0f, 0.3f, -20f);

        // ── Camera Rig ────────────────────────────────────────────────────────
        GameObject camRig = new GameObject("Camera Rig");
        GameObject camGO = new GameObject("Main Camera");
        camGO.transform.SetParent(camRig.transform);
        var cam = camGO.AddComponent<Camera>();
        cam.tag = "MainCamera";
        camGO.AddComponent<AudioListener>();
        var cameraController = camGO.AddComponent<RaceCameraController>();
        cameraController.target = boat.transform;

        // Start in top-down for pre-race
        camGO.transform.position = new Vector3(0f, 80f, 0f);
        camGO.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        // ── Start Line ────────────────────────────────────────────────────────
        CreateStartLine();

        // ── Sample Buoys ─────────────────────────────────────────────────────
        CreateBuoy("Mark 1 (Windward)", new Vector3(0f, 0.5f, 80f));
        CreateBuoy("Mark 2 (Leeward)", new Vector3(0f, 0.5f, -60f));

        // Save scene
        string scenePath = "Assets/_RCSailor/Scenes/RaceScene.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        AssetDatabase.Refresh();

        Debug.Log("[RC Sailor] Race scene created at: " + scenePath);
        EditorUtility.DisplayDialog("RC Sailor Setup", "Race scene created successfully!\n\nScene saved to: " + scenePath, "Great!");
    }

    // ── Boat Builder ──────────────────────────────────────────────────────────

    static GameObject CreatePlaceholderBoat()
    {
        // Root
        GameObject boat = new GameObject("Boat_J24_Player1");
        boat.tag = "Boat";

        // Hull (visual + physics root)
        GameObject hull = GameObject.CreatePrimitive(PrimitiveType.Cube);
        hull.name = "Hull";
        hull.transform.SetParent(boat.transform);
        hull.transform.localPosition = Vector3.zero;
        hull.transform.localScale = new Vector3(1.2f, 0.4f, 4f); // narrow, long boat shape

        var hullMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        hullMat.color = new Color(0.9f, 0.9f, 0.9f); // white hull
        hull.GetComponent<Renderer>().material = hullMat;
        AssetDatabase.CreateAsset(hullMat, "Assets/_RCSailor/Boats/J24/Materials/HullMaterial.mat");

        // Remove hull collider — we use a trigger on the boat root instead
        Object.DestroyImmediate(hull.GetComponent<Collider>());

        // Mast
        GameObject mast = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        mast.name = "Mast";
        mast.transform.SetParent(hull.transform);
        mast.transform.localPosition = new Vector3(0f, 2f, 0.3f);
        mast.transform.localScale = new Vector3(0.05f, 2f, 0.05f);
        mast.GetComponent<Renderer>().material = hullMat;
        Object.DestroyImmediate(mast.GetComponent<Collider>());

        // Mainsail pivot (attached to mast base)
        GameObject mainSailPivot = new GameObject("MainSail_Pivot");
        mainSailPivot.transform.SetParent(hull.transform);
        mainSailPivot.transform.localPosition = new Vector3(0f, 1.5f, 0.3f);

        GameObject mainSail = GameObject.CreatePrimitive(PrimitiveType.Quad);
        mainSail.name = "MainSail";
        mainSail.transform.SetParent(mainSailPivot.transform);
        mainSail.transform.localPosition = new Vector3(0f, 0.8f, -0.9f);
        mainSail.transform.localScale = new Vector3(1.5f, 2f, 1f);
        var sailMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        sailMat.color = new Color(0.95f, 0.95f, 0.85f); // cream white sail
        sailMat.SetFloat("_Cull", 0); // double-sided
        mainSail.GetComponent<Renderer>().material = sailMat;
        AssetDatabase.CreateAsset(sailMat, "Assets/_RCSailor/Boats/J24/Materials/SailMaterial.mat");
        Object.DestroyImmediate(mainSail.GetComponent<Collider>());

        // Jib pivot
        GameObject jibPivot = new GameObject("Jib_Pivot");
        jibPivot.transform.SetParent(hull.transform);
        jibPivot.transform.localPosition = new Vector3(0f, 0.8f, 1.2f);

        GameObject jib = GameObject.CreatePrimitive(PrimitiveType.Quad);
        jib.name = "Jib";
        jib.transform.SetParent(jibPivot.transform);
        jib.transform.localPosition = new Vector3(0f, 0.4f, -0.6f);
        jib.transform.localScale = new Vector3(1f, 1.2f, 1f);
        jib.GetComponent<Renderer>().material = sailMat;
        Object.DestroyImmediate(jib.GetComponent<Collider>());

        // Trigger collider on root for foul detection
        var trigger = boat.AddComponent<CapsuleCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.5f;
        trigger.height = 4.5f;
        trigger.direction = 2; // Z axis (forward/back)

        // Rigidbody (kinematic — we drive movement manually)
        var rb = boat.AddComponent<Rigidbody>();
        rb.isKinematic = true;

        // BoatController
        var controller = boat.AddComponent<BoatController>();
        controller.mainSailPivot = mainSailPivot.transform;
        controller.jibPivot = jibPivot.transform;
        controller.hullTransform = hull.transform;

        // CollisionDetector
        boat.AddComponent<CollisionDetector>();

        return boat;
    }

    // ── Course Helpers ────────────────────────────────────────────────────────

    static void CreateStartLine()
    {
        GameObject startLine = new GameObject("Start Line");

        // Pin end
        GameObject pin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pin.name = "StartLine_Pin";
        pin.transform.SetParent(startLine.transform);
        pin.transform.position = new Vector3(-15f, 0.5f, -30f);
        pin.transform.localScale = new Vector3(0.4f, 1f, 0.4f);
        var orangeMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        orangeMat.color = Color.red;
        pin.GetComponent<Renderer>().material = orangeMat;

        // Committee boat end
        GameObject committee = GameObject.CreatePrimitive(PrimitiveType.Cube);
        committee.name = "StartLine_CommitteeBoat";
        committee.transform.SetParent(startLine.transform);
        committee.transform.position = new Vector3(15f, 0.5f, -30f);
        committee.transform.localScale = new Vector3(3f, 1f, 6f);
        var yellowMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        yellowMat.color = Color.yellow;
        committee.GetComponent<Renderer>().material = yellowMat;

        // Visual line between them (thin cube)
        GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
        line.name = "StartLine_Visual";
        line.transform.SetParent(startLine.transform);
        line.transform.position = new Vector3(0f, 0.2f, -30f);
        line.transform.localScale = new Vector3(30f, 0.05f, 0.15f);
        var lineMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        lineMat.color = Color.white;
        line.GetComponent<Renderer>().material = lineMat;

        Object.DestroyImmediate(line.GetComponent<Collider>());
    }

    static void CreateBuoy(string markName, Vector3 position)
    {
        GameObject buoy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        buoy.name = markName;
        buoy.tag = "Buoy";
        buoy.transform.position = position;
        buoy.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);

        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = new Color(1f, 0.4f, 0f); // orange
        buoy.GetComponent<Renderer>().material = mat;

        // Trigger for buoy hit detection
        buoy.GetComponent<SphereCollider>().isTrigger = true;
    }
}
