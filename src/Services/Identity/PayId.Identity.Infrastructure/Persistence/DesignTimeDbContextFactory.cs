using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PayId.Identity.Infrastructure.Persistence;

/// <summary>Solo para "dotnet ef migrations add"; no abre conexión.</summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<IdentityDbContext>
{
    public IdentityDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<IdentityDbContext>()
            .UseMySql("Server=localhost;Database=payid_identity", new MySqlServerVersion(new Version(8, 0, 36)))
            .Options);
}
