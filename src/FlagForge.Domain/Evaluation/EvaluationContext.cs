namespace FlagForge.Domain.Evaluation;

public sealed class EvaluationContext
{
    public string? UserId { get; set; }

    public Dictionary<string, string> Attributes { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public string? GetAttribute(string name)
    {
        if (string.Equals(name, "userId", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(name, "user_id", StringComparison.OrdinalIgnoreCase))
        {
            return UserId;
        }

        return Attributes.TryGetValue(name, out var value) ? value : null;
    }
}
