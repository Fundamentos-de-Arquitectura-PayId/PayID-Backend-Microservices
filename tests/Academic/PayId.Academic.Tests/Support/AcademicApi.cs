using Microsoft.AspNetCore.Hosting;
using PayId.Testing;
using PayId.Academic.Infrastructure.Persistence;

namespace PayId.Academic.Tests.Support;

/// <summary>Microservicio Academic en memoria contra MySQL en contenedor.</summary>
public sealed class AcademicApiFactory() : PayIdServiceFactory<Program, AcademicDbContext>("payid_academic_tests")
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
    }
}

/// <summary>Instancia única por ejecución de pruebas (el contenedor MySQL se comparte).</summary>
public static class AcademicApi
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static AcademicApiFactory? _factory;

    public static async Task<AcademicApiFactory> GetAsync()
    {
        await Gate.WaitAsync();
        try
        {
            if (_factory is null)
            {
                var factory = new AcademicApiFactory();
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
