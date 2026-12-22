using FlagForge.Application.Abstractions;
using FlagForge.Application.Caching;
using FlagForge.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace FlagForge.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddFlagForgeApplication(this IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IFlagCache, FlagSnapshotCache>();
        services.AddScoped<FlagManagementService>();
        services.AddScoped<EvaluationService>();
        services.AddScoped<AuditQueryService>();
        services.AddScoped<ApiKeyService>();
        return services;
    }
}
