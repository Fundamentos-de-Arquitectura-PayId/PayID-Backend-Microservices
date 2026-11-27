using PayId.Payments.Application;
using PayId.Payments.Infrastructure;
using PayId.Payments.Infrastructure.Adapters.Persistence;
using PayId.Payments.Interfaces.Messaging;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;
using PayId.Shared.Persistence;
using PayId.Shared.Web;

var builder = WebApplication.CreateBuilder(args);

builder.AddPayIdServiceDefaults("payments", typeof(Program).Assembly);
builder.Services.AddPaymentsApplication();
builder.Services.AddPaymentsInfrastructure(builder.Configuration);
builder.Services.AddEventHandler<UserRegistered, UserRegisteredConsumer>();

var app = builder.Build();
await app.MigrateDatabaseAsync<PaymentsDbContext>();
app.UsePayIdServiceDefaults();
await app.RunAsync();

/// <summary>Punto de entrada; parcial para WebApplicationFactory en las pruebas.</summary>
public partial class Program;
