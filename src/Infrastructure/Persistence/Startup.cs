using Retailer.Application.Common.Persistence;
using Retailer.Domain.Common.Contracts;
using Retailer.Infrastructure.Common;
using Retailer.Infrastructure.Persistence.ConnectionString;
using Retailer.Infrastructure.Persistence.Context;
using Retailer.Infrastructure.Persistence.Initialization;
using Retailer.Infrastructure.Persistence.Repository;
using Retailer.Infrastructure.Persistence.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using Serilog;

namespace Retailer.Infrastructure.Persistence;

internal static class Startup
{
    private static readonly ILogger _logger = Log.ForContext(typeof(Startup));

    internal static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        services.AddOptions<DatabaseSettings>()
            .BindConfiguration(nameof(DatabaseSettings))
            .PostConfigure(databaseSettings =>
            {
                _logger.Information("Current DB Provider: {dbProvider}", databaseSettings.DBProvider);
            })
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Register EfTransactionManager as scoped
        services.AddScoped<EfTransactionManager>();

        return services
            .AddDbContext<ApplicationDbContext>((p, m) =>
            {
                var tenantAccessor = p.GetService<Finbuckle.MultiTenant.Abstractions.IMultiTenantContextAccessor<Retailer.Domain.Multitenancy.TenantInfo>>();
                var tenantInfo = tenantAccessor?.MultiTenantContext?.TenantInfo;
                var databaseSettings = p.GetRequiredService<IOptions<DatabaseSettings>>().Value;

                var dbProvider = tenantInfo != null && !string.IsNullOrWhiteSpace(tenantInfo.DbProvider)
                    ? tenantInfo.DbProvider
                    : databaseSettings.DBProvider;

                var connectionString = tenantInfo != null && !string.IsNullOrWhiteSpace(tenantInfo.ConnectionString)
                    ? tenantInfo.ConnectionString
                    : databaseSettings.ConnectionString;

                m.UseDatabase(dbProvider, connectionString);
            })

            .AddTransient<IDatabaseInitializer, DatabaseInitializer>()
            .AddTransient<ApplicationDbSeeder>()
            .AddServices(typeof(ICustomSeeder), ServiceLifetime.Transient)
            .AddTransient<CustomSeederRunner>()

            .AddTransient<IConnectionStringSecurer, ConnectionStringSecurer>()
            .AddTransient<IConnectionStringValidator, ConnectionStringValidator>()

            .AddRepositories();
    }

    internal static DbContextOptionsBuilder UseDatabase(this DbContextOptionsBuilder builder, string dbProvider, string connectionString) =>
        builder.UseDatabase(dbProvider, connectionString, null);

    internal static DbContextOptionsBuilder UseDatabase(this DbContextOptionsBuilder builder, string dbProvider, string connectionString, string? migrationsAssembly)
    {
        builder.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));

        return dbProvider.ToLowerInvariant() switch
        {
            DbProviderKeys.Npgsql or "npgsql" or "postgres" => builder.UseNpgsql(ConfigureNpgsqlConnectionString(connectionString), e =>
                                 { e.MigrationsAssembly(migrationsAssembly ?? "Migrators.PostgreSQL"); e.UseVector(); }).UseSnakeCaseNamingConvention(),
            DbProviderKeys.SqlServer or "sqlserver" => builder.UseSqlServer(connectionString, e =>
                                 e.MigrationsAssembly(migrationsAssembly ?? "Migrators.MSSQL")).UseSnakeCaseNamingConvention(),
            _ => throw new InvalidOperationException($"DB Provider {dbProvider} is not supported."),
        };
    }

    internal static string ConfigureNpgsqlConnectionString(
        string connectionString,
        int defaultMaxPoolSize = 15,
        int defaultIdleLifetimeSeconds = 60,
        string defaultApplicationName = "RetailSuite")
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);

        if (!HasConnectionStringKey(connectionString, "MaxPoolSize", "Maximum Pool Size"))
        {
            builder.MaxPoolSize = defaultMaxPoolSize;
        }

        if (!HasConnectionStringKey(connectionString, "ConnectionIdleLifetime", "Connection Idle Lifetime"))
        {
            builder.ConnectionIdleLifetime = defaultIdleLifetimeSeconds;
        }

        if (!HasConnectionStringKey(connectionString, "ConnectionPruningInterval", "Connection Pruning Interval"))
        {
            builder.ConnectionPruningInterval = 10;
        }

        if (!HasConnectionStringKey(connectionString, "ApplicationName", "Application Name"))
        {
            builder.ApplicationName = defaultApplicationName;
        }

        return builder.ConnectionString;
    }

    private static bool HasConnectionStringKey(string connectionString, params string[] keys)
    {
        foreach (var segment in connectionString.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var eqIndex = segment.IndexOf('=');
            if (eqIndex <= 0)
            {
                continue;
            }

            var key = segment[..eqIndex].Trim();
            foreach (var candidate in keys)
            {
                if (string.Equals(key, candidate, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        // Add Repositories
        services.AddScoped(typeof(IRepository<>), typeof(ApplicationDbRepository<>));

        foreach (var aggregateRootType in
            typeof(IAggregateRoot).Assembly.GetExportedTypes()
                .Where(t => typeof(IAggregateRoot).IsAssignableFrom(t) && t.IsClass)
                .ToList())
        {
            // Add ReadRepositories.
            services.AddScoped(typeof(IReadRepository<>).MakeGenericType(aggregateRootType), sp =>
                sp.GetRequiredService(typeof(IRepository<>).MakeGenericType(aggregateRootType)));
        }

        return services;
    }
}