using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;
using PayId.Shared.Persistence;
using PayId.Shared.Web;
using PayId.Users.Application;
using PayId.Users.Infrastructure;
using PayId.Users.Infrastructure.Persistence;
using PayId.Users.Interfaces.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.AddPayIdServiceDefaults("users", typeof(Program).Assembly);
builder.Services.AddUsersApplication();
builder.Services.AddUsersInfrastructure(builder.Configuration);
builder.Services.AddEventHandler<UserRegistered, UserRegisteredConsumer>();

var app = builder.Build();
await app.MigrateDatabaseAsync<UsersDbContext>();
app.UsePayIdServiceDefaults();
await app.RunAsync();

/// <summary>Punto de entrada; parcial para WebApplicationFactory en las pruebas.</summary>
public partial class Program;
