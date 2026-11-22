using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

// Las rutas están en ocelot.json; los hosts de destino son los nombres de servicio de Docker / Azure Container Apps.
builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);

// En Azure Container Apps el ingreso interno escucha en el puerto 80 (Gateway__DownstreamPort=80);
// en Docker Compose se conserva el 8080 de ocelot.json.
var downstreamPort = builder.Configuration["Gateway:DownstreamPort"];
if (!string.IsNullOrWhiteSpace(downstreamPort))
{
    var routeCount = builder.Configuration.GetSection("Routes").GetChildren().Count();
    builder.Configuration.AddInMemoryCollection(Enumerable.Range(0, routeCount)
        .Select(i => KeyValuePair.Create<string, string?>($"Routes:{i}:DownstreamHostAndPorts:0:Port", downstreamPort)));
}
builder.Services.AddOcelot(builder.Configuration);
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
    .AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddHealthChecks();

var otlp = builder.Configuration["OpenTelemetry:OtlpEndpoint"];
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService("payid-gateway"))
    .WithTracing(t =>
    {
        t.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation();
        if (!string.IsNullOrWhiteSpace(otlp)) t.AddOtlpExporter(o => o.Endpoint = new Uri(otlp));
    });

var app = builder.Build();
app.UseCors();
// Ocelot es terminal: salud e índice se atienden antes como middleware (con MapGet quedarían en 404).
app.UseHealthChecks("/health");
app.UseWhen(ctx => ctx.Request.Path == "/", branch => branch.Run(ctx =>
    ctx.Response.WriteAsJsonAsync(new { service = "PayID API Gateway", health = "/health" })));
await app.UseOcelot();
await app.RunAsync();

public partial class Program;
