using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using PayId.Identity.Application;
using PayId.Identity.Infrastructure.Persistence;
using PayId.Testing;

namespace PayId.Identity.Tests.Support;

/// <summary>Microservicio de Identidad en memoria contra MySQL en contenedor (compartido por las pruebas).</summary>
public sealed class IdentityApiFactory() : PayIdServiceFactory<Program, IdentityDbContext>("payid_identity_tests")
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Reniec:BaseUrl", "");
        builder.UseSetting("Reniec:RetryPendingEnabled", "false");
    }
}

public static class IdentityApi
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static IdentityApiFactory? _factory;

    public static async Task<IdentityApiFactory> GetAsync()
    {
        await Gate.WaitAsync();
        try
        {
            if (_factory is null)
            {
                var factory = new IdentityApiFactory();
                await factory.InitializeAsync();
                _ = factory.Server; // arranca el host y aplica migraciones
                _factory = factory;
            }
            return _factory;
        }
        finally
        {
            Gate.Release();
        }
    }

    public static string UniqueEmail() => $"user{Guid.NewGuid():N}@payid.test";

    public static async Task<UserDto> RegisterAsync(HttpClient client, string email, string password = "Segura2025", string? dni = null)
    {
        var response = await client.PostAsJsonAsync("/api/v1/users", new { email, fullName = "Usuario Prueba", password, dni });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<UserDto>())!;
    }
}
