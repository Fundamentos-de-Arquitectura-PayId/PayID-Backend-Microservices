using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PayId.Shared.Messaging;

namespace PayId.Testing;

/// <summary>
/// Levanta el microservicio en memoria (WebApplicationFactory) contra un MySQL real en contenedor,
/// con mensajería en memoria para inspeccionar los eventos publicados.
/// </summary>
public class PayIdServiceFactory<TProgram>(string database) : WebApplicationFactory<TProgram> where TProgram : class
{
    private readonly string _database = database;
    private string? _connection;

    public async Task InitializeAsync() => _connection = await MySqlTestDatabase.GetConnectionStringAsync(_database);

    protected virtual void ConfigureTestServices(IServiceCollection services) { }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        if (_connection is null) throw new InvalidOperationException("Llama a InitializeAsync antes de usar la fábrica.");
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", _connection);
        builder.UseSetting("ConnectionStrings:Redis", "");
        builder.UseSetting("Messaging:Transport", "InMemory");
        builder.UseSetting("JwtSettings:Secret", TestJwt.Secret);
        builder.UseSetting("JwtSettings:Issuer", TestJwt.Issuer);
        builder.UseSetting("JwtSettings:Audience", TestJwt.Audience);
        builder.ConfigureServices(ConfigureTestServices);
    }

    public HttpClient CreateClientFor(Guid userId, string? role = null)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestJwt.For(userId, role));
        return client;
    }

    /// <summary>Despacha el outbox y devuelve los eventos enviados al bus en memoria con el tipo indicado.</summary>
    public async Task<List<T>> PublishedAsync<T>() where T : IntegrationEvent
    {
        await DispatchOutboxAsync();
        var bus = Services.GetRequiredService<InMemoryMessageBus>();
        var topic = EventTopics.For<T>();
        return bus.Sent.Where(m => m.Topic == topic)
            .Select(m => JsonSerializer.Deserialize<T>(m.Payload, MessagingJson.Options)!).ToList();
    }

    protected virtual Task DispatchOutboxAsync() => Task.CompletedTask;
}

/// <summary>Variante que conoce el DbContext del servicio para despachar su outbox.</summary>
public class PayIdServiceFactory<TProgram, TContext>(string database) : PayIdServiceFactory<TProgram>(database)
    where TProgram : class where TContext : Microsoft.EntityFrameworkCore.DbContext
{
    protected override async Task DispatchOutboxAsync()
    {
        var dispatcher = Services.GetRequiredService<OutboxDispatcher<TContext>>();
        while (await dispatcher.DispatchPendingAsync(CancellationToken.None) > 0) { }
    }

    /// <summary>Entrega un evento de integración directamente a los manejadores del servicio.</summary>
    public Task DeliverAsync<T>(T @event) where T : IntegrationEvent =>
        Services.GetRequiredService<KafkaConsumerService>()
            .DispatchAsync(EventTopics.For<T>(), JsonSerializer.Serialize(@event, MessagingJson.Options), CancellationToken.None);
}
