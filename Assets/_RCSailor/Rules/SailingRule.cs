using UnityEngine;

/// <summary>
/// Abstract base for all racing rules.
/// Rules are evaluated in descending priority order by the RuleEngine.
/// When a higher-priority rule triggers, lower-priority rules are skipped for that pair.
/// </summary>
public abstract class SailingRule
{
    public int Priority { get; protected set; }
    public string RuleName { get; protected set; }

    /// <summary>
    /// Does this rule apply to this pair of boats right now?
    /// </summary>
    public abstract bool IsTriggered(BoatState a, BoatState b, float windDirectionDeg);

    /// <summary>
    /// Apply the rule — determine who gives way and penalize.
    /// Returns the violating BoatState if a penalty was applied, null otherwise.
    /// </summary>
    public abstract BoatState Apply(BoatState a, BoatState b, float windDirectionDeg);
}
