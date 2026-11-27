using PayId.Security.Application;
using PayId.Security.Infrastructure;
using PayId.Security.Infrastructure.Persistence;
using PayId.Security.Interfaces.Messaging;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;
using PayId.Shared.Persistence;
using PayId.Shared.Web;

var builder = WebApplication.CreateBuilder(args);

builder.AddPayIdServiceDefaults("security", typeof(Program).Assembly);
builder.Services.AddSecurityApplication();
builder.Services.AddSecurityInfrastructure(builder.Configuration);
builder.Services.AddEventHandler<AccountLocked, AccountLockedConsumer>();

var app = builder.Build();
await app.MigrateDatabaseAsync<SecurityDbContext>();
app.UsePayIdServiceDefaults();
await app.RunAsync();

/// <summary>Punto de entrada; parcial para WebApplicationFactory en las pruebas.</summary>
public partial class Program;
