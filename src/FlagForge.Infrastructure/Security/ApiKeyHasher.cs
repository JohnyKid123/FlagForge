using System.Security.Cryptography;
using System.Text;
using FlagForge.Application.Abstractions;

namespace FlagForge.Infrastructure.Security;

public sealed class ApiKeyHasher : IApiKeyHasher
{
    public const string SdkPrefix = "ff_sdk_";
    public const string AdminPrefix = "ff_admin_";

    public string Hash(string apiKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(apiKey));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public string CreateSdkKey() => SdkPrefix + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();

    public string CreateAdminKey() => AdminPrefix + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();

    public string PrefixOf(string apiKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        return apiKey.Length <= 12 ? apiKey : apiKey[..12];
    }
}
