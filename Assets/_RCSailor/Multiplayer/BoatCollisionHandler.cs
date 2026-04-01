using UnityEngine;
using Fusion;

/// <summary>
/// Handles boat-to-boat collision with bounce physics.
/// Bounce intensity is admin-adjustable.
/// Runs on the host; results are synced via NetworkedBoat state.
/// </summary>
[RequireComponent(typeof(NetworkedBoat))]
public class BoatCollisionHandler : NetworkBehaviour
{
    private NetworkedBoat _networkedBoat;
    private BoatController _boat;
    private AdminSettings _adminSettings;
    private float _bounceCooldown;

    public override void Spawned()
    {
        _networkedBoat = GetComponent<NetworkedBoat>();
        _boat = GetComponent<BoatController>();
        _adminSettings = Resources.Load<AdminSettings>("AdminSettings");
    }

    void OnTriggerEnter(Collider other)
    {
        if (!HasStateAuthority) return; // host only
        if (_bounceCooldown > 0f) return;

        // Boat-to-boat collision
        var otherBoat = other.GetComponentInParent<BoatCollisionHandler>();
        if (otherBoat != null)
        {
            HandleBoatCollision(otherBoat);
            _bounceCooldown = 1f; // prevent repeated bounces
        }

        // Buoy collision (tag-based)
        if (other.CompareTag("Buoy"))
        {
            HandleBuoyCollision();
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (_bounceCooldown > 0f)
            _bounceCooldown -= Runner.DeltaTime;
    }

    void HandleBoatCollision(BoatCollisionHandler other)
    {
        float intensity = _adminSettings != null ? _adminSettings.bounceIntensity : 0.5f;

        // Calculate bounce direction
        Vector3 pushDir = (transform.position - other.transform.position).normalized;
        pushDir.y = 0f;

        // Bounce both boats apart (physical separation only — no penalty)
        float bounceForce = intensity * 5f;
        transform.position += pushDir * bounceForce * Runner.DeltaTime * 10f;
        other.transform.position -= pushDir * bounceForce * Runner.DeltaTime * 10f;

        // Fault-based penalty is handled by CollisionRule in the RuleEngine.
        // This handler only does the physical bounce.
        Debug.Log($"[BoatCollisionHandler] Boat-to-boat bounce. Intensity: {intensity}");
    }

    void HandleBuoyCollision()
    {
        float duration = _adminSettings != null ? _adminSettings.buoyHitPenaltySeconds : 3f;

        if (_boat != null)
        {
            _boat.ApplyPenalty(duration);
        }

        // Broadcast to all clients
        if (_networkedBoat != null)
        {
            _networkedBoat.RPC_Penalize(_networkedBoat.Object.InputAuthority, "Buoy Hit", duration);
        }
    }
}
