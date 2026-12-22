using System.Globalization;
using System.Text.Json;
using FlagForge.Domain.Entities;
using FlagForge.Domain.Enums;
using FlagForge.Domain.Evaluation;

namespace FlagForge.Domain.Targeting;

public static class ConditionEvaluator
{
    public static bool Matches(TargetingCondition condition, EvaluationContext context)
    {
        ArgumentNullException.ThrowIfNull(condition);
        ArgumentNullException.ThrowIfNull(context);

        var actual = context.GetAttribute(condition.Attribute);
        var expected = condition.Value ?? string.Empty;

        return condition.Operator switch
        {
            ConditionOperator.Eq => actual is not null && string.Equals(actual, expected, StringComparison.Ordinal),
            ConditionOperator.Neq => actual is null || !string.Equals(actual, expected, StringComparison.Ordinal),
            ConditionOperator.In => actual is not null && ParseList(expected).Contains(actual, StringComparer.Ordinal),
            ConditionOperator.Contains => actual is not null && actual.Contains(expected, StringComparison.Ordinal),
            ConditionOperator.Gt => TryCompareNumber(actual, expected, out var gt) && gt > 0,
            ConditionOperator.Lt => TryCompareNumber(actual, expected, out var lt) && lt < 0,
            ConditionOperator.SemverGte => TryCompareSemver(actual, expected, out var gte) && gte >= 0,
            ConditionOperator.SemverLt => TryCompareSemver(actual, expected, out var slt) && slt < 0,
            _ => false
        };
    }

    public static IReadOnlyList<string> ParseList(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        var trimmed = value.Trim();
        if (trimmed.StartsWith('[') && trimmed.EndsWith(']'))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<string[]>(trimmed);
                if (parsed is not null)
                {
                    return parsed;
                }
            }
            catch (JsonException)
            {
                // Fall through to comma-separated parsing.
            }
        }

        return trimmed
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }

    private static bool TryCompareNumber(string? actual, string expected, out int comparison)
    {
        comparison = 0;
        if (actual is null)
        {
            return false;
        }

        if (!double.TryParse(actual, NumberStyles.Float, CultureInfo.InvariantCulture, out var left) ||
            !double.TryParse(expected, NumberStyles.Float, CultureInfo.InvariantCulture, out var right))
        {
            return false;
        }

        comparison = left.CompareTo(right);
        return true;
    }

    private static bool TryCompareSemver(string? actual, string expected, out int comparison)
    {
        comparison = 0;
        if (!Semver.TryParse(actual, out var left) || !Semver.TryParse(expected, out var right))
        {
            return false;
        }

        comparison = left.CompareTo(right);
        return true;
    }
}
