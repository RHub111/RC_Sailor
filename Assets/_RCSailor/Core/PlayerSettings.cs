using UnityEngine;

/// <summary>
/// Per-player runtime settings. Persisted via PlayerPrefs.
/// Users adjust these from the settings menu.
/// </summary>
public class PlayerSettings : MonoBehaviour
{
    public static PlayerSettings Instance { get; private set; }

    [Header("Difficulty")]
    public DifficultyLevel difficulty = DifficultyLevel.Beginner;

    [Header("Controls")]
    public bool useMouseSteering = false;
    public bool invertSteering = false;

    [Header("Sail Trim")]
    [Range(0f, 20f)] public float jibOffset = 8f;
    [Range(0f, 90f)] public float sailMaxAngle = 85f;
    [Range(0f, 30f)] public float sailMinAngle = 5f;

    [Header("Visuals")]
    public bool showTelltales = false;
    [Tooltip("Darkness of gust patches on water (0 = invisible, 1 = very dark)")]
    [Range(0f, 1f)] public float gustPatchDarkness = 0.5f;

    [Header("Tidal Current")]
    [Tooltip("Show tidal current direction arrow on HUD")]
    public bool showTidalCurrentArrow = true;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Load();
    }

    public void Save()
    {
        PlayerPrefs.SetInt("Difficulty", (int)difficulty);
        PlayerPrefs.SetInt("UseMouseSteering", useMouseSteering ? 1 : 0);
        PlayerPrefs.SetInt("InvertSteering", invertSteering ? 1 : 0);
        PlayerPrefs.SetFloat("JibOffset", jibOffset);
        PlayerPrefs.SetFloat("SailMaxAngle", sailMaxAngle);
        PlayerPrefs.SetFloat("SailMinAngle", sailMinAngle);
        PlayerPrefs.SetInt("ShowTelltales", showTelltales ? 1 : 0);
        PlayerPrefs.SetFloat("GustPatchDarkness", gustPatchDarkness);
        PlayerPrefs.SetInt("ShowTidalCurrentArrow", showTidalCurrentArrow ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void Load()
    {
        difficulty = (DifficultyLevel)PlayerPrefs.GetInt("Difficulty", 0);
        useMouseSteering = PlayerPrefs.GetInt("UseMouseSteering", 0) == 1;
        invertSteering = PlayerPrefs.GetInt("InvertSteering", 0) == 1;
        jibOffset = PlayerPrefs.GetFloat("JibOffset", 8f);
        sailMaxAngle = PlayerPrefs.GetFloat("SailMaxAngle", 85f);
        sailMinAngle = PlayerPrefs.GetFloat("SailMinAngle", 5f);
        showTelltales = PlayerPrefs.GetInt("ShowTelltales", 0) == 1;
        gustPatchDarkness = PlayerPrefs.GetFloat("GustPatchDarkness", 0.5f);
        showTidalCurrentArrow = PlayerPrefs.GetInt("ShowTidalCurrentArrow", 1) == 1;
    }
}
