using UnityEngine;

/// <summary>
/// RRS Rule 14: Avoiding contact. Highest priority.
/// Triggers when boats are dangerously close regardless of right-of-way.
/// Both boats should attempt to avoid contact.
/// </summary>
public class CollisionRule : SailingRule
{
    private const float CollisionDistance = 2.0f; // adjust for boat size

    public CollisionRule()
    {
        Priority = 200; // Highest priority — always checked first
        RuleName = "Collision";
    }

    public override bool IsTriggered(BoatState a, BoatState b, float windDirectionDeg)
    {
        float distance = Vector3.Distance(a.Position, b.Position);
        return distance < CollisionDistance;
    }

    public override BoatState Apply(BoatState a, BoatState b, float windDirectionDeg)
    {
        // Determine which boat is the give-way boat based on other rules
        // For collision, we penalize the boat that had the obligation to keep clear

        // Check tack first (port/starboard)
        if (a.CurrentTack != b.CurrentTack)
        {
            BoatState portBoat = a.CurrentTack == Tack.Port ? a : b;
            Debug.Log($"[CollisionRule] Contact! Boat {portBoat.Player.PlayerId} (port tack) at fault");
            return portBoat;
        }

        // Same tack — windward boat at fault
        bool aIsWindward = SailingUtils.IsWindwardOf(a, b, windDirectionDeg);
        BoatState windward = aIsWindward ? a : b;
        Debug.Log($"[CollisionRule] Contact! Boat {windward.Player.PlayerId} (windward) at fault");
        return windward;
    }
}
