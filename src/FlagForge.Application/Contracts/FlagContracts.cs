using FlagForge.Domain.Enums;

namespace FlagForge.Application.Contracts;

public sealed class CreateFlagRequest
{
    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}

public sealed class TargetingConditionDto
{
    public string Attribute { get; set; } = string.Empty;

    public string Operator { get; set; } = "eq";

    public string Value { get; set; } = string.Empty;
}

public sealed class TargetingRuleDto
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int Priority { get; set; }

    public bool Enabled { get; set; } = true;

    public string Combinator { get; set; } = "and";

    public List<TargetingConditionDto> Conditions { get; set; } = [];

    public bool Serve { get; set; } = true;

    public string? Variant { get; set; }

    public double? RolloutPercentage { get; set; }
}

public sealed class ExperimentVariantDto
{
    public string Key { get; set; } = string.Empty;

    public double Weight { get; set; }

    public string? PayloadJson { get; set; }
}

public sealed class UpdateEnvironmentRequest
{
    public bool Enabled { get; set; }

    public double RolloutPercentage { get; set; }

    public string? DefaultVariant { get; set; }

    public List<TargetingRuleDto> TargetingRules { get; set; } = [];

    public List<ExperimentVariantDto> Variants { get; set; } = [];
}

public sealed class KillSwitchRequest
{
    public bool Enabled { get; set; }

    public string? Reason { get; set; }
}

public sealed class PromoteRequest
{
    public string From { get; set; } = string.Empty;

    public string To { get; set; } = string.Empty;
}

public sealed class FlagEnvironmentDto
{
    public string Environment { get; set; } = string.Empty;

    public bool Enabled { get; set; }

    public double RolloutPercentage { get; set; }

    public string? DefaultVariant { get; set; }

    public List<TargetingRuleDto> TargetingRules { get; set; } = [];

    public List<ExperimentVariantDto> Variants { get; set; } = [];

    public long Version { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class FlagDto
{
    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool KillSwitchEnabled { get; set; }

    public string? KillSwitchReason { get; set; }

    public DateTimeOffset? KillSwitchActivatedAt { get; set; }

    public string? KillSwitchActivatedBy { get; set; }

    public long Version { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public List<FlagEnvironmentDto> Environments { get; set; } = [];
}

public sealed class EvaluateRequest
{
    public string FlagKey { get; set; } = string.Empty;

    public string Environment { get; set; } = string.Empty;

    public EvaluationContextDto Context { get; set; } = new();
}

public sealed class EvaluateBatchRequest
{
    public string Environment { get; set; } = string.Empty;

    public List<string>? FlagKeys { get; set; }

    public EvaluationContextDto Context { get; set; } = new();
}

public sealed class EvaluationContextDto
{
    public string? UserId { get; set; }

    public Dictionary<string, string> Attributes { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class EvaluationResponse
{
    public string FlagKey { get; set; } = string.Empty;

    public bool Enabled { get; set; }

    public string? Variant { get; set; }

    public string Reason { get; set; } = string.Empty;

    public string? RuleId { get; set; }

    public long Version { get; set; }
}

public sealed class BatchEvaluationResponse
{
    public string Environment { get; set; } = string.Empty;

    public string ETag { get; set; } = string.Empty;

    public long Version { get; set; }

    public List<EvaluationResponse> Results { get; set; } = [];
}

public sealed class PromotionResponse
{
    public string FlagKey { get; set; } = string.Empty;

    public string From { get; set; } = string.Empty;

    public string To { get; set; } = string.Empty;

    public long Version { get; set; }

    public object? Before { get; set; }

    public object? After { get; set; }

    public IReadOnlyList<string> Diff { get; set; } = [];
}

public sealed class AuditQuery
{
    public string? FlagKey { get; set; }

    public string? Environment { get; set; }

    public string? Action { get; set; }

    public DateTimeOffset? From { get; set; }

    public DateTimeOffset? To { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 50;
}

public sealed class AuditEntryDto
{
    public Guid Id { get; set; }

    public DateTimeOffset OccurredAt { get; set; }

    public string Actor { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public string? FlagKey { get; set; }

    public string? Environment { get; set; }

    public string? BeforeJson { get; set; }

    public string? AfterJson { get; set; }

    public string? DiffJson { get; set; }

    public string Summary { get; set; } = string.Empty;
}

public sealed class AuditPage
{
    public int Page { get; set; }

    public int PageSize { get; set; }

    public int Total { get; set; }

    public List<AuditEntryDto> Items { get; set; } = [];
}

public static class CombinatorParser
{
    public static RuleCombinator Parse(string? value) =>
        string.Equals(value, "or", StringComparison.OrdinalIgnoreCase)
            ? RuleCombinator.Or
            : RuleCombinator.And;
}
