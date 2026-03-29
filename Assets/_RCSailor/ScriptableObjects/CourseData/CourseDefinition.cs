using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Defines a race course: venue, buoy positions, start line, and race direction.
/// Admins create these assets to build courses.
/// </summary>
[CreateAssetMenu(fileName = "NewCourse", menuName = "RCSailor/Course Definition")]
public class CourseDefinition : ScriptableObject
{
    [Header("Identity")]
    public string courseName = "New Course";
    public VenueType venue = VenueType.SanFranciscoBay;

    [Header("Start Line")]
    [Tooltip("World position of the pin end of the start line")]
    public Vector3 startLinePinPosition;
    [Tooltip("World position of the committee boat end of the start line")]
    public Vector3 startLineBoatPosition;

    [Header("Marks (Buoys)")]
    [Tooltip("Ordered list of marks to round. Boats must round them in order.")]
    public List<MarkDefinition> marks = new List<MarkDefinition>();

    [Header("Race Settings")]
    [Tooltip("Number of laps around the course")]
    [Range(1, 10)] public int lapCount = 1;
}

[System.Serializable]
public class MarkDefinition
{
    public string markName = "Mark 1";
    public Vector3 position;
    public BuoyStyle buoyStyle = BuoyStyle.OrangeInflatable;
    [Tooltip("Which side must the boat leave this mark on?")]
    public RoundingSide roundingSide = RoundingSide.Port;
}

public enum RoundingSide
{
    Port,       // Leave mark on port side (pass it on your left)
    Starboard   // Leave mark on starboard side (pass it on your right)
}

public enum BuoyStyle
{
    OrangeInflatable,
    YellowCan,
    RedNun,
    GreenCan,
    RacingMark
}

public enum VenueType
{
    SanFranciscoBay,
    ChesapeakeBay
}
