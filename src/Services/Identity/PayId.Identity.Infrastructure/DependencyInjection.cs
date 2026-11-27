using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayId.Identity.Application.Ports.Out;
using PayId.Identity.Infrastructure.Persistence;
using PayId.Identity.Infrastructure.Reniec;
using PayId.Identity.Infrastructure.Security;
using PayId.Shared.Messaging;
using PayId.Shared.Persistence;
using PayId.Shared.Web;

namespace PayId.Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddPayIdMySql<IdentityDbContext>(config);
        services.AddPayIdMessaging<IdentityDbContext>(config, "payid-identity");
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<IdentityDbContext>());
        services.AddScoped<IUserAccountRepository, UserAccountRepository>();
        services.AddScoped<IIdentityValidationRepository, IdentityValidationRepository>();
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IRefreshTokenStore, DistributedRefreshTokenStore>();

        services.Configure<ReniecOptions>(config.GetSection(ReniecOptions.Section));
        var reniecUrl = config[$"{ReniecOptions.Section}:BaseUrl"];
        if (string.IsNullOrWhiteSpace(reniecUrl))
            services.AddSingleton<IReniecGateway, SimulatedReniecGateway>();
        else
            services.AddHttpClient<IReniecGateway, HttpReniecGateway>(c => c.BaseAddress = new Uri(reniecUrl.TrimEnd('/') + "/"))
                .AddPayIdResilience();
        return services;
    }
}
