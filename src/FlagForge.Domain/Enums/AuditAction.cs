namespace FlagForge.Domain.Enums;

public enum AuditAction
{
    FlagCreated = 0,
    FlagUpdated = 1,
    EnvironmentUpdated = 2,
    KillSwitchActivated = 3,
    KillSwitchCleared = 4,
    EnvironmentPromoted = 5,
    ApiKeyCreated = 6
}
