using Microsoft.Extensions.DependencyInjection;
using PayId.Payments.Application.Services;

namespace PayId.Payments.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddPaymentsApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        services.AddScoped<PaymentProcessor>();
        return services;
    }
}
