using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Camera controller for RC Sailor.
/// The boat is ALWAYS dead center on screen in both views.
/// Toggle views with C key. Zoom with Up/Down arrows or +/- keys.
/// </summary>
public class RaceCameraController : MonoBehaviour
{
    public enum CameraMode { TopDown, ThirdPerson }

    [Header("Target")]
    public Transform target;

    [Header("Third Person Settings")]
    public float thirdPersonHeight = 6f;
    public float thirdPersonDistance = 12f;

    [Header("Top Down Settings")]
    public float topDownMinHeight = 20f;
    public float topDownMaxHeight = 80f;

    [Header("Zoom")]
    public float minZoomDistance = 5f;
    public float maxZoomDistance = 30f;
    public float zoomSpeed = 8f;

    [Header("State")]
    public CameraMode currentMode = CameraMode.ThirdPerson;

    private float _currentZoom = 12f;
    private Camera _cam;

    void Awake()
    {
        _cam = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        if (target == null) return;

        HandleZoom();
        HandleModeToggle();

        // Both modes: camera always centers on the boat
        switch (currentMode)
        {
            case CameraMode.TopDown:
                UpdateTopDown();
                break;
            case CameraMode.ThirdPerson:
                UpdateThirdPerson();
                break;
        }
    }

    void UpdateTopDown()
    {
        // Directly above the boat, looking straight down
        float height = Mathf.Lerp(topDownMinHeight, topDownMaxHeight, _currentZoom / maxZoomDistance);
        transform.position = new Vector3(target.position.x, target.position.y + height, target.position.z);
        transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    }

    void UpdateThirdPerson()
    {
        // Behind and above the boat, looking at it
        Vector3 behindBoat = -target.forward * _currentZoom + Vector3.up * thirdPersonHeight;
        transform.position = target.position + behindBoat;
        transform.LookAt(target.position);
    }

    void HandleZoom()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        float zoomInput = 0f;
        if (kb.upArrowKey.isPressed || kb.equalsKey.isPressed) zoomInput = -1f;
        if (kb.downArrowKey.isPressed || kb.minusKey.isPressed) zoomInput = 1f;

        if (zoomInput != 0f)
        {
            _currentZoom += zoomInput * zoomSpeed * Time.deltaTime;
            _currentZoom = Mathf.Clamp(_currentZoom, minZoomDistance, maxZoomDistance);
        }
    }

    void HandleModeToggle()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.cKey.wasPressedThisFrame)
        {
            currentMode = (currentMode == CameraMode.TopDown)
                ? CameraMode.ThirdPerson
                : CameraMode.TopDown;
        }
    }

    public void SwitchToThirdPerson() { currentMode = CameraMode.ThirdPerson; }
    public void SwitchToTopDown() { currentMode = CameraMode.TopDown; }
}
