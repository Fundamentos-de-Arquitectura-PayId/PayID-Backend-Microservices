using PayId.Compliance.Application;
using PayId.Compliance.Infrastructure;
using PayId.Compliance.Infrastructure.Persistence;
using PayId.Shared.Persistence;
using PayId.Shared.Web;

var builder = WebApplication.CreateBuilder(args);

builder.AddPayIdServiceDefaults("compliance", typeof(Program).Assembly);
builder.Services.AddComplianceApplication();
builder.Services.AddComplianceInfrastructure(builder.Configuration);

var app = builder.Build();
await app.MigrateDatabaseAsync<ComplianceDbContext>();
app.UsePayIdServiceDefaults();
await app.RunAsync();

/// <summary>Punto de entrada; parcial para WebApplicationFactory en las pruebas.</summary>
public partial class Program;
