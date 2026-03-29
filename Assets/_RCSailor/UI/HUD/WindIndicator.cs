using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays a wind direction arrow and speed readout on the HUD.
/// Attach to a UI Canvas GameObject.
/// </summary>
public class WindIndicator : MonoBehaviour
{
    [Header("References")]
    public RectTransform arrowImage;      // Arrow UI image that rotates
    public Text windSpeedText;            // "10 kts" label
    public Text boatSpeedText;            // "6.2 kts" label

    private WindSystem _windSystem;
    private BoatController _boat;

    void Start()
    {
        _windSystem = FindFirstObjectByType<WindSystem>();
        _boat = FindFirstObjectByType<BoatController>();
    }

    void Update()
    {
        if (_windSystem != null && arrowImage != null)
        {
            // Rotate arrow to show wind direction
            arrowImage.rotation = Quaternion.Euler(0f, 0f, -_windSystem.BaseDirection);

            if (windSpeedText != null)
                windSpeedText.text = $"{_windSystem.BaseSpeed:F1} kts";
        }

        if (_boat != null && boatSpeedText != null)
            boatSpeedText.text = $"{_boat.currentSpeedKnots:F1} kts";
    }
}
