using System.Globalization;

namespace FlagForge.Domain.Targeting;

public readonly record struct Semver(int Major, int Minor, int Patch) : IComparable<Semver>
{
    public static bool TryParse(string? value, out Semver version)
    {
        version = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var core = value.Trim();
        var plus = core.IndexOf('+', StringComparison.Ordinal);
        if (plus >= 0)
        {
            core = core[..plus];
        }

        var dash = core.IndexOf('-', StringComparison.Ordinal);
        if (dash >= 0)
        {
            core = core[..dash];
        }

        var parts = core.Split('.', StringSplitOptions.None);
        if (parts.Length is < 1 or > 3)
        {
            return false;
        }

        if (!TryParsePart(parts[0], out var major))
        {
            return false;
        }

        var minor = 0;
        var patch = 0;
        if (parts.Length > 1 && !TryParsePart(parts[1], out minor))
        {
            return false;
        }

        if (parts.Length > 2 && !TryParsePart(parts[2], out patch))
        {
            return false;
        }

        version = new Semver(major, minor, patch);
        return true;
    }

    public int CompareTo(Semver other)
    {
        var major = Major.CompareTo(other.Major);
        if (major != 0)
        {
            return major;
        }

        var minor = Minor.CompareTo(other.Minor);
        return minor != 0 ? minor : Patch.CompareTo(other.Patch);
    }

    public static bool operator >=(Semver left, Semver right) => left.CompareTo(right) >= 0;

    public static bool operator <=(Semver left, Semver right) => left.CompareTo(right) <= 0;

    public static bool operator >(Semver left, Semver right) => left.CompareTo(right) > 0;

    public static bool operator <(Semver left, Semver right) => left.CompareTo(right) < 0;

    public override string ToString() => $"{Major}.{Minor}.{Patch}";

    private static bool TryParsePart(string part, out int value)
    {
        value = 0;
        if (part.Length == 0 || (part.Length > 1 && part[0] == '0'))
        {
            return false;
        }

        return int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value >= 0;
    }
}
