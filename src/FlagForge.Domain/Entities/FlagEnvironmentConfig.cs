using FlagForge.Domain.Enums;

namespace FlagForge.Domain.Entities;

public sealed class FlagEnvironmentConfig
{
    public Guid Id { get; set; }

    public Guid FeatureFlagId { get; set; }

    public FlagEnvironment Environment { get; set; }

    public bool Enabled { get; set; }

    public double RolloutPercentage { get; set; }

    public string? DefaultVariant { get; set; }

    public List<TargetingRule> TargetingRules { get; set; } = [];

    public List<ExperimentVariant> Variants { get; set; } = [];

    public long Version { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public FlagEnvironmentConfig Clone() => new()
    {
        Id = Id,
        FeatureFlagId = FeatureFlagId,
        Environment = Environment,
        Enabled = Enabled,
        RolloutPercentage = RolloutPercentage,
        DefaultVariant = DefaultVariant,
        TargetingRules = TargetingRules.Select(r => r.Clone()).ToList(),
        Variants = Variants.Select(v => v.Clone()).ToList(),
        Version = Version,
        UpdatedAt = UpdatedAt
    };

    public static FlagEnvironmentConfig CreateDefault(Guid flagId, FlagEnvironment environment, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        FeatureFlagId = flagId,
        Environment = environment,
        Enabled = false,
        RolloutPercentage = 0,
        DefaultVariant = null,
        TargetingRules = [],
        Variants = [],
        Version = 1,
        UpdatedAt = now
    };
}
