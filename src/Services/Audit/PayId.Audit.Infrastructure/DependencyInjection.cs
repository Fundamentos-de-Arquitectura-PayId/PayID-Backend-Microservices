using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayId.Audit.Domain.Repositories;
using PayId.Audit.Infrastructure.Persistence;
using PayId.Shared.Messaging;
using PayId.Shared.Persistence;

namespace PayId.Audit.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddAuditInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddPayIdMySql<AuditDbContext>(config);
        services.AddPayIdMessaging<AuditDbContext>(config, "payid-audit");
        services.AddScoped<IAuditRepository, AuditRepository>();
        return services;
    }
}
