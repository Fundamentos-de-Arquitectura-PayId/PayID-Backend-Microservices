using PayId.Audit.Application;
using PayId.Audit.Infrastructure;
using PayId.Audit.Infrastructure.Persistence;
using PayId.Audit.Interfaces.Messaging;
using PayId.Shared.Persistence;
using PayId.Shared.Web;

var builder = WebApplication.CreateBuilder(args);

builder.AddPayIdServiceDefaults("audit", typeof(Program).Assembly);
builder.Services.AddAuditApplication();
builder.Services.AddAuditInfrastructure(builder.Configuration);
builder.Services.AddAuditConsumers();

var app = builder.Build();
await app.MigrateDatabaseAsync<AuditDbContext>();
app.UsePayIdServiceDefaults();
await app.RunAsync();

/// <summary>Punto de entrada; parcial para WebApplicationFactory en las pruebas.</summary>
public partial class Program;
