using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayId.Notifications.Domain.Repositories;
using PayId.Notifications.Infrastructure.Persistence;
using PayId.Shared.Messaging;
using PayId.Shared.Persistence;

namespace PayId.Notifications.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddNotificationsInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddPayIdMySql<NotificationsDbContext>(config);
        services.AddPayIdMessaging<NotificationsDbContext>(config, "payid-notifications");
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<NotificationsDbContext>());
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddSingleton<IPushSender, LoggingPushSender>();
        return services;
    }
}
