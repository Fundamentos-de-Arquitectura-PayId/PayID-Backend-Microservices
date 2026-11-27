using PayId.Academic.Application;
using PayId.Academic.Infrastructure;
using PayId.Academic.Infrastructure.Persistence;
using PayId.Shared.Persistence;
using PayId.Shared.Web;

var builder = WebApplication.CreateBuilder(args);

builder.AddPayIdServiceDefaults("academic", typeof(Program).Assembly);
builder.Services.AddAcademicApplication();
builder.Services.AddAcademicInfrastructure(builder.Configuration);

var app = builder.Build();
await app.MigrateDatabaseAsync<AcademicDbContext>();
app.UsePayIdServiceDefaults();
await app.RunAsync();

/// <summary>Punto de entrada; parcial para WebApplicationFactory en las pruebas.</summary>
public partial class Program;
