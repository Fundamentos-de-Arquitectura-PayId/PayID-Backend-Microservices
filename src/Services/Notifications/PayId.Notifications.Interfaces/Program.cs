using PayId.Notifications.Application;
using PayId.Notifications.Infrastructure;
using PayId.Notifications.Infrastructure.Persistence;
using PayId.Notifications.Interfaces.Messaging;
using PayId.Shared.Persistence;
using PayId.Shared.Web;

var builder = WebApplication.CreateBuilder(args);

builder.AddPayIdServiceDefaults("notifications", typeof(Program).Assembly);
builder.Services.AddNotificationsApplication();
builder.Services.AddNotificationsInfrastructure(builder.Configuration);
builder.Services.AddNotificationConsumers();

var app = builder.Build();
await app.MigrateDatabaseAsync<NotificationsDbContext>();
app.UsePayIdServiceDefaults();
await app.RunAsync();

/// <summary>Punto de entrada; parcial para WebApplicationFactory en las pruebas.</summary>
public partial class Program;
