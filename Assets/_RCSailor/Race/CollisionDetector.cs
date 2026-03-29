using UnityEngine;

/// <summary>
/// Detects boat-on-boat fouls and buoy hits.
/// Attach to each boat. Reads penalty durations from AdminSettings at runtime.
/// </summary>
[RequireComponent(typeof(BoatController))]
public class CollisionDetector : MonoBehaviour
{
    private BoatController _boat;
    private AdminSettings _adminSettings;

    void Start()
    {
        _boat = GetComponent<BoatController>();

        // Load admin settings from Resources folder
        _adminSettings = Resources.Load<AdminSettings>("AdminSettings");
        if (_adminSettings == null)
            Debug.LogWarning("[CollisionDetector] AdminSettings not found in Resources folder.");
    }

    void OnTriggerEnter(Collider other)
    {
        if (_boat.isPenalized) return;

        // Boat-on-boat foul
        if (other.CompareTag("Boat"))
        {
            float penalty = _adminSettings != null ? _adminSettings.boatFoulPenaltySeconds : 5f;
            _boat.ApplyPenalty(penalty);
            Debug.Log($"[Foul] {gameObject.name} fouled {other.gameObject.name}. Penalty: {penalty}s");
        }

        // Buoy hit
        if (other.CompareTag("Buoy"))
        {
            float penalty = _adminSettings != null ? _adminSettings.buoyHitPenaltySeconds : 3f;
            _boat.ApplyPenalty(penalty);
            Debug.Log($"[Buoy Hit] {gameObject.name} hit buoy {other.gameObject.name}. Penalty: {penalty}s");
        }
    }
}
