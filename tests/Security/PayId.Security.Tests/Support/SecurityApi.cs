using Microsoft.AspNetCore.Hosting;
using PayId.Testing;
using PayId.Security.Infrastructure.Persistence;

namespace PayId.Security.Tests.Support;

/// <summary>Microservicio Security en memoria contra MySQL en contenedor.</summary>
public sealed class SecurityApiFactory() : PayIdServiceFactory<Program, SecurityDbContext>("payid_security_tests")
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
    }
}

/// <summary>Instancia única por ejecución de pruebas (el contenedor MySQL se comparte).</summary>
public static class SecurityApi
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static SecurityApiFactory? _factory;

    public static async Task<SecurityApiFactory> GetAsync()
    {
        await Gate.WaitAsync();
        try
        {
            if (_factory is null)
            {
                var factory = new SecurityApiFactory();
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
