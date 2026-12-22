namespace FlagForge.Domain.Entities;

public sealed class ExperimentVariant
{
    public string Key { get; set; } = string.Empty;

    public double Weight { get; set; }

    public string? PayloadJson { get; set; }

    public ExperimentVariant Clone() => new()
    {
        Key = Key,
        Weight = Weight,
        PayloadJson = PayloadJson
    };
}
