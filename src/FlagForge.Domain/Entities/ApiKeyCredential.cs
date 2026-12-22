using FlagForge.Domain.Enums;

namespace FlagForge.Domain.Entities;

public sealed class ApiKeyCredential
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public ApiKeyKind Kind { get; set; }

    public string Prefix { get; set; } = string.Empty;

    public string Hash { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public bool Revoked { get; set; }
}
