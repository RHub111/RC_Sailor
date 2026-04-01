using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Fusion;

/// <summary>
/// Evaluates sailing rules between all boat pairs each tick.
/// Runs on the host only. Replaces the old monolithic RuleEnforcer.
///
/// Rules are checked in descending priority order per pair.
/// When a higher-priority rule triggers, lower-priority rules are skipped
/// for that pair (e.g., port/starboard trumps windward/leeward on opposite tacks).
///
/// Penalties are applied on the host (BoatController) and broadcast to all
/// clients via RPC_Penalize so each player sees the right UI.
/// </summary>
public class RuleEngine : NetworkBehaviour
{
    private List<SailingRule> _rules = new List<SailingRule>();
    private List<BoatState> _boats = new List<BoatState>();
    private WindSystem _windSystem;
    private AdminSettings _adminSettings;

    // Cooldown per pair to prevent spam penalties
    private Dictionary<long, float> _pairCooldowns = new Dictionary<long, float>();
    private const float PairCooldownSeconds = 3f;

    private float _checkInterval = 0.5f;
    private float _checkTimer;

    public override void Spawned()
    {
        _windSystem = FindFirstObjectByType<WindSystem>();
        _adminSettings = Resources.Load<AdminSettings>("AdminSettings");

        // Register rules in priority order (evaluated highest first)
        _rules.Add(new CollisionRule());
        _rules.Add(new PortStarboardRule());
        _rules.Add(new WindwardLeewardRule());

        // Sort descending by priority
        _rules = _rules.OrderByDescending(r => r.Priority).ToList();
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority) return; // host only

        _checkTimer -= Runner.DeltaTime;
        if (_checkTimer > 0f) return;
        _checkTimer = _checkInterval;

        RefreshBoatList();
        UpdateAllBoatStates();
        EvaluateRules();
        DecayCooldowns();
    }

    void RefreshBoatList()
    {
        _boats.Clear();
        foreach (var obj in Runner.GetAllNetworkObjects())
        {
            var bs = obj.GetComponent<BoatState>();
            if (bs != null)
            {
                var nb = bs.GetNetworkedBoat();
                if (nb != null && !nb.NetDNF)
                    _boats.Add(bs);
            }
        }
    }

    void UpdateAllBoatStates()
    {
        foreach (var boat in _boats)
        {
            boat.UpdateState(_windSystem);
        }
    }

    void EvaluateRules()
    {
        float windDir = _windSystem != null ? _windSystem.BaseDirection : 0f;

        // j = i+1 so each pair is only evaluated once
        for (int i = 0; i < _boats.Count; i++)
        {
            for (int j = i + 1; j < _boats.Count; j++)
            {
                BoatState a = _boats[i];
                BoatState b = _boats[j];

                // Skip if this pair is on cooldown
                long pairKey = GetPairKey(a, b);
                if (_pairCooldowns.ContainsKey(pairKey) && _pairCooldowns[pairKey] > 0f)
                    continue;

                // Evaluate rules in priority order — stop at first trigger
                foreach (var rule in _rules)
                {
                    if (rule.IsTriggered(a, b, windDir))
                    {
                        BoatState violator = rule.Apply(a, b, windDir);
                        if (violator != null)
                        {
                            ApplyPenalty(violator, rule.RuleName);
                            _pairCooldowns[pairKey] = PairCooldownSeconds;
                        }
                        break; // highest priority rule wins
                    }
                }
            }
        }
    }

    void ApplyPenalty(BoatState violator, string ruleName)
    {
        // Get enforcement mode
        var ps = PlayerSettings.Instance;
        DifficultyLevel diff = ps != null ? ps.difficulty : DifficultyLevel.Beginner;
        RuleEnforcementMode mode = GetEnforcementMode(diff);

        if (mode == RuleEnforcementMode.Protest)
        {
            Debug.Log($"[RuleEngine] {ruleName} violation (protest mode). Player {violator.Player.PlayerId}");
            return;
        }

        // Determine penalty duration
        bool autoPenaltyTurn = GetAutoPenaltyTurn(diff);
        float penaltyDuration = autoPenaltyTurn ? 3f : 5f;

        // Apply on host (BoatController)
        var boat = violator.GetBoatController();
        if (boat != null)
        {
            boat.ApplyPenalty(penaltyDuration);
        }

        // Broadcast to all clients via RPC
        var nb = violator.GetNetworkedBoat();
        if (nb != null)
        {
            nb.RPC_Penalize(violator.Player, ruleName, penaltyDuration);
        }
    }

    void DecayCooldowns()
    {
        var keys = new List<long>(_pairCooldowns.Keys);
        foreach (var key in keys)
        {
            _pairCooldowns[key] -= _checkInterval;
            if (_pairCooldowns[key] <= 0f)
                _pairCooldowns.Remove(key);
        }
    }

    long GetPairKey(BoatState a, BoatState b)
    {
        int idA = a.Player.PlayerId;
        int idB = b.Player.PlayerId;
        int lo = Mathf.Min(idA, idB);
        int hi = Mathf.Max(idA, idB);
        return ((long)lo << 32) | (long)(uint)hi;
    }

    // ── Admin Settings Helpers ────────────────────────────────────────────

    RuleEnforcementMode GetEnforcementMode(DifficultyLevel diff)
    {
        if (_adminSettings == null) return RuleEnforcementMode.Auto;
        switch (diff)
        {
            case DifficultyLevel.Beginner: return _adminSettings.beginnerRuleMode;
            case DifficultyLevel.Intermediate: return _adminSettings.intermediateRuleMode;
            case DifficultyLevel.Advanced: return _adminSettings.advancedRuleMode;
            default: return RuleEnforcementMode.Auto;
        }
    }

    bool GetAutoPenaltyTurn(DifficultyLevel diff)
    {
        if (_adminSettings == null) return true;
        switch (diff)
        {
            case DifficultyLevel.Beginner: return _adminSettings.beginnerAutoPenaltyTurn;
            case DifficultyLevel.Intermediate: return _adminSettings.intermediateAutoPenaltyTurn;
            case DifficultyLevel.Advanced: return _adminSettings.advancedAutoPenaltyTurn;
            default: return true;
        }
    }
}
