using FlagForge.Domain.Entities;
using FlagForge.Domain.Enums;
using FlagForge.Domain.Evaluation;

namespace FlagForge.Domain.Targeting;

public static class TargetingEngine
{
    public static bool Matches(TargetingRule rule, EvaluationContext context)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(context);

        if (!rule.Enabled || rule.Conditions.Count == 0)
        {
            return false;
        }

        return rule.Combinator == RuleCombinator.Or
            ? rule.Conditions.Any(condition => ConditionEvaluator.Matches(condition, context))
            : rule.Conditions.All(condition => ConditionEvaluator.Matches(condition, context));
    }

    public static TargetingRule? FirstMatch(IEnumerable<TargetingRule> rules, EvaluationContext context) =>
        rules
            .Where(rule => rule.Enabled)
            .OrderBy(rule => rule.Priority)
            .ThenBy(rule => rule.Id, StringComparer.Ordinal)
            .FirstOrDefault(rule => Matches(rule, context));
}
