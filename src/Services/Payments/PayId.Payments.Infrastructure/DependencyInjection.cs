using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayId.Payments.Application.Ports.Out;
using PayId.Payments.Infrastructure.Adapters.Gateways;
using PayId.Payments.Infrastructure.Adapters.Persistence;
using PayId.Shared.Messaging;
using PayId.Shared.Persistence;

namespace PayId.Payments.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPaymentsInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddPayIdMySql<PaymentsDbContext>(config);
        services.AddPayIdMessaging<PaymentsDbContext>(config, "payid-payments");
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<PaymentsDbContext>());
        services.AddScoped<IWalletRepository, WalletRepository>();
        services.AddScoped<ITransportCardRepository, TransportCardRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IDebtRepository, DebtRepository>();
        services.AddScoped<ILedgerRepository, LedgerRepository>();
        // Adaptadores externos simulados (sandbox) envueltos con Polly. Se reemplazan por adaptadores HTTP reales sin tocar el dominio.
        services.AddSingleton<IPaymentGateway>(_ => new ResilientPaymentGateway(new SimulatedPaymentGateway()));
        services.AddSingleton<ITransportOperatorGateway>(_ => new ResilientTransportOperatorGateway(new SimulatedTransportOperatorGateway()));
        services.AddSingleton<IDebtProvider, SimulatedDebtProvider>();
        return services;
    }
}
