using UnityEngine;
using UnityEditor;
using Fusion;

/// <summary>
/// Creates a networked boat prefab and wires it up to GameNetworkManager.
/// Use: RC Sailor → Create Networked Boat Prefab
/// </summary>
public static class CreateNetworkedBoatPrefab
{
    [MenuItem("RC Sailor/Create Networked Boat Prefab")]
    public static void Create()
    {
        // ── Build the boat hierarchy (same as RCSailorSetup) ────────────────
        GameObject boat = new GameObject("NetworkedBoat_J24");
        boat.tag = "Boat";

        // Hull
        GameObject hull = GameObject.CreatePrimitive(PrimitiveType.Cube);
        hull.name = "Hull";
        hull.transform.SetParent(boat.transform);
        hull.transform.localPosition = Vector3.zero;
        hull.transform.localScale = new Vector3(1.2f, 0.4f, 4f);

        var hullMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_RCSailor/Boats/J24/Materials/HullMaterial.mat");
        if (hullMat != null) hull.GetComponent<Renderer>().material = hullMat;
        Object.DestroyImmediate(hull.GetComponent<Collider>());

        // Mast
        GameObject mast = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        mast.name = "Mast";
        mast.transform.SetParent(hull.transform);
        mast.transform.localPosition = new Vector3(0f, 2f, 0.3f);
        mast.transform.localScale = new Vector3(0.05f, 2f, 0.05f);
        if (hullMat != null) mast.GetComponent<Renderer>().material = hullMat;
        Object.DestroyImmediate(mast.GetComponent<Collider>());

        // MainSail pivot
        GameObject mainSailPivot = new GameObject("MainSail_Pivot");
        mainSailPivot.transform.SetParent(hull.transform);
        mainSailPivot.transform.localPosition = new Vector3(0f, 1.5f, 0.3f);

        GameObject mainSail = GameObject.CreatePrimitive(PrimitiveType.Quad);
        mainSail.name = "MainSail";
        mainSail.transform.SetParent(mainSailPivot.transform);
        mainSail.transform.localPosition = new Vector3(0f, 0.8f, -0.9f);
        mainSail.transform.localScale = new Vector3(1.5f, 2f, 1f);
        var sailMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_RCSailor/Boats/J24/Materials/SailMaterial.mat");
        if (sailMat != null) mainSail.GetComponent<Renderer>().material = sailMat;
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
        if (sailMat != null) jib.GetComponent<Renderer>().material = sailMat;
        Object.DestroyImmediate(jib.GetComponent<Collider>());

        // Trigger collider for collision detection
        var trigger = boat.AddComponent<CapsuleCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.5f;
        trigger.height = 4.5f;
        trigger.direction = 2; // Z axis

        // Rigidbody
        var rb = boat.AddComponent<Rigidbody>();
        rb.isKinematic = true;

        // ── Core components ─────────────────────────────────────────────────
        var controller = boat.AddComponent<BoatController>();
        controller.mainSailPivot = mainSailPivot.transform;
        controller.jibPivot = jibPivot.transform;
        controller.hullTransform = hull.transform;

        boat.AddComponent<CollisionDetector>();

        // ── Network components ──────────────────────────────────────────────
        var netObj = boat.AddComponent<NetworkObject>();
        boat.AddComponent<NetworkedBoat>();
        boat.AddComponent<BoatCollisionHandler>();
        boat.AddComponent<BoatState>();

        // ── Save as prefab ──────────────────────────────────────────────────
        // Save to Resources so it can be auto-loaded at runtime
        string prefabDir = "Assets/Resources";
        if (!AssetDatabase.IsValidFolder(prefabDir))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        string prefabPath = prefabDir + "/NetworkedBoat_J24.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(boat, prefabPath);
        Object.DestroyImmediate(boat); // clean up scene object

        // ── Assign to GameNetworkManager ────────────────────────────────────
        var netManager = Object.FindFirstObjectByType<GameNetworkManager>();
        if (netManager != null)
        {
            var netObjOnPrefab = prefab.GetComponent<NetworkObject>();
            netManager.boatPrefab = netObjOnPrefab;
            EditorUtility.SetDirty(netManager);
            Debug.Log("[RC Sailor] Boat prefab assigned to GameNetworkManager!");
        }
        else
        {
            Debug.LogWarning("[RC Sailor] GameNetworkManager not found in scene. Please assign boatPrefab manually.");
        }

        AssetDatabase.Refresh();
        Debug.Log($"[RC Sailor] Networked boat prefab created at: {prefabPath}");

        EditorUtility.DisplayDialog("RC Sailor",
            $"Networked boat prefab created!\n\nSaved to: {prefabPath}\n\nAssigned to GameNetworkManager.",
            "Great!");
    }
}
