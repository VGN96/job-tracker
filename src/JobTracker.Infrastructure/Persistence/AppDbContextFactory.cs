using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace JobTracker.Infrastructure.Persistence;

/// <summary>
/// Used only by the EF Core tools (dotnet ef) when creating migrations.
/// The running API still uses the connection string from appsettings.json.
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=localhost,1433;Database=JobTracker;User Id=sa;Password=Ranpara@1996Vaishali;TrustServerCertificate=True")
            .Options;

        return new AppDbContext(options);
    }
}
