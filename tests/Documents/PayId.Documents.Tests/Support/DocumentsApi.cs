using Microsoft.AspNetCore.Hosting;
using PayId.Testing;
using PayId.Documents.Infrastructure.Persistence;

namespace PayId.Documents.Tests.Support;

/// <summary>Microservicio Documents en memoria contra MySQL en contenedor.</summary>
public sealed class DocumentsApiFactory() : PayIdServiceFactory<Program, DocumentsDbContext>("payid_documents_tests")
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("ExpirationScan:Enabled", "false");
    }
}

/// <summary>Instancia única por ejecución de pruebas (el contenedor MySQL se comparte).</summary>
public static class DocumentsApi
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static DocumentsApiFactory? _factory;

    public static async Task<DocumentsApiFactory> GetAsync()
    {
        await Gate.WaitAsync();
        try
        {
            if (_factory is null)
            {
                var factory = new DocumentsApiFactory();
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
