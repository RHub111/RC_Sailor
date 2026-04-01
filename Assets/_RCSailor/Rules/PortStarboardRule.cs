using UnityEngine;

/// <summary>
/// RRS Rule 10: Port tack gives way to starboard tack.
/// Triggers when two boats are on opposite tacks and close enough to matter.
/// </summary>
public class PortStarboardRule : SailingRule
{
    public PortStarboardRule()
    {
        Priority = 100;
        RuleName = "Port/Starboard";
    }

    public override bool IsTriggered(BoatState a, BoatState b, float windDirectionDeg)
    {
        if (a.CurrentTack == b.CurrentTack) return false;
        return SailingUtils.AreOverlapping(a, b);
    }

    public override BoatState Apply(BoatState a, BoatState b, float windDirectionDeg)
    {
        // Port tack boat must keep clear of starboard tack boat
        BoatState giveWay = null;

        if (a.CurrentTack == Tack.Port && b.CurrentTack == Tack.Starboard)
            giveWay = a;
        else if (b.CurrentTack == Tack.Port && a.CurrentTack == Tack.Starboard)
            giveWay = b;

        if (giveWay != null)
        {
            Debug.Log($"[PortStarboardRule] Boat {giveWay.Player.PlayerId} (port) must keep clear");
        }

        return giveWay;
    }
}
