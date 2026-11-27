using PayId.Identity.Application;
using PayId.Identity.Infrastructure;
using PayId.Identity.Infrastructure.Persistence;
using PayId.Identity.Interfaces.Messaging;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;
using PayId.Shared.Persistence;
using PayId.Shared.Web;

var builder = WebApplication.CreateBuilder(args);

// Configuración común: controladores, JWT, Swagger, ProblemDetails, salud, OpenTelemetry y caché.
builder.AddPayIdServiceDefaults("identity", typeof(Program).Assembly);
builder.Services.AddIdentityApplication();
builder.Services.AddIdentityInfrastructure(builder.Configuration);
// Adaptadores de entrada por eventos (Kafka)
builder.Services.AddEventHandler<DocumentRegistered, DocumentRegisteredConsumer>();
builder.Services.AddHostedService<PendingValidationsRetryJob>();

var app = builder.Build();
await app.MigrateDatabaseAsync<IdentityDbContext>();
app.UsePayIdServiceDefaults();
await app.RunAsync();

/// <summary>Punto de entrada; parcial para WebApplicationFactory en las pruebas.</summary>
public partial class Program;
