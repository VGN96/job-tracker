using JobTracker.Application.Abstractions;
using JobTracker.Domain.Applications;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Persistence;

public sealed class SqlApplicationRepository(AppDbContext db) : IApplicationRepository
{
    public async Task<JobApplication?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var record = await db.Applications.Include(a => a.History).AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id, ct);
        return record is null ? null : ApplicationMapper.ToDomain(record);
    }

    public async Task<IReadOnlyList<JobApplication>> ListAsync(CancellationToken ct = default)
    {
        var records = await db.Applications.Include(a => a.History).AsNoTracking().ToListAsync(ct);
        return records.Select(ApplicationMapper.ToDomain).ToList();
    }

    public async Task AddAsync(JobApplication application, CancellationToken ct = default)
    {
        db.Applications.Add(ApplicationMapper.ToRecord(application));
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(JobApplication application, CancellationToken ct = default)
    {
        var existing = await db.Applications.Include(a => a.History)
            .FirstOrDefaultAsync(a => a.Id == application.Id, ct)
            ?? throw new InvalidOperationException($"Application {application.Id} not found.");

        var updated = ApplicationMapper.ToRecord(application);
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

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var record = await db.Applications.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (record is null) return;
        db.Applications.Remove(record);
        await db.SaveChangesAsync(ct);
    }
}
