using FlagForge.Domain.Enums;

namespace FlagForge.Domain.Entities;

public sealed class TargetingCondition
{
    public string Attribute { get; set; } = string.Empty;

    public ConditionOperator Operator { get; set; }

    public string Value { get; set; } = string.Empty;

    public TargetingCondition Clone() => new()
    {
        Attribute = Attribute,
        Operator = Operator,
        Value = Value
    };
}
