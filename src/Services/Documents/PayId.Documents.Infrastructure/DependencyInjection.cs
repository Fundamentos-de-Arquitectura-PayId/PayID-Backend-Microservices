using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayId.Documents.Application.Queries;
using PayId.Documents.Domain.Repositories;
using PayId.Documents.Infrastructure.Persistence;
using PayId.Shared.Messaging;
using PayId.Shared.Persistence;

namespace PayId.Documents.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddDocumentsInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddPayIdMySql<DocumentsDbContext>(config);
        services.AddPayIdMessaging<DocumentsDbContext>(config, "payid-documents");
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<DocumentsDbContext>());
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IRenewalRepository, RenewalRepository>();
        services.Configure<OfflinePackageOptions>(config.GetSection(OfflinePackageOptions.Section));
        services.PostConfigure<OfflinePackageOptions>(o =>
        {
            if (string.IsNullOrWhiteSpace(o.SigningKey)) o.SigningKey = config["JwtSettings:Secret"];
        });
        return services;
    }
}
