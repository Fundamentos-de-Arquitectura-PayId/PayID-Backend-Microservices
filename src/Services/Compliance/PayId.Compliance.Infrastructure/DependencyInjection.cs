using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayId.Compliance.Domain.Repositories;
using PayId.Compliance.Infrastructure.Persistence;
using PayId.Shared.Messaging;
using PayId.Shared.Persistence;

namespace PayId.Compliance.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddComplianceInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddPayIdMySql<ComplianceDbContext>(config);
        services.AddPayIdMessaging<ComplianceDbContext>(config, "payid-compliance");
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ComplianceDbContext>());
        services.AddScoped<IConsentRepository, ConsentRepository>();
        return services;
    }
}
