using UnityEngine;

/// <summary>
/// Resolves what features are active for a given difficulty level.
/// Reads admin settings for adjustable parameters.
/// </summary>
public static class DifficultyConfig
{
    /// <summary>Do gust patches appear?</summary>
    public static bool GustsEnabled(DifficultyLevel level)
    {
        return level >= DifficultyLevel.Intermediate;
    }

    /// <summary>Do pressure variations appear?</summary>
    public static bool PressureVariationsEnabled(DifficultyLevel level)
    {
        return level >= DifficultyLevel.Advanced;
    }

    /// <summary>Do weather changes (building/dying/storms) occur?</summary>
    public static bool WeatherChangesEnabled(DifficultyLevel level)
    {
        return level >= DifficultyLevel.Advanced;
    }

    /// <summary>Is tidal current variable (shore/depth effects) or uniform?</summary>
    public static bool VariableTidalCurrent(DifficultyLevel level)
    {
        return level >= DifficultyLevel.Intermediate;
    }

    /// <summary>Returns trim forgiveness for the given difficulty (0 = precise, 1 = very forgiving).</summary>
    public static float GetTrimForgiveness(DifficultyLevel level, AdminSettings admin)
    {
        if (admin == null) return 0.5f;
        switch (level)
        {
            case DifficultyLevel.Beginner:     return admin.beginnerTrimForgiveness;
            case DifficultyLevel.Intermediate:  return admin.intermediateTrimForgiveness;
            case DifficultyLevel.Advanced:      return admin.advancedTrimForgiveness;
            default:                            return admin.intermediateTrimForgiveness;
        }
    }
}
