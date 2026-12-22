namespace FlagForge.Domain.Enums;

public enum ConditionOperator
{
    Eq = 0,
    Neq = 1,
    In = 2,
    Contains = 3,
    Gt = 4,
    Lt = 5,
    SemverGte = 6,
    SemverLt = 7
}

public static class ConditionOperators
{
    public static bool TryParse(string? value, out ConditionOperator op)
    {
        op = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case "eq":
                op = ConditionOperator.Eq;
                return true;
            case "neq":
                op = ConditionOperator.Neq;
                return true;
            case "in":
                op = ConditionOperator.In;
                return true;
            case "contains":
                op = ConditionOperator.Contains;
                return true;
            case "gt":
                op = ConditionOperator.Gt;
                return true;
            case "lt":
                op = ConditionOperator.Lt;
                return true;
            case "semver_gte":
                op = ConditionOperator.SemverGte;
                return true;
            case "semver_lt":
                op = ConditionOperator.SemverLt;
                return true;
            default:
                return false;
        }
    }

    public static string ToApiString(this ConditionOperator op) => op switch
    {
        ConditionOperator.Eq => "eq",
        ConditionOperator.Neq => "neq",
        ConditionOperator.In => "in",
        ConditionOperator.Contains => "contains",
        ConditionOperator.Gt => "gt",
        ConditionOperator.Lt => "lt",
        ConditionOperator.SemverGte => "semver_gte",
        ConditionOperator.SemverLt => "semver_lt",
        _ => throw new ArgumentOutOfRangeException(nameof(op), op, "Unknown operator.")
    };
}
