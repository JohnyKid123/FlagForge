using FlagForge.Domain.Entities;
using FlagForge.Domain.Enums;
using FlagForge.Domain.Hashing;
using FlagForge.Domain.Targeting;

namespace FlagForge.Domain.Evaluation;

public static class FlagEvaluator
{
    public static EvaluationResult Evaluate(FeatureFlag? flag, FlagEnvironment environment, EvaluationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (flag is null)
        {
            return EvaluationResult.NotFound();
        }

        if (flag.KillSwitch.Enabled)
        {
            return new EvaluationResult(false, null, EvaluationReasons.KillSwitch, null, flag.Version);
        }

        var config = flag.GetEnvironment(environment);
        if (config is null || !config.Enabled)
        {
            return new EvaluationResult(false, null, EvaluationReasons.EnvironmentDisabled, null, flag.Version);
        }

        var userId = string.IsNullOrWhiteSpace(context.UserId) ? "anonymous" : context.UserId.Trim();

        var matchedRule = TargetingEngine.FirstMatch(config.TargetingRules, context);
        if (matchedRule is not null)
        {
            if (!matchedRule.Serve)
            {
                return new EvaluationResult(false, null, EvaluationReasons.TargetingExclude, matchedRule.Id, flag.Version);
            }

            if (matchedRule.RolloutPercentage is double rulePercentage &&
                !RolloutBucket.IsIncluded(flag.Key, userId, rulePercentage))
            {
                return new EvaluationResult(false, null, EvaluationReasons.RolloutExcluded, matchedRule.Id, flag.Version);
            }

            var targetedVariant = matchedRule.Variant
                ?? VariantAssigner.Assign(flag.Key, userId, config.Variants, config.DefaultVariant);

            return new EvaluationResult(true, targetedVariant, EvaluationReasons.TargetingMatch, matchedRule.Id, flag.Version);
        }

        if (!RolloutBucket.IsIncluded(flag.Key, userId, config.RolloutPercentage))
        {
            return new EvaluationResult(false, null, EvaluationReasons.RolloutExcluded, null, flag.Version);
        }

        var variant = VariantAssigner.Assign(flag.Key, userId, config.Variants, config.DefaultVariant);
        var reason = config.RolloutPercentage < 100
            ? EvaluationReasons.RolloutIncluded
            : EvaluationReasons.DefaultEnabled;

        return new EvaluationResult(true, variant, reason, null, flag.Version);
    }
}
