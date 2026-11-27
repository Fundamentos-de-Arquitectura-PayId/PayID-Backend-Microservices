using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayId.Users.Domain.Repositories;
using PayId.Users.Infrastructure.Persistence;
using PayId.Shared.Messaging;
using PayId.Shared.Persistence;

namespace PayId.Users.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddUsersInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddPayIdMySql<UsersDbContext>(config);
        services.AddPayIdMessaging<UsersDbContext>(config, "payid-users");
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<UsersDbContext>());
        services.AddScoped<IUserProfileRepository, UserProfileRepository>();
        services.AddScoped<IFamilyProfileRepository, FamilyProfileRepository>();
        services.AddSingleton<IPinHasher, BCryptPinHasher>();
        return services;
    }
}
