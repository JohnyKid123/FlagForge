namespace FlagForge.Domain.Enums;

public enum FlagEnvironment
{
    Dev = 0,
    Staging = 1,
    Prod = 2
}

public static class FlagEnvironments
{
    public static readonly FlagEnvironment[] All =
    [
        FlagEnvironment.Dev,
        FlagEnvironment.Staging,
        FlagEnvironment.Prod
    ];

    public static bool TryParse(string? value, out FlagEnvironment environment)
    {
        environment = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case "dev":
            case "development":
                environment = FlagEnvironment.Dev;
                return true;
            case "staging":
            case "stage":
                environment = FlagEnvironment.Staging;
                return true;
            case "prod":
            case "production":
                environment = FlagEnvironment.Prod;
                return true;
            default:
                return false;
        }
    }

    public static FlagEnvironment Parse(string value)
    {
        if (!TryParse(value, out var environment))
        {
            throw new ArgumentException($"Unknown environment '{value}'. Expected dev, staging, or prod.", nameof(value));
        }

        return environment;
    }

    public static string ToApiString(this FlagEnvironment environment) => environment switch
    {
        FlagEnvironment.Dev => "dev",
        FlagEnvironment.Staging => "staging",
        FlagEnvironment.Prod => "prod",
        _ => throw new ArgumentOutOfRangeException(nameof(environment), environment, "Unknown environment.")
    };

    public static FlagEnvironment? Next(this FlagEnvironment environment) => environment switch
    {
        FlagEnvironment.Dev => FlagEnvironment.Staging,
        FlagEnvironment.Staging => FlagEnvironment.Prod,
        FlagEnvironment.Prod => null,
        _ => null
    };
}
