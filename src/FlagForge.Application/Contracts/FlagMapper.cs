using FlagForge.Application.Contracts;
using FlagForge.Domain.Entities;
using FlagForge.Domain.Enums;
using FlagForge.Domain.Evaluation;
using FlagForge.Domain.Exceptions;

namespace FlagForge.Application.Contracts;

public static class FlagMapper
{
    public static FlagDto ToDto(FeatureFlag flag) => new()
    {
        Key = flag.Key,
        Name = flag.Name,
        Description = flag.Description,
        KillSwitchEnabled = flag.KillSwitch.Enabled,
        KillSwitchReason = flag.KillSwitch.Reason,
        KillSwitchActivatedAt = flag.KillSwitch.ActivatedAt,
        KillSwitchActivatedBy = flag.KillSwitch.ActivatedBy,
        Version = flag.Version,
        CreatedAt = flag.CreatedAt,
        UpdatedAt = flag.UpdatedAt,
        Environments = flag.Environments
            .OrderBy(e => e.Environment)
            .Select(ToDto)
            .ToList()
    };

    public static FlagEnvironmentDto ToDto(FlagEnvironmentConfig config) => new()
    {
        Environment = config.Environment.ToApiString(),
        Enabled = config.Enabled,
        RolloutPercentage = config.RolloutPercentage,
        DefaultVariant = config.DefaultVariant,
        TargetingRules = config.TargetingRules.Select(ToDto).ToList(),
        Variants = config.Variants.Select(ToDto).ToList(),
        Version = config.Version,
        UpdatedAt = config.UpdatedAt
    };

    public static TargetingRuleDto ToDto(TargetingRule rule) => new()
    {
        Id = rule.Id,
        Name = rule.Name,
        Priority = rule.Priority,
        Enabled = rule.Enabled,
        Combinator = rule.Combinator == RuleCombinator.Or ? "or" : "and",
        Conditions = rule.Conditions.Select(c => new TargetingConditionDto
        {
            Attribute = c.Attribute,
            Operator = c.Operator.ToApiString(),
            Value = c.Value
        }).ToList(),
        Serve = rule.Serve,
        Variant = rule.Variant,
        RolloutPercentage = rule.RolloutPercentage
    };

    public static ExperimentVariantDto ToDto(ExperimentVariant variant) => new()
    {
        Key = variant.Key,
        Weight = variant.Weight,
        PayloadJson = variant.PayloadJson
    };

    public static void Apply(FlagEnvironmentConfig config, UpdateEnvironmentRequest request)
    {
        config.Enabled = request.Enabled;
        config.RolloutPercentage = request.RolloutPercentage;
        config.DefaultVariant = string.IsNullOrWhiteSpace(request.DefaultVariant) ? null : request.DefaultVariant.Trim();
        config.TargetingRules = request.TargetingRules.Select(ToDomain).ToList();
        config.Variants = request.Variants.Select(v => new ExperimentVariant
        {
            Key = v.Key.Trim(),
            Weight = v.Weight,
            PayloadJson = v.PayloadJson
        }).ToList();
    }

    public static TargetingRule ToDomain(TargetingRuleDto dto)
    {
        var conditions = new List<TargetingCondition>();
        foreach (var condition in dto.Conditions)
        {
            if (!ConditionOperators.TryParse(condition.Operator, out var op))
            {
                throw new ValidationException($"Unknown operator '{condition.Operator}'.");
            }

            conditions.Add(new TargetingCondition
            {
                Attribute = condition.Attribute.Trim(),
                Operator = op,
                Value = condition.Value
            });
        }

        return new TargetingRule
        {
            Id = dto.Id.Trim(),
            Name = string.IsNullOrWhiteSpace(dto.Name) ? dto.Id.Trim() : dto.Name.Trim(),
            Priority = dto.Priority,
            Enabled = dto.Enabled,
            Combinator = CombinatorParser.Parse(dto.Combinator),
            Conditions = conditions,
            Serve = dto.Serve,
            Variant = string.IsNullOrWhiteSpace(dto.Variant) ? null : dto.Variant.Trim(),
            RolloutPercentage = dto.RolloutPercentage
        };
    }

    public static EvaluationContext ToDomain(EvaluationContextDto dto) => new()
    {
        UserId = dto.UserId,
        Attributes = new Dictionary<string, string>(dto.Attributes, StringComparer.OrdinalIgnoreCase)
    };

    public static EvaluationResponse ToResponse(string flagKey, EvaluationResult result) => new()
    {
        FlagKey = flagKey,
        Enabled = result.Enabled,
        Variant = result.Variant,
        Reason = result.Reason,
        RuleId = result.RuleId,
        Version = result.Version
    };

    public static AuditEntryDto ToDto(ImmutableAuditEntry entry) => new()
    {
        Id = entry.Id,
        OccurredAt = entry.OccurredAt,
        Actor = entry.Actor,
        Action = entry.Action.ToString(),
        FlagKey = entry.FlagKey,
        Environment = entry.Environment,
        BeforeJson = entry.BeforeJson,
        AfterJson = entry.AfterJson,
        DiffJson = entry.DiffJson,
        Summary = entry.Summary
    };
}
