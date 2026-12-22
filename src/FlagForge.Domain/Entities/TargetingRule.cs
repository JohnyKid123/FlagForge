using FlagForge.Domain.Enums;

namespace FlagForge.Domain.Entities;

public sealed class TargetingRule
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int Priority { get; set; }

    public bool Enabled { get; set; } = true;

    public RuleCombinator Combinator { get; set; } = RuleCombinator.And;

    public List<TargetingCondition> Conditions { get; set; } = [];

    /// <summary>
    /// When the rule matches, serve the flag as enabled (<c>true</c>) or force it off (<c>false</c>).
    /// </summary>
    public bool Serve { get; set; } = true;

    public string? Variant { get; set; }

    public double? RolloutPercentage { get; set; }

    public TargetingRule Clone() => new()
    {
        Id = Id,
        Name = Name,
        Priority = Priority,
        Enabled = Enabled,
        Combinator = Combinator,
        Conditions = Conditions.Select(c => c.Clone()).ToList(),
        Serve = Serve,
        Variant = Variant,
        RolloutPercentage = RolloutPercentage
    };
}
