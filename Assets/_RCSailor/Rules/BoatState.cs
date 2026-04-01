using UnityEngine;
using Fusion;

/// <summary>
/// Runtime racing state for a boat, used by the rule engine.
/// Attach to each networked boat alongside NetworkedBoat and BoatController.
/// Wind direction comes from the existing WindSystem — no separate WindManager needed.
/// </summary>
public enum Tack { Port, Starboard }

[RequireComponent(typeof(NetworkedBoat))]
[RequireComponent(typeof(BoatController))]
public class BoatState : MonoBehaviour
{
    // Identity — PlayerRef for network penalty routing
    public PlayerRef Player { get; private set; }

    // State — updated each tick by the rule engine
    public Vector3 Position { get; private set; }
    public Vector3 Velocity { get; private set; }
    public float Heading { get; private set; }
    public Tack CurrentTack { get; private set; }

    // Components
    private NetworkedBoat _networkedBoat;
    private BoatController _boat;

    void Awake()
    {
        _networkedBoat = GetComponent<NetworkedBoat>();
        _boat = GetComponent<BoatController>();
    }

    /// <summary>
    /// Called by RuleEngine each tick (host only).
    /// Computes tack from heading vs wind direction at this boat's position.
    /// </summary>
    public void UpdateState(WindSystem windSystem)
    {
        Player = _networkedBoat.Object.InputAuthority;
        Position = transform.position;
        Heading = _boat.heading;

        // Compute velocity from heading + speed (no Rigidbody)
        float speedUnits = _boat.currentSpeedKnots * 0.514f;
        Velocity = transform.forward * speedUnits;

        // Determine tack from angle to wind
        Vector3 windDir3D = Vector3.zero;
        if (windSystem != null)
        {
            float windDeg = windSystem.GetWindDirectionAt(Position);
            float windRad = windDeg * Mathf.Deg2Rad;
            windDir3D = new Vector3(Mathf.Sin(windRad), 0f, Mathf.Cos(windRad));
        }

        float angleToWind = Vector3.SignedAngle(transform.forward, windDir3D, Vector3.up);
        CurrentTack = angleToWind > 0 ? Tack.Starboard : Tack.Port;
    }

    /// <summary>
    /// Access the NetworkedBoat for RPC calls (penalties).
    /// </summary>
    public NetworkedBoat GetNetworkedBoat() => _networkedBoat;

    /// <summary>
    /// Access the BoatController for applying penalties on the host.
    /// </summary>
    public BoatController GetBoatController() => _boat;
}

/// <summary>
/// Per-pair utility methods. These are computed fresh for each boat pair,
/// not stored on BoatState, because a boat can be windward of one opponent
/// and leeward of another simultaneously.
/// </summary>
public static class SailingUtils
{
    /// <summary>
    /// Two boats are overlapping when close enough that right-of-way rules apply.
    /// Roughly 2-3 boat lengths for a J/24 (~7.3m hull).
    /// </summary>
    public static bool AreOverlapping(BoatState a, BoatState b)
    {
        float distance = Vector3.Distance(a.Position, b.Position);
        return distance < 5f; // ~2 boat lengths
    }

    /// <summary>
    /// Determines which boat is windward. The windward boat is further upwind.
    /// Returns true if A is windward of B.
    /// </summary>
    public static bool IsWindwardOf(BoatState a, BoatState b, float windDirectionDeg)
    {
        float windRad = windDirectionDeg * Mathf.Deg2Rad;
        Vector3 windVector = new Vector3(Mathf.Sin(windRad), 0f, Mathf.Cos(windRad));

        // Project positions onto the wind axis — higher value = more upwind
        float aUpwind = Vector3.Dot(a.Position, -windVector);
        float bUpwind = Vector3.Dot(b.Position, -windVector);

        return aUpwind > bUpwind;
    }
}
