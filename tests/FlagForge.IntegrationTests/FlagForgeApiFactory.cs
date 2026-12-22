using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace FlagForge.IntegrationTests;

public sealed class FlagForgeApiFactory : WebApplicationFactory<Program>
{
    public const string AdminKey = "ff_admin_integration_test_key";
    public const string SdkKey = "ff_sdk_integration_test_key";

    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"flagforge-it-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:FlagForge"] = $"Data Source={_dbPath}",
                ["Database:Provider"] = "Sqlite",
                ["Seed:Enabled"] = "true",
                ["Seed:AdminApiKey"] = AdminKey,
                ["Seed:SdkApiKey"] = SdkKey
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        TryDelete(_dbPath);
        TryDelete(_dbPath + "-shm");
        TryDelete(_dbPath + "-wal");
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
            // Best-effort cleanup of the temp SQLite file.
        }
    }
}
