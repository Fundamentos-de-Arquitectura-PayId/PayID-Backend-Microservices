using Microsoft.AspNetCore.Hosting;
using PayId.Testing;
using PayId.Notifications.Infrastructure.Persistence;

namespace PayId.Notifications.Tests.Support;

/// <summary>Microservicio Notifications en memoria contra MySQL en contenedor.</summary>
public sealed class NotificationsApiFactory() : PayIdServiceFactory<Program, NotificationsDbContext>("payid_notifications_tests")
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
    }
}

/// <summary>Instancia única por ejecución de pruebas (el contenedor MySQL se comparte).</summary>
public static class NotificationsApi
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static NotificationsApiFactory? _factory;

    public static async Task<NotificationsApiFactory> GetAsync()
    {
        await Gate.WaitAsync();
        try
        {
            if (_factory is null)
            {
                var factory = new NotificationsApiFactory();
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
