using FlagForge.Domain.Entities;
using FlagForge.Domain.Enums;
using FlagForge.Domain.Evaluation;

namespace FlagForge.UnitTests;

public sealed class EvaluationTests
{
    [Fact]
    public void MissingFlag_ReturnsNotFound()
    {
        var result = FlagEvaluator.Evaluate(null, FlagEnvironment.Dev, new EvaluationContext { UserId = "u1" });
        Assert.False(result.Enabled);
        Assert.Equal(EvaluationReasons.FlagNotFound, result.Reason);
    }

    [Fact]
    public void KillSwitch_TakesPrecedenceOverEnabledEnvironmentAndTargeting()
    {
        var flag = EnabledFlag(rollout: 100);
        flag.KillSwitch.Enabled = true;
        flag.RequireEnvironment(FlagEnvironment.Prod).TargetingRules.Add(new TargetingRule
        {
            Id = "force-on",
            Serve = true,
            Conditions = [new TargetingCondition { Attribute = "plan", Operator = ConditionOperator.Eq, Value = "pro" }]
        });

        var result = FlagEvaluator.Evaluate(flag, FlagEnvironment.Prod, Context("user-1", ("plan", "pro")));
        Assert.False(result.Enabled);
        Assert.Equal(EvaluationReasons.KillSwitch, result.Reason);
        Assert.Null(result.Variant);
    }

    [Fact]
    public void DisabledEnvironment_ReturnsDisabled()
    {
        var flag = FeatureFlag.Create("checkout", "Checkout", null, DateTimeOffset.UtcNow);
        var result = FlagEvaluator.Evaluate(flag, FlagEnvironment.Dev, new EvaluationContext { UserId = "u1" });
        Assert.False(result.Enabled);
        Assert.Equal(EvaluationReasons.EnvironmentDisabled, result.Reason);
    }

    [Fact]
    public void FullRollout_EnablesFlagAndAssignsVariant()
    {
        var flag = EnabledFlag(rollout: 100);
        var config = flag.RequireEnvironment(FlagEnvironment.Dev);
        config.DefaultVariant = "control";
        config.Variants =
        [
            new ExperimentVariant { Key = "control", Weight = 50 },
            new ExperimentVariant { Key = "treatment", Weight = 50 }
        ];

        var first = FlagEvaluator.Evaluate(flag, FlagEnvironment.Dev, new EvaluationContext { UserId = "sticky-user" });
        var second = FlagEvaluator.Evaluate(flag, FlagEnvironment.Dev, new EvaluationContext { UserId = "sticky-user" });
        Assert.True(first.Enabled);
        Assert.Equal(EvaluationReasons.DefaultEnabled, first.Reason);
        Assert.Equal(first.Variant, second.Variant);
        Assert.Contains(first.Variant, new[] { "control", "treatment" });
    }

    [Fact]
    public void PartialRollout_IsDeterministicPerUser()
    {
        var flag = EnabledFlag(rollout: 30);
        var context = new EvaluationContext { UserId = "user-stable" };
        var first = FlagEvaluator.Evaluate(flag, FlagEnvironment.Dev, context);
        var second = FlagEvaluator.Evaluate(flag, FlagEnvironment.Dev, context);
        Assert.Equal(first.Enabled, second.Enabled);
        Assert.Equal(first.Reason, second.Reason);
    }

    [Fact]
    public void TargetingMatch_ServesConfiguredVariant()
    {
        var flag = EnabledFlag(rollout: 0);
        flag.RequireEnvironment(FlagEnvironment.Dev).TargetingRules.Add(new TargetingRule
        {
            Id = "beta-users",
            Priority = 1,
            Serve = true,
            Variant = "treatment",
            Conditions = [new TargetingCondition { Attribute = "beta", Operator = ConditionOperator.Eq, Value = "true" }]
        });
        flag.RequireEnvironment(FlagEnvironment.Dev).Variants =
        [
            new ExperimentVariant { Key = "control", Weight = 50 },
            new ExperimentVariant { Key = "treatment", Weight = 50 }
        ];

        var result = FlagEvaluator.Evaluate(flag, FlagEnvironment.Dev, Context("user-2", ("beta", "true")));
        Assert.True(result.Enabled);
        Assert.Equal("treatment", result.Variant);
        Assert.Equal("beta-users", result.RuleId);
        Assert.Equal(EvaluationReasons.TargetingMatch, result.Reason);
    }

    [Fact]
    public void TargetingExclude_ForcesFlagOff()
    {
        var flag = EnabledFlag(rollout: 100);
        flag.RequireEnvironment(FlagEnvironment.Dev).TargetingRules.Add(new TargetingRule
        {
            Id = "block-free",
            Serve = false,
            Conditions = [new TargetingCondition { Attribute = "plan", Operator = ConditionOperator.Eq, Value = "free" }]
        });

        var result = FlagEvaluator.Evaluate(flag, FlagEnvironment.Dev, Context("user-3", ("plan", "free")));
        Assert.False(result.Enabled);
        Assert.Equal(EvaluationReasons.TargetingExclude, result.Reason);
        Assert.Equal("block-free", result.RuleId);
    }

    [Fact]
    public void Evaluation_ReturnsFlagVersion()
    {
        var flag = EnabledFlag(rollout: 100);
        flag.Version = 9;
        var result = FlagEvaluator.Evaluate(flag, FlagEnvironment.Dev, new EvaluationContext { UserId = "u" });
        Assert.Equal(9, result.Version);
    }

    private static FeatureFlag EnabledFlag(double rollout)
    {
        var flag = FeatureFlag.Create("new-checkout", "Checkout", null, DateTimeOffset.UtcNow);
        var config = flag.RequireEnvironment(FlagEnvironment.Dev);
        config.Enabled = true;
        config.RolloutPercentage = rollout;
        return flag;
    }

    private static EvaluationContext Context(string userId, params (string Key, string Value)[] attributes)
    {
        var context = new EvaluationContext { UserId = userId };
        foreach (var (key, value) in attributes)
        {
            context.Attributes[key] = value;
        }

        return context;
    }
}
