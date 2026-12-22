using System.Text.RegularExpressions;
using FlagForge.Domain.Entities;
using FlagForge.Domain.Enums;
using FlagForge.Domain.Exceptions;

namespace FlagForge.Domain.Validation;

public static partial class FlagValidator
{
    public static void ValidateKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key) || !KeyRegex().IsMatch(key))
        {
            throw new ValidationException(
                "Flag key must be 2-64 characters, start with a lowercase letter, and contain only lowercase letters, digits, '.', '_' or '-'.");
        }
    }

    public static void ValidateName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 128)
        {
            throw new ValidationException("Flag name is required and must be at most 128 characters.");
        }
    }

    public static void ValidateEnvironmentConfig(FlagEnvironmentConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var errors = new List<string>();

        if (config.RolloutPercentage is < 0 or > 100)
        {
            errors.Add("Rollout percentage must be between 0 and 100.");
        }

        ValidateVariants(config.Variants, errors);
        ValidateRules(config.TargetingRules, config.Variants, errors);

        if (!string.IsNullOrWhiteSpace(config.DefaultVariant) &&
            config.Variants.Count > 0 &&
            config.Variants.All(v => !string.Equals(v.Key, config.DefaultVariant, StringComparison.Ordinal)))
        {
            errors.Add($"Default variant '{config.DefaultVariant}' is not defined in the variant list.");
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }
    }

    public static void ValidatePromotion(FlagEnvironment from, FlagEnvironment to)
    {
        var expected = from.Next();
        if (expected is null || expected.Value != to)
        {
            throw new ValidationException(
                $"Promotion must follow dev -> staging -> prod. Cannot promote from '{from.ToApiString()}' to '{to.ToApiString()}'.");
        }
    }

    private static void ValidateVariants(IReadOnlyList<ExperimentVariant> variants, List<string> errors)
    {
        if (variants.Count == 0)
        {
            return;
        }

        var keys = new HashSet<string>(StringComparer.Ordinal);
        double sum = 0;
        foreach (var variant in variants)
        {
            if (string.IsNullOrWhiteSpace(variant.Key))
            {
                errors.Add("Each variant must have a non-empty key.");
                continue;
            }

            if (!keys.Add(variant.Key))
            {
                errors.Add($"Duplicate variant key '{variant.Key}'.");
            }

            if (variant.Weight < 0)
            {
                errors.Add($"Variant '{variant.Key}' weight cannot be negative.");
            }

            sum += variant.Weight;
        }

        if (Math.Abs(sum - 100) > 0.0001)
        {
            errors.Add($"Variant weights must sum to 100 (actual {sum.ToString(System.Globalization.CultureInfo.InvariantCulture)}).");
        }
    }

    private static void ValidateRules(
        IReadOnlyList<TargetingRule> rules,
        IReadOnlyList<ExperimentVariant> variants,
        List<string> errors)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var rule in rules)
        {
            if (string.IsNullOrWhiteSpace(rule.Id))
            {
                errors.Add("Each targeting rule must have an id.");
            }
            else if (!ids.Add(rule.Id))
            {
                errors.Add($"Duplicate targeting rule id '{rule.Id}'.");
            }

            if (rule.Conditions.Count == 0)
            {
                errors.Add($"Targeting rule '{rule.Id}' must contain at least one condition.");
            }

            if (rule.RolloutPercentage is < 0 or > 100)
            {
                errors.Add($"Targeting rule '{rule.Id}' rollout percentage must be between 0 and 100.");
            }

            foreach (var condition in rule.Conditions)
            {
                if (string.IsNullOrWhiteSpace(condition.Attribute))
                {
                    errors.Add($"Targeting rule '{rule.Id}' has a condition without an attribute.");
                }
            }

            if (!string.IsNullOrWhiteSpace(rule.Variant) &&
                variants.Count > 0 &&
                variants.All(v => !string.Equals(v.Key, rule.Variant, StringComparison.Ordinal)))
            {
                errors.Add($"Targeting rule '{rule.Id}' references unknown variant '{rule.Variant}'.");
            }
        }
    }

    [GeneratedRegex("^[a-z][a-z0-9._-]{1,63}$", RegexOptions.CultureInvariant)]
    private static partial Regex KeyRegex();
}
