using JobTracker.Application.Abstractions;
using JobTracker.Domain.Applications;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Persistence;

/// <summary>
/// Every query filters by owner. A record belonging to someone else is treated
/// exactly like a record that doesn't exist.
/// </summary>
public sealed class SqlApplicationRepository(AppDbContext db) : IApplicationRepository
{
    public async Task<JobApplication?> GetByIdAsync(Guid id, string ownerId, CancellationToken ct = default)
    {
        var record = await db.Applications.Include(a => a.History).AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id && a.OwnerId == ownerId, ct);
        return record is null ? null : ApplicationMapper.ToDomain(record);
    }

    public async Task<IReadOnlyList<JobApplication>> ListAsync(string ownerId, CancellationToken ct = default)
    {
        var records = await db.Applications.Include(a => a.History).AsNoTracking()
            .Where(a => a.OwnerId == ownerId)
            .ToListAsync(ct);
        return records.Select(ApplicationMapper.ToDomain).ToList();
    }

    public async Task AddAsync(JobApplication application, string ownerId, CancellationToken ct = default)
    {
        db.Applications.Add(ApplicationMapper.ToRecord(application, ownerId));
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(JobApplication application, string ownerId, CancellationToken ct = default)
    {
        var existing = await db.Applications.Include(a => a.History)
            .FirstOrDefaultAsync(a => a.Id == application.Id && a.OwnerId == ownerId, ct)
            ?? throw new InvalidOperationException($"Application {application.Id} not found.");

        var updated = ApplicationMapper.ToRecord(application, ownerId);
        existing.Company = updated.Company;
        existing.Role = updated.Role;
        existing.AppliedOn = updated.AppliedOn;
        existing.JobDescription = updated.JobDescription;
        existing.SubmittedAnswers = updated.SubmittedAnswers;
        existing.YearsOfExperience = updated.YearsOfExperience;
        existing.CurrentSalary = updated.CurrentSalary;
        existing.ExpectedSalary = updated.ExpectedSalary;
        existing.Status = updated.Status;
        existing.FollowUpOn = updated.FollowUpOn;

        var storedAt = existing.History.Select(h => h.ChangedAtUtc).ToHashSet();
        foreach (var change in updated.History.Where(h => !storedAt.Contains(h.ChangedAtUtc)))
            existing.History.Add(change);

        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, string ownerId, CancellationToken ct = default)
    {
        var record = await db.Applications
            .FirstOrDefaultAsync(a => a.Id == id && a.OwnerId == ownerId, ct);
        if (record is null) return;

        db.Applications.Remove(record);
        await db.SaveChangesAsync(ct);
    }
}
