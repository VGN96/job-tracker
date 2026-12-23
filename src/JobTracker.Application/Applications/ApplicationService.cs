using JobTracker.Application.Abstractions;
using JobTracker.Application.Search;
using JobTracker.Domain.Applications;

namespace JobTracker.Application.Applications;

/// <summary>Use cases for job applications. Every operation runs on behalf of one owner.</summary>
public sealed class ApplicationService(IApplicationRepository repository, IEventPublisher events)
{
    public async Task<Result<ApplicationDto>> CreateAsync(CreateApplicationRequest r, string ownerId, CancellationToken ct = default)
    {
        try
        {
            var app = JobApplication.Create(
                r.Company, r.Role, r.AppliedOn, r.JobDescription, r.SubmittedAnswers,
                r.YearsOfExperience, r.CurrentSalary, r.ExpectedSalary);
            await repository.AddAsync(app, ownerId, ct);
            return Result<ApplicationDto>.Ok(ToDto(app));
        }
        catch (ArgumentException ex)
        {
            return Result<ApplicationDto>.Fail(ex.Message);
        }
    }

    public async Task<Result<ApplicationDto>> UpdateAsync(Guid id, UpdateApplicationRequest r, string ownerId, CancellationToken ct = default)
    {
        var app = await repository.GetByIdAsync(id, ownerId, ct);
        if (app is null) return NotFound();

        try
        {
            app.UpdateDetails(
                r.Company, r.Role, r.AppliedOn, r.JobDescription, r.SubmittedAnswers,
                r.YearsOfExperience, r.CurrentSalary, r.ExpectedSalary);
        }
        catch (ArgumentException ex)
        {
            return Result<ApplicationDto>.Fail(ex.Message);
        }

        await repository.UpdateAsync(app, ownerId, ct);
        return Result<ApplicationDto>.Ok(ToDto(app));
    }

    public async Task<Result<ApplicationDto>> GetAsync(Guid id, string ownerId, CancellationToken ct = default)
    {
        var app = await repository.GetByIdAsync(id, ownerId, ct);
        return app is null ? NotFound() : Result<ApplicationDto>.Ok(ToDto(app));
    }

    public async Task<IReadOnlyList<ApplicationDto>> ListAsync(
        string ownerId, string? search = null, ApplicationStatus? status = null, CancellationToken ct = default)
    {
        var all = await repository.ListAsync(ownerId, ct);
        return ApplicationSearch.Filter(all, search, status)
            .OrderByDescending(a => a.AppliedOn)
            .Select(ToDto)
            .ToList();
    }

    public async Task<Result<ApplicationDto>> ChangeStatusAsync(Guid id, ChangeStatusRequest request, string ownerId, CancellationToken ct = default)
    {
        var app = await repository.GetByIdAsync(id, ownerId, ct);
        if (app is null) return NotFound();

        try
        {
            app.ChangeStatus(request.Status);
        }
        catch (InvalidOperationException ex)
        {
            return Result<ApplicationDto>.Fail(ex.Message);
        }

        await repository.UpdateAsync(app, ownerId, ct);
        return Result<ApplicationDto>.Ok(ToDto(app));
    }

    public async Task<Result<ApplicationDto>> ScheduleFollowUpAsync(Guid id, ScheduleFollowUpRequest request, string ownerId, CancellationToken ct = default)
    {
        var app = await repository.GetByIdAsync(id, ownerId, ct);
        if (app is null) return NotFound();

        try
        {
            app.ScheduleFollowUp(request.FollowUpOn);
        }
        catch (ArgumentException ex)
        {
            return Result<ApplicationDto>.Fail(ex.Message);
        }

        await repository.UpdateAsync(app, ownerId, ct);
        await events.PublishAsync(new FollowUpScheduled(app.Id, app.Company, app.Role, request.FollowUpOn), ct);
        return Result<ApplicationDto>.Ok(ToDto(app));
    }

    public async Task<bool> DeleteAsync(Guid id, string ownerId, CancellationToken ct = default)
    {
        var app = await repository.GetByIdAsync(id, ownerId, ct);
        if (app is null) return false;

        await repository.DeleteAsync(id, ownerId, ct);
        return true;
    }

    private static Result<ApplicationDto> NotFound() => Result<ApplicationDto>.Fail("Application not found.");

    private static ApplicationDto ToDto(JobApplication app) => new(
        app.Id, app.Company, app.Role, app.AppliedOn,
        app.JobDescription, app.SubmittedAnswers,
        app.YearsOfExperience, app.CurrentSalary, app.ExpectedSalary,
        app.Status, app.FollowUpOn, app.IsOpen,
        app.History.Select(h => new StatusChangeDto(h.Status, h.ChangedAtUtc)).ToList());
}
