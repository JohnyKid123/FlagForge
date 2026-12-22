namespace FlagForge.Application.Abstractions;

public sealed record FlagChangeEvent(
    string FlagKey,
    string Environment,
    string Action,
    long Version,
    DateTimeOffset OccurredAt);
