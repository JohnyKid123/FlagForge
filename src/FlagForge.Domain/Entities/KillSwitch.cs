namespace FlagForge.Domain.Entities;

public sealed class KillSwitch
{
    public bool Enabled { get; set; }

    public string? Reason { get; set; }

    public DateTimeOffset? ActivatedAt { get; set; }

    public string? ActivatedBy { get; set; }

    public KillSwitch Clone() => new()
    {
        Enabled = Enabled,
        Reason = Reason,
        ActivatedAt = ActivatedAt,
        ActivatedBy = ActivatedBy
    };
}
