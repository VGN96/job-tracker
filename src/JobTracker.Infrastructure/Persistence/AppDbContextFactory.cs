using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace JobTracker.Infrastructure.Persistence;

/// <summary>
/// Used only by the EF Core tools (dotnet ef). The password comes from the
/// SA_PASSWORD environment variable, so no secret is stored in source control.
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var password = Environment.GetEnvironmentVariable("SA_PASSWORD") ?? "CHANGE_ME";
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer($"Server=localhost,1433;Database=JobTracker;User Id=sa;Password={password};TrustServerCertificate=True")
            .Options;

        return new AppDbContext(options);
    }
}
