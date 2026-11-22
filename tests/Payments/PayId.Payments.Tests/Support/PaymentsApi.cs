using Microsoft.AspNetCore.Hosting;
using PayId.Testing;
using PayId.Payments.Infrastructure.Adapters.Persistence;

namespace PayId.Payments.Tests.Support;

/// <summary>Microservicio Payments en memoria contra MySQL en contenedor.</summary>
public sealed class PaymentsApiFactory() : PayIdServiceFactory<Program, PaymentsDbContext>("payid_payments_tests")
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
    }
}

/// <summary>Instancia única por ejecución de pruebas (el contenedor MySQL se comparte).</summary>
public static class PaymentsApi
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static PaymentsApiFactory? _factory;

    public static async Task<PaymentsApiFactory> GetAsync()
    {
        await Gate.WaitAsync();
        try
        {
            if (_factory is null)
            {
                var factory = new PaymentsApiFactory();
                await factory.InitializeAsync();
                _ = factory.Server;
                _factory = factory;
            }
            return _factory;
        }
        finally
        {
            Gate.Release();
        }
    }
}
