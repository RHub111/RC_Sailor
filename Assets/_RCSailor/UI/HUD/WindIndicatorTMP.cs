using UnityEngine;
using TMPro;

/// <summary>
/// Updates the wind arrow direction and speed/boat speed readouts each frame.
/// </summary>
public class WindIndicatorTMP : MonoBehaviour
{
    [Header("References")]
    public RectTransform arrowImage;
    public TextMeshProUGUI windSpeedText;
    public TextMeshProUGUI boatSpeedText;

    private WindSystem _windSystem;
    private BoatController _boat;

    void Start()
    {
        _windSystem = FindFirstObjectByType<WindSystem>();
        _boat = FindFirstObjectByType<BoatController>();
    }

    void Update()
    {
        if (_windSystem != null)
        {
            if (arrowImage != null)
                arrowImage.rotation = Quaternion.Euler(0f, 0f, -_windSystem.BaseDirection);

            if (windSpeedText != null)
                windSpeedText.text = $"{_windSystem.BaseSpeed:F1} kts";
        }

        if (_boat != null && boatSpeedText != null)
            boatSpeedText.text = $"{_boat.currentSpeedKnots:F1} kts";
    }
}
