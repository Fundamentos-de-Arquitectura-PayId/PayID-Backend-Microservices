using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayId.Academic.Domain.Repositories;
using PayId.Academic.Infrastructure.Persistence;
using PayId.Academic.Infrastructure.Sunedu;
using PayId.Shared.Messaging;
using PayId.Shared.Persistence;

namespace PayId.Academic.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddAcademicInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddPayIdMySql<AcademicDbContext>(config);
        services.AddPayIdMessaging<AcademicDbContext>(config, "payid-academic");
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AcademicDbContext>());
        services.AddScoped<ICredentialRepository, CredentialRepository>();
        services.AddSingleton<ISuneduGateway, SimulatedSuneduGateway>();
        return services;
    }
}
