namespace FlagForge.Application.Abstractions;

public interface IApiKeyHasher
{
    string Hash(string apiKey);

    string CreateSdkKey();

    string CreateAdminKey();

    string PrefixOf(string apiKey);
}
