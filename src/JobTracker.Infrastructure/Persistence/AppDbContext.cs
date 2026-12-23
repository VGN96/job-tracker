using JobTracker.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser>(options)
{
    public DbSet<ApplicationRecord> Applications => Set<ApplicationRecord>();
    public DbSet<StatusChangeRecord> StatusChanges => Set<StatusChangeRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicationRecord>(e =>
        {
            e.ToTable("Applications");
            e.HasKey(x => x.Id);
            e.Property(x => x.Company).HasMaxLength(200).IsRequired();
            e.Property(x => x.Role).HasMaxLength(200).IsRequired();
            e.Property(x => x.OwnerId).HasMaxLength(450);
            e.Property(x => x.JobDescription).HasColumnType("nvarchar(max)");
            e.Property(x => x.SubmittedAnswers).HasColumnType("nvarchar(max)");
            e.HasIndex(x => x.OwnerId);
            e.HasIndex(x => x.Company);
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.FollowUpOn);
            e.HasMany(x => x.History)
             .WithOne()
             .HasForeignKey(h => h.ApplicationId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<StatusChangeRecord>(e =>
        {
            e.ToTable("StatusChanges");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedOnAdd();
            e.HasIndex(x => x.ApplicationId);
        });
    }
}
