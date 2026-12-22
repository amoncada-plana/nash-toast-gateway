using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Plana.Toast.Gateway.Infrastructure.Persistence;

/// <summary>
/// Used only by <c>dotnet ef</c>. Creating a migration needs no database; to apply one, pass the real connection with
/// <c>dotnet ef database update --connection "..."</c> (never commit it).
/// </summary>
internal sealed class GatewayDesignTimeDbContextFactory : IDesignTimeDbContextFactory<GatewayDbContext>
{
    public GatewayDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<GatewayDbContext>().UseNpgsql("Host=localhost;Database=toast_gateway").Options);
}
