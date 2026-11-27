using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;

namespace PayId.Shared.Persistence;

public static class PersistenceExtensions
{
    /// <summary>MySQL 8 con Pomelo. La cadena llega por ConnectionStrings__DefaultConnection (variable de entorno o Key Vault).</summary>
    public static IServiceCollection AddPayIdMySql<TContext>(this IServiceCollection services, IConfiguration config)
        where TContext : DbContext
    {
        var connection = config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Falta ConnectionStrings__DefaultConnection.");
        services.AddDbContext<TContext>(options =>
            options.UseMySql(connection, new MySqlServerVersion(new Version(8, 0, 36)),
                mysql => mysql.EnableRetryOnFailure(5)));
        return services;
    }

    /// <summary>Aplica las migraciones al iniciar, con reintentos mientras la base de datos arranca.</summary>
    public static async Task MigrateDatabaseAsync<TContext>(this WebApplication app) where TContext : DbContext
    {
        var pipeline = new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions { MaxRetryAttempts = 10, Delay = TimeSpan.FromSeconds(3), BackoffType = DelayBackoffType.Constant })
            .Build();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Migrations");
        await pipeline.ExecuteAsync(async ct =>
        {
            logger.LogInformation("Aplicando migraciones de {Context}", typeof(TContext).Name);
            await db.Database.MigrateAsync(ct);
        });
    }
}
