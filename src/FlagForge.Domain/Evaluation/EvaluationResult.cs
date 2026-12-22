namespace FlagForge.Domain.Evaluation;

public sealed record EvaluationResult(
    bool Enabled,
    string? Variant,
    string Reason,
    string? RuleId,
    long Version)
{
    public static EvaluationResult NotFound() =>
        new(false, null, EvaluationReasons.FlagNotFound, null, 0);
}
