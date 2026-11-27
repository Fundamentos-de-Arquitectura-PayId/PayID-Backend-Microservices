using Microsoft.AspNetCore.Hosting;
using PayId.Testing;
using PayId.Compliance.Infrastructure.Persistence;

namespace PayId.Compliance.Tests.Support;

/// <summary>Microservicio Compliance en memoria contra MySQL en contenedor.</summary>
public sealed class ComplianceApiFactory() : PayIdServiceFactory<Program, ComplianceDbContext>("payid_compliance_tests")
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
    }
}

/// <summary>Instancia única por ejecución de pruebas (el contenedor MySQL se comparte).</summary>
public static class ComplianceApi
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static ComplianceApiFactory? _factory;

    public static async Task<ComplianceApiFactory> GetAsync()
    {
        await Gate.WaitAsync();
        try
        {
            if (_factory is null)
            {
                var factory = new ComplianceApiFactory();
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
