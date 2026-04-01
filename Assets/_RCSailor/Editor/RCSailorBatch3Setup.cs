using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Editor utility — sets up the scene for Batch 3 multiplayer.
/// Adds: GameNetworkManager, RaceStateManager, LobbyUI, RuleEngine, NetworkedWindSync, FinishLine.
/// Use: top menu → RC Sailor → Setup Batch 3 Multiplayer
/// </summary>
public static class RCSailorBatch3Setup
{
    [MenuItem("RC Sailor/Setup Batch 3 Multiplayer")]
    public static void SetupMultiplayer()
    {
        // ── GameNetworkManager (singleton, survives scene loads) ────────────
        var netManagerGO = FindOrCreate("GameNetworkManager");
        if (netManagerGO.GetComponent<GameNetworkManager>() == null)
            netManagerGO.AddComponent<GameNetworkManager>();

        // ── Lobby UI ───────────────────────────────────────────────────────
        if (netManagerGO.GetComponent<LobbyUI>() == null)
            netManagerGO.AddComponent<LobbyUI>();

        // ── Race State Manager ─────────────────────────────────────────────
        // This needs a NetworkObject — will be added when Fusion compiles
        var raceGO = FindOrCreate("Race Manager");

        // ── Rule Engine (replaces old Rule Enforcer) ─────────────────────
        // Remove old Rule Enforcer if it exists (may have missing script)
        var oldEnforcer = GameObject.Find("Rule Enforcer");
        if (oldEnforcer != null)
        {
            Object.DestroyImmediate(oldEnforcer);
            Debug.Log("[Batch3Setup] Removed old 'Rule Enforcer' GameObject");
        }

        var rulesGO = FindOrCreate("Rule Engine");
        // RuleEngine and NetworkObject will be added after Fusion compiles

        // ── Wind Sync ──────────────────────────────────────────────────────
        var windGO = GameObject.Find("Wind System");
        if (windGO != null)
        {
            Debug.Log("[Batch3Setup] Wind System found — NetworkedWindSync will be added after Fusion import.");
        }

        // ── Finish Line ────────────────────────────────────────────────────
        var finishGO = FindOrCreate("Finish Line");
        if (finishGO.GetComponent<Collider>() == null)
        {
            var col = finishGO.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(30f, 5f, 1f);
        }
        if (finishGO.GetComponent<FinishLineDetector>() == null)
            finishGO.AddComponent<FinishLineDetector>();
        // Place finish line near the leeward mark
        finishGO.transform.position = new Vector3(0f, 0.5f, -55f);

        // ── Spawn Points ───────────────────────────────────────────────────
        var spawnParent = FindOrCreate("Spawn Points");
        var netManager = netManagerGO.GetComponent<GameNetworkManager>();
        if (spawnParent.transform.childCount == 0)
        {
            Transform[] points = new Transform[6];
            for (int i = 0; i < 6; i++)
            {
                var sp = new GameObject($"SpawnPoint_{i + 1}");
                sp.transform.SetParent(spawnParent.transform);
                sp.transform.position = new Vector3(-12f + i * 5f, 0.3f, -25f);
                points[i] = sp.transform;
            }
            netManager.spawnPoints = points;
        }

        // Save
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("[RC Sailor] Batch 3 multiplayer setup complete!");
        Debug.Log("[RC Sailor] NEXT STEPS:");
        Debug.Log("  1. Wait for Photon Fusion package to import (check Package Manager)");
        Debug.Log("  2. Add NetworkObject component to: Race Manager, Rule Enforcer, Wind System, and the Boat prefab");
        Debug.Log("  3. Add NetworkedBoat + BoatCollisionHandler to the Boat prefab");
        Debug.Log("  4. Add RaceStateManager to Race Manager");
        Debug.Log("  5. Add NetworkObject + RuleEngine to Rule Engine");
        Debug.Log("  6. Add NetworkedWindSync to Wind System");
        Debug.Log("  7. Create a boat prefab and assign it to GameNetworkManager.boatPrefab");

        EditorUtility.DisplayDialog("RC Sailor — Batch 3",
            "Multiplayer scaffolding added!\n\n" +
            "Wait for Photon Fusion to finish importing, then:\n" +
            "1. Add NetworkObject to networked GameObjects\n" +
            "2. Create a boat NetworkPrefab\n" +
            "3. Assign it to GameNetworkManager\n\n" +
            "See Console for detailed steps.",
            "Got it!");
    }

    static GameObject FindOrCreate(string name)
    {
        var go = GameObject.Find(name);
        if (go == null)
        {
            go = new GameObject(name);
            Debug.Log($"[Batch3Setup] Created: {name}");
        }
        return go;
    }
}
