using Microsoft.AspNetCore.Hosting;
using PayId.Testing;
using PayId.Users.Infrastructure.Persistence;

namespace PayId.Users.Tests.Support;

/// <summary>Microservicio Users en memoria contra MySQL en contenedor.</summary>
public sealed class UsersApiFactory() : PayIdServiceFactory<Program, UsersDbContext>("payid_users_tests")
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
    }
}

/// <summary>Instancia única por ejecución de pruebas (el contenedor MySQL se comparte).</summary>
public static class UsersApi
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static UsersApiFactory? _factory;

    public static async Task<UsersApiFactory> GetAsync()
    {
        await Gate.WaitAsync();
        try
        {
            if (_factory is null)
            {
                var factory = new UsersApiFactory();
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
