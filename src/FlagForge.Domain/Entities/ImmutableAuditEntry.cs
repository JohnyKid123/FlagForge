using FlagForge.Domain.Enums;

namespace FlagForge.Domain.Entities;

/// <summary>
/// Append-only audit record. Persistence rejects updates and deletes.
/// </summary>
public sealed class ImmutableAuditEntry
{
    public Guid Id { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public string Actor { get; private set; } = string.Empty;

    public AuditAction Action { get; private set; }

    public string? FlagKey { get; private set; }

    public string? Environment { get; private set; }

    public string? BeforeJson { get; private set; }

    public string? AfterJson { get; private set; }

    public string? DiffJson { get; private set; }

    public string Summary { get; private set; } = string.Empty;

    private ImmutableAuditEntry()
    {
    }

    public static ImmutableAuditEntry Create(
        DateTimeOffset occurredAt,
        string actor,
        AuditAction action,
        string summary,
        string? flagKey = null,
        string? environment = null,
        string? beforeJson = null,
        string? afterJson = null,
        string? diffJson = null)
    {
        return new ImmutableAuditEntry
        {
            Id = Guid.NewGuid(),
            OccurredAt = occurredAt,
            Actor = string.IsNullOrWhiteSpace(actor) ? "system" : actor.Trim(),
            Action = action,
            FlagKey = flagKey,
            Environment = environment,
            BeforeJson = beforeJson,
            AfterJson = afterJson,
            DiffJson = diffJson,
            Summary = summary
        };
    }
}
