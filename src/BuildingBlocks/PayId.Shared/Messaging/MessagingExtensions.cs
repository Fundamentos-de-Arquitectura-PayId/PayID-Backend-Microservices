using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace PayId.Shared.Messaging;

public static class MessagingExtensions
{
    /// <summary>
    /// Registra Outbox + bus. Messaging:Transport = Kafka (por defecto) o InMemory (pruebas y desarrollo sin Kafka).
    /// </summary>
    public static IServiceCollection AddPayIdMessaging<TContext>(this IServiceCollection services, IConfiguration config, string groupId)
        where TContext : DbContext
    {
        services.Configure<KafkaOptions>(config.GetSection(KafkaOptions.Section));
        services.PostConfigure<KafkaOptions>(o => o.GroupId = config[$"{KafkaOptions.Section}:GroupId"] ?? groupId);
        services.AddScoped<IEventPublisher, OutboxEventPublisher<TContext>>();
        services.TryAddSingleton<EventSubscriptions>();
        services.AddSingleton<OutboxDispatcher<TContext>>();
        services.AddSingleton<KafkaConsumerService>();
        var transport = config["Messaging:Transport"] ?? "Kafka";
        if (transport.Equals("InMemory", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<InMemoryMessageBus>();
            services.AddSingleton<IMessageBus>(sp => sp.GetRequiredService<InMemoryMessageBus>());
        }
        else
        {
            services.AddSingleton<IMessageBus, KafkaMessageBus>();
            services.AddHostedService(sp => sp.GetRequiredService<OutboxDispatcher<TContext>>());
            services.AddHostedService(sp => sp.GetRequiredService<KafkaConsumerService>());
        }
        return services;
    }

    /// <summary>Suscribe el servicio a un evento y registra su manejador.</summary>
    public static IServiceCollection AddEventHandler<TEvent, THandler>(this IServiceCollection services)
        where TEvent : IntegrationEvent where THandler : class, IIntegrationEventHandler<TEvent>
    {
        services.AddScoped<IIntegrationEventHandler<TEvent>, THandler>();
        services.AddSingleton(new SubscriptionRegistration(EventTopics.For<TEvent>(), typeof(TEvent)));
        return services;
    }
}
