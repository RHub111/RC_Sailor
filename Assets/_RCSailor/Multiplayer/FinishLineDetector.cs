using UnityEngine;
using Fusion;

/// <summary>
/// Detects when a boat crosses the finish line.
/// Place this on a trigger collider at the finish line.
/// Reports to RaceStateManager on the host.
/// </summary>
[RequireComponent(typeof(Collider))]
public class FinishLineDetector : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        var networkedBoat = other.GetComponentInParent<NetworkedBoat>();
        if (networkedBoat == null) return;

        // Only process on host
        if (!networkedBoat.HasStateAuthority) return;

        // Already finished or DNF
        if (networkedBoat.NetFinishPosition > 0 || networkedBoat.NetDNF) return;

        // Must be racing
        var rsm = RaceStateManager.Instance;
        if (rsm == null || rsm.CurrentState != RaceStateManager.RaceState.Racing) return;

        // Record the finish
        rsm.RecordFinish(networkedBoat.Object.InputAuthority, rsm.RaceTimer);
    }
}
