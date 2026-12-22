using FlagForge.Domain.Enums;

namespace FlagForge.Domain.Entities;

public sealed class FeatureFlag
{
    public Guid Id { get; set; }

    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public KillSwitch KillSwitch { get; set; } = new();

    public long Version { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public List<FlagEnvironmentConfig> Environments { get; set; } = [];

    public FlagEnvironmentConfig? GetEnvironment(FlagEnvironment environment) =>
        Environments.FirstOrDefault(e => e.Environment == environment);

    public FlagEnvironmentConfig RequireEnvironment(FlagEnvironment environment) =>
        GetEnvironment(environment)
        ?? throw new InvalidOperationException($"Flag '{Key}' is missing environment '{environment.ToApiString()}'.");

    public static FeatureFlag Create(string key, string name, string? description, DateTimeOffset now)
    {
        var flag = new FeatureFlag
        {
            Id = Guid.NewGuid(),
            Key = key,
            Name = name,
            Description = description,
            KillSwitch = new KillSwitch(),
            Version = 1,
            CreatedAt = now,
            UpdatedAt = now
        };

        foreach (var environment in FlagEnvironments.All)
        {
            flag.Environments.Add(FlagEnvironmentConfig.CreateDefault(flag.Id, environment, now));
        }

        return flag;
    }
}
