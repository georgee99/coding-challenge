using GateAnalytics.Application.Abstractions;
using GateAnalytics.Application.Analytics.Services;
using GateAnalytics.Infrastructure.Analytics;
using GateAnalytics.Infrastructure.BackgroundServices;
using GateAnalytics.Infrastructure.EventQueue;
using GateAnalytics.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GateAnalytics.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration config
    )
    {
        var connectionString =
            config.GetConnectionString("Sqlite") ?? "Data Source=gateanalytics.db";

        services.AddDbContext<GateAnalyticsDbContext>(options =>
            options.UseSqlite(connectionString)
        );

        // Register event queue as singleton (shared across all services)
        services.AddSingleton<IEventQueue, InMemoryEventQueue>();

        // Register application services
        services.AddScoped<IAnalyticsService, AnalyticsService>();

        // Register background services
        services.AddHostedService<EventGeneratorHostedService>();
        services.AddHostedService<EventConsumerHostedService>();

        return services;
    }
}
