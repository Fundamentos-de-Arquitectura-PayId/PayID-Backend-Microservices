using PayId.Documents.Application;
using PayId.Documents.Infrastructure;
using PayId.Documents.Infrastructure.Persistence;
using PayId.Documents.Interfaces.Messaging;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;
using PayId.Shared.Persistence;
using PayId.Shared.Web;

var builder = WebApplication.CreateBuilder(args);

builder.AddPayIdServiceDefaults("documents", typeof(Program).Assembly);
builder.Services.AddDocumentsApplication();
builder.Services.AddDocumentsInfrastructure(builder.Configuration);
builder.Services.AddEventHandler<IdentityValidated, IdentityValidatedConsumer>();
builder.Services.AddEventHandler<IdentityValidationRejected, IdentityValidationRejectedConsumer>();
builder.Services.AddHostedService<DocumentExpirationJob>();

var app = builder.Build();
await app.MigrateDatabaseAsync<DocumentsDbContext>();
app.UsePayIdServiceDefaults();
await app.RunAsync();

/// <summary>Punto de entrada; parcial para WebApplicationFactory en las pruebas.</summary>
public partial class Program;
