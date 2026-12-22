using FlagForge.Application.Abstractions;
using FlagForge.Infrastructure.Metrics;
using FlagForge.Infrastructure.Persistence;
using FlagForge.Infrastructure.Persistence.Repositories;
using FlagForge.Infrastructure.Security;
using FlagForge.Infrastructure.Streaming;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FlagForge.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddFlagForgeInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.SectionName));

        var connectionString = configuration.GetConnectionString("FlagForge") ?? "Data Source=flagforge.db";
        var provider = configuration["Database:Provider"];
        var usePostgres = string.Equals(provider, "PostgreSQL", StringComparison.OrdinalIgnoreCase) ||
                          connectionString.Contains("Host=", StringComparison.OrdinalIgnoreCase);

        services.AddDbContext<FlagForgeDbContext>(options =>
        {
            if (usePostgres)
            {
                options.UseNpgsql(connectionString);
            }
            else
            {
                options.UseSqlite(connectionString);
            }
        });

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<FlagForgeDbContext>());
        services.AddScoped<IFlagRepository, FlagRepository>();
        services.AddScoped<IAuditRepository, AuditRepository>();
        services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
        services.AddSingleton<IApiKeyHasher, ApiKeyHasher>();
        services.AddSingleton<IFlagChangeBroadcaster, FlagChangeBroadcaster>();
        services.AddSingleton<IMetricsCollector, FlagForgeMetrics>();
        services.AddScoped<DatabaseInitializer>();
        return services;
    }
}
