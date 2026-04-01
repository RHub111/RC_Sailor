using UnityEngine;

/// <summary>
/// RRS Rule 11: Windward boat keeps clear when on the same tack and overlapping.
/// Windward/leeward is computed per-pair from wind direction, not stored on the boat.
/// </summary>
public class WindwardLeewardRule : SailingRule
{
    public WindwardLeewardRule()
    {
        Priority = 80;
        RuleName = "Windward/Leeward";
    }

    public override bool IsTriggered(BoatState a, BoatState b, float windDirectionDeg)
    {
        // Same tack + overlapping
        if (a.CurrentTack != b.CurrentTack) return false;
        return SailingUtils.AreOverlapping(a, b);
    }

    public override BoatState Apply(BoatState a, BoatState b, float windDirectionDeg)
    {
        // Compute windward/leeward fresh for this pair
        bool aIsWindward = SailingUtils.IsWindwardOf(a, b, windDirectionDeg);
        BoatState windward = aIsWindward ? a : b;

        Debug.Log($"[WindwardLeewardRule] Boat {windward.Player.PlayerId} (windward) must keep clear");
        return windward;
    }
}
