using UnityEngine;
using UnityEditor;
using Fusion;

/// <summary>
/// Automatically assigns the boat prefab to GameNetworkManager before entering play mode.
/// Prevents the "boatPrefab not assigned" error.
/// </summary>
[InitializeOnLoad]
public static class AutoAssignBoatPrefab
{
    static AutoAssignBoatPrefab()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingEditMode) return;

        var manager = Object.FindFirstObjectByType<GameNetworkManager>();
        if (manager == null) return;
        if (manager.boatPrefab != null) return;

        // Try loading from Resources path
        var prefab = AssetDatabase.LoadAssetAtPath<NetworkObject>("Assets/Resources/NetworkedBoat_J24.prefab");
        if (prefab == null)
        {
            // Fallback: search the project
            string[] guids = AssetDatabase.FindAssets("NetworkedBoat_J24 t:Prefab");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var candidate = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (candidate != null)
                {
                    var netObj = candidate.GetComponent<NetworkObject>();
                    if (netObj != null)
                    {
                        prefab = netObj;
                        break;
                    }
                }
            }
        }

        if (prefab != null)
        {
            manager.boatPrefab = prefab;
            EditorUtility.SetDirty(manager);
            Debug.Log("[AutoAssignBoatPrefab] Assigned boat prefab to GameNetworkManager.");
        }
        else
        {
            Debug.LogError("[AutoAssignBoatPrefab] Could not find NetworkedBoat_J24 prefab!");
        }
    }
}
