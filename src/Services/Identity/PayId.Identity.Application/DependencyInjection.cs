using Microsoft.Extensions.DependencyInjection;
using PayId.Identity.Application.Validations;

namespace PayId.Identity.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        services.AddScoped<ReniecValidationProcessor>();
        return services;
    }
}
