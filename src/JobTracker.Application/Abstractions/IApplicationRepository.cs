using JobTracker.Domain.Applications;

namespace JobTracker.Application.Abstractions;

public interface IApplicationRepository
{
    Task<JobApplication?> GetByIdAsync(Guid id, string ownerId, CancellationToken ct = default);
    Task<IReadOnlyList<JobApplication>> ListAsync(string ownerId, CancellationToken ct = default);
    Task AddAsync(JobApplication application, string ownerId, CancellationToken ct = default);
    Task UpdateAsync(JobApplication application, string ownerId, CancellationToken ct = default);
    Task DeleteAsync(Guid id, string ownerId, CancellationToken ct = default);
}
