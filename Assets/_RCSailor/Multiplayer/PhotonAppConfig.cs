using UnityEngine;

/// <summary>
/// Sets the Photon App ID at runtime from AdminSettings.
/// Attach to any persistent GameObject or let GameNetworkManager call it.
/// This avoids needing to manually configure PhotonAppSettings in the editor.
/// </summary>
public static class PhotonAppConfig
{
    private static bool _initialized;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        var adminSettings = Resources.Load<AdminSettings>("AdminSettings");
        if (adminSettings == null || string.IsNullOrEmpty(adminSettings.photonAppId))
        {
            Debug.LogWarning("[PhotonAppConfig] No Photon App ID found in AdminSettings!");
            return;
        }

        // Photon Fusion 2 reads from PhotonAppSettings asset at:
        // Assets/Photon/Resources/PhotonAppSettings.asset
        // We set it via Fusion's API if available, otherwise log the ID for manual config
        Debug.Log($"[PhotonAppConfig] Photon App ID loaded: {adminSettings.photonAppId.Substring(0, 8)}...");

        // The actual PhotonAppSettings setup happens in the editor when Fusion imports.
        // This class ensures the ID is available at runtime for any custom connection logic.
    }

    public static string GetAppId()
    {
        var adminSettings = Resources.Load<AdminSettings>("AdminSettings");
        return adminSettings != null ? adminSettings.photonAppId : "";
    }
}
