using FlagForge.Domain.Entities;
using FlagForge.Domain.Enums;
using FlagForge.Domain.Evaluation;
using FlagForge.Domain.Targeting;

namespace FlagForge.UnitTests;

public sealed class TargetingTests
{
    [Theory]
    [InlineData("eq", "US", "US", true)]
    [InlineData("eq", "US", "CA", false)]
    [InlineData("neq", "US", "CA", true)]
    [InlineData("neq", "US", "US", false)]
    [InlineData("contains", "enterprise-plus", "plus", true)]
    [InlineData("contains", "enterprise", "plus", false)]
    [InlineData("gt", "42", "10", true)]
    [InlineData("gt", "5", "10", false)]
    [InlineData("lt", "5", "10", true)]
    [InlineData("lt", "42", "10", false)]
    public void ConditionOperators_EvaluateExpectedResults(string op, string actual, string expected, bool matches)
    {
        Assert.True(ConditionOperators.TryParse(op, out var parsed));
        var condition = new TargetingCondition { Attribute = "value", Operator = parsed, Value = expected };
        var context = Context(("value", actual));
        Assert.Equal(matches, ConditionEvaluator.Matches(condition, context));
    }

    [Fact]
    public void InOperator_MatchesJsonArrayAndCsv()
    {
        var json = new TargetingCondition { Attribute = "country", Operator = ConditionOperator.In, Value = "[\"US\",\"CA\"]" };
        var csv = new TargetingCondition { Attribute = "country", Operator = ConditionOperator.In, Value = "US, CA, MX" };
        var context = Context(("country", "CA"));
        Assert.True(ConditionEvaluator.Matches(json, context));
        Assert.True(ConditionEvaluator.Matches(csv, context));
        Assert.False(ConditionEvaluator.Matches(csv, Context(("country", "FR"))));
    }

    [Theory]
    [InlineData("1.4.0", "1.2.9", true)]
    [InlineData("1.2.0", "1.2.0", true)]
    [InlineData("1.1.9", "1.2.0", false)]
    [InlineData("2.0.0-beta", "2.0.0", true)]
    public void SemverGte_ComparesCoreVersions(string actual, string expected, bool matches)
    {
        var condition = new TargetingCondition
        {
            Attribute = "appVersion",
            Operator = ConditionOperator.SemverGte,
            Value = expected
        };
        Assert.Equal(matches, ConditionEvaluator.Matches(condition, Context(("appVersion", actual))));
    }

    [Theory]
    [InlineData("1.1.9", "1.2.0", true)]
    [InlineData("1.2.0", "1.2.0", false)]
    [InlineData("1.3.0", "1.2.0", false)]
    public void SemverLt_ComparesCoreVersions(string actual, string expected, bool matches)
    {
        var condition = new TargetingCondition
        {
            Attribute = "appVersion",
            Operator = ConditionOperator.SemverLt,
            Value = expected
        };
        Assert.Equal(matches, ConditionEvaluator.Matches(condition, Context(("appVersion", actual))));
    }

    [Fact]
    public void Semver_RejectsInvalidValues()
    {
        Assert.False(Semver.TryParse("not-a-version", out _));
        Assert.False(Semver.TryParse("01.2.3", out _));
        Assert.True(Semver.TryParse("1.2", out var version));
        Assert.Equal("1.2.0", version.ToString());
    }

    [Fact]
    public void AndCombinator_RequiresEveryCondition()
    {
        var rule = Rule(RuleCombinator.And,
            Cond("country", ConditionOperator.Eq, "US"),
            Cond("plan", ConditionOperator.Eq, "pro"));

        Assert.True(TargetingEngine.Matches(rule, Context(("country", "US"), ("plan", "pro"))));
        Assert.False(TargetingEngine.Matches(rule, Context(("country", "US"), ("plan", "free"))));
    }

    [Fact]
    public void OrCombinator_MatchesAnyCondition()
    {
        var rule = Rule(RuleCombinator.Or,
            Cond("country", ConditionOperator.Eq, "US"),
            Cond("country", ConditionOperator.Eq, "CA"));

        Assert.True(TargetingEngine.Matches(rule, Context(("country", "CA"))));
        Assert.False(TargetingEngine.Matches(rule, Context(("country", "FR"))));
    }

    [Fact]
    public void MissingAttribute_FailsEqAndPassesNeq()
    {
        var eq = Cond("plan", ConditionOperator.Eq, "pro");
        var neq = Cond("plan", ConditionOperator.Neq, "pro");
        var context = new EvaluationContext { UserId = "u1" };
        Assert.False(ConditionEvaluator.Matches(eq, context));
        Assert.True(ConditionEvaluator.Matches(neq, context));
    }

    [Fact]
    public void FirstMatch_HonorsPriorityOrder()
    {
        var low = Rule(RuleCombinator.And, Cond("plan", ConditionOperator.Eq, "pro"));
        low.Id = "low";
        low.Priority = 20;
        var high = Rule(RuleCombinator.And, Cond("plan", ConditionOperator.Eq, "pro"));
        high.Id = "high";
        high.Priority = 1;

        var match = TargetingEngine.FirstMatch([low, high], Context(("plan", "pro")));
        Assert.Equal("high", match?.Id);
    }

    private static EvaluationContext Context(params (string Key, string Value)[] attributes)
    {
        var context = new EvaluationContext { UserId = "user-1" };
        foreach (var (key, value) in attributes)
        {
            context.Attributes[key] = value;
        }

        return context;
    }

    private static TargetingCondition Cond(string attribute, ConditionOperator op, string value) => new()
    {
        Attribute = attribute,
        Operator = op,
        Value = value
    };

    private static TargetingRule Rule(RuleCombinator combinator, params TargetingCondition[] conditions) => new()
    {
        Id = "rule-1",
        Name = "rule",
        Combinator = combinator,
        Conditions = [.. conditions]
    };
}
