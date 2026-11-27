using Microsoft.AspNetCore.Hosting;
using PayId.Testing;
using PayId.Audit.Infrastructure.Persistence;

namespace PayId.Audit.Tests.Support;

/// <summary>Microservicio Audit en memoria contra MySQL en contenedor.</summary>
public sealed class AuditApiFactory() : PayIdServiceFactory<Program, AuditDbContext>("payid_audit_tests")
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
    }
}

/// <summary>Instancia única por ejecución de pruebas (el contenedor MySQL se comparte).</summary>
public static class AuditApi
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static AuditApiFactory? _factory;

    public static async Task<AuditApiFactory> GetAsync()
    {
        await Gate.WaitAsync();
        try
        {
            if (_factory is null)
            {
                var factory = new AuditApiFactory();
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
