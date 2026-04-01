using Fusion;

/// <summary>
/// Network input struct sent from each client to the host every tick.
/// </summary>
public struct BoatInput : INetworkInput
{
    public float steerInput;
    public float trimInput;
}
