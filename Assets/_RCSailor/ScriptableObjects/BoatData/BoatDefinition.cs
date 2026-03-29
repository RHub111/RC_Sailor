using UnityEngine;

/// <summary>
/// Defines all tunable properties for a boat class.
/// Add a new boat by creating a new BoatDefinition asset in this folder.
/// </summary>
[CreateAssetMenu(fileName = "NewBoat", menuName = "RCSailor/Boat Definition")]
public class BoatDefinition : ScriptableObject
{
    [Header("Identity")]
    public string boatName = "J/24";
    public Sprite boatIcon;
    public GameObject boatPrefab;

    [Header("Sail Control")]
    [Tooltip("How far out the main can be eased (degrees from centerline)")]
    public float mainSailMaxAngle = 85f;
    [Tooltip("How far in the main can be trimmed (degrees from centerline)")]
    public float mainSailMinAngle = 5f;
    [Tooltip("Jib trims this many degrees tighter than the main when sheeting in")]
    public float jibOffsetAngle = 8f;
    [Tooltip("Speed (degrees/sec) at which sails move when W or S is held")]
    public float sailTrimSpeed = 40f;

    [Header("Hull Performance")]
    [Tooltip("Maximum boat speed in knots")]
    public float maxSpeedKnots = 7.5f;
    [Tooltip("How quickly the boat accelerates")]
    public float accelerationRate = 0.8f;
    [Tooltip("How much drag slows the boat when sails are eased or stalled")]
    public float dragCoefficient = 0.15f;

    [Header("Steering")]
    [Tooltip("How fast the rudder turns the boat (degrees/sec)")]
    public float turnRate = 45f;
    [Tooltip("How much momentum is carried through a tack")]
    public float tackMomentumRetention = 0.6f;
    [Tooltip("How much momentum is carried through a gybe")]
    public float gybeMomentumRetention = 0.75f;

    [Header("Heel")]
    [Tooltip("Maximum heel angle in degrees")]
    public float maxHeelAngle = 22f;
    [Tooltip("How quickly the boat heels in response to wind pressure")]
    public float heelResponseRate = 1.5f;

    [Header("Collision")]
    [Tooltip("Radius used for boat-on-boat foul detection")]
    public float foulDetectionRadius = 2.5f;
    [Tooltip("Radius used for buoy hit detection")]
    public float buoyHitRadius = 1.5f;
}
