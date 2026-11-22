using Microsoft.Extensions.DependencyInjection;

namespace PayId.Compliance.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddComplianceApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        return services;
    }
}
