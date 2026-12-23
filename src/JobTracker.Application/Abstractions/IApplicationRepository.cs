using JobTracker.Domain.Applications;

namespace JobTracker.Application.Abstractions;

public interface IApplicationRepository
{
    Task<JobApplication?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<JobApplication>> ListAsync(CancellationToken ct = default);
    Task AddAsync(JobApplication application, CancellationToken ct = default);
    Task UpdateAsync(JobApplication application, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
