using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayId.Security.Domain.Repositories;
using PayId.Security.Infrastructure.Persistence;
using PayId.Shared.Messaging;
using PayId.Shared.Persistence;

namespace PayId.Security.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddSecurityInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddPayIdMySql<SecurityDbContext>(config);
        services.AddPayIdMessaging<SecurityDbContext>(config, "payid-security");
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<SecurityDbContext>());
        services.AddScoped<IDeviceRepository, DeviceRepository>();
        services.AddScoped<IIncidentRepository, IncidentRepository>();
        return services;
    }
}
