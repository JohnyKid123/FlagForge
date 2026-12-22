using FlagForge.Domain.Entities;
using FlagForge.Domain.Enums;

namespace FlagForge.Domain.Evaluation;

public sealed class EnvironmentSnapshot
{
    public string FlagKey { get; set; } = string.Empty;

    public string Environment { get; set; } = string.Empty;

    public bool Enabled { get; set; }

    public double RolloutPercentage { get; set; }

    public string? DefaultVariant { get; set; }

    public List<TargetingRule> TargetingRules { get; set; } = [];

    public List<ExperimentVariant> Variants { get; set; } = [];

    public bool KillSwitchEnabled { get; set; }

    public string? KillSwitchReason { get; set; }

    public long FlagVersion { get; set; }

    public long EnvironmentVersion { get; set; }

    public static EnvironmentSnapshot From(FeatureFlag flag, FlagEnvironment environment)
    {
        var config = flag.RequireEnvironment(environment);
        return new EnvironmentSnapshot
        {
            FlagKey = flag.Key,
            Environment = environment.ToApiString(),
            Enabled = config.Enabled,
            RolloutPercentage = config.RolloutPercentage,
            DefaultVariant = config.DefaultVariant,
            TargetingRules = config.TargetingRules.Select(r => r.Clone()).ToList(),
            Variants = config.Variants.Select(v => v.Clone()).ToList(),
            KillSwitchEnabled = flag.KillSwitch.Enabled,
            KillSwitchReason = flag.KillSwitch.Reason,
            FlagVersion = flag.Version,
            EnvironmentVersion = config.Version
        };
    }
}

public sealed class SnapshotDiff
{
    public List<string> Changes { get; set; } = [];

    public static SnapshotDiff Compare(EnvironmentSnapshot before, EnvironmentSnapshot after)
    {
        var diff = new SnapshotDiff();
        AddIfChanged(diff, "enabled", before.Enabled, after.Enabled);
        AddIfChanged(diff, "rolloutPercentage", before.RolloutPercentage, after.RolloutPercentage);
        AddIfChanged(diff, "defaultVariant", before.DefaultVariant, after.DefaultVariant);
        AddIfChanged(diff, "killSwitchEnabled", before.KillSwitchEnabled, after.KillSwitchEnabled);
        AddIfChanged(diff, "killSwitchReason", before.KillSwitchReason, after.KillSwitchReason);

        if (!RulesEqual(before.TargetingRules, after.TargetingRules))
        {
            diff.Changes.Add("targetingRules changed");
        }

        if (!VariantsEqual(before.Variants, after.Variants))
        {
            diff.Changes.Add("variants changed");
        }

        if (diff.Changes.Count == 0)
        {
            diff.Changes.Add("no material changes");
        }

        return diff;
    }

    private static void AddIfChanged<T>(SnapshotDiff diff, string field, T before, T after)
    {
        if (!EqualityComparer<T>.Default.Equals(before, after))
        {
            diff.Changes.Add($"{field}: '{before}' -> '{after}'");
        }
    }

    private static bool RulesEqual(IReadOnlyList<TargetingRule> left, IReadOnlyList<TargetingRule> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (var i = 0; i < left.Count; i++)
        {
            var a = left[i];
            var b = right[i];
            if (a.Id != b.Id || a.Priority != b.Priority || a.Enabled != b.Enabled ||
                a.Combinator != b.Combinator || a.Serve != b.Serve || a.Variant != b.Variant ||
                a.RolloutPercentage != b.RolloutPercentage || a.Conditions.Count != b.Conditions.Count)
            {
                return false;
            }
        }

        return true;
    }

    private static bool VariantsEqual(IReadOnlyList<ExperimentVariant> left, IReadOnlyList<ExperimentVariant> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (var i = 0; i < left.Count; i++)
        {
            if (left[i].Key != right[i].Key || Math.Abs(left[i].Weight - right[i].Weight) > 0.0001)
            {
                return false;
            }
        }

        return true;
    }
}
