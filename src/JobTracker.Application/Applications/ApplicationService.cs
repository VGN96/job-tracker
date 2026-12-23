using JobTracker.Application.Abstractions;
using JobTracker.Application.Search;
using JobTracker.Domain.Applications;

namespace JobTracker.Application.Applications;

/// <summary>Use cases for job applications. Validation errors come back as Result failures.</summary>
public sealed class ApplicationService(IApplicationRepository repository, IEventPublisher events)
{
    public async Task<Result<ApplicationDto>> CreateAsync(CreateApplicationRequest r, CancellationToken ct = default)
    {
        try
        {
            var app = JobApplication.Create(
                r.Company, r.Role, r.AppliedOn, r.JobDescription, r.SubmittedAnswers,
                r.YearsOfExperience, r.CurrentSalary, r.ExpectedSalary);
            await repository.AddAsync(app, ct);
            return Result<ApplicationDto>.Ok(ToDto(app));
        }
        catch (ArgumentException ex)
        {
            return Result<ApplicationDto>.Fail(ex.Message);
        }
    }

    public async Task<Result<ApplicationDto>> UpdateAsync(Guid id, UpdateApplicationRequest r, CancellationToken ct = default)
    {
        var app = await repository.GetByIdAsync(id, ct);
        if (app is null) return Result<ApplicationDto>.Fail("Application not found.");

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

        await repository.UpdateAsync(app, ct);
        return Result<ApplicationDto>.Ok(ToDto(app));
    }

    public async Task<Result<ApplicationDto>> GetAsync(Guid id, CancellationToken ct = default)
    {
        var app = await repository.GetByIdAsync(id, ct);
        return app is null
            ? Result<ApplicationDto>.Fail("Application not found.")
            : Result<ApplicationDto>.Ok(ToDto(app));
    }

    public async Task<IReadOnlyList<ApplicationDto>> ListAsync(
        string? search = null, ApplicationStatus? status = null, CancellationToken ct = default)
    {
        var all = await repository.ListAsync(ct);
        return ApplicationSearch.Filter(all, search, status)
            .OrderByDescending(a => a.AppliedOn)
            .Select(ToDto)
            .ToList();
    }

    public async Task<Result<ApplicationDto>> ChangeStatusAsync(Guid id, ChangeStatusRequest request, CancellationToken ct = default)
    {
        var app = await repository.GetByIdAsync(id, ct);
        if (app is null) return Result<ApplicationDto>.Fail("Application not found.");

        try
        {
            app.ChangeStatus(request.Status);
        }
        catch (InvalidOperationException ex)
        {
            return Result<ApplicationDto>.Fail(ex.Message);
        }

        await repository.UpdateAsync(app, ct);
        return Result<ApplicationDto>.Ok(ToDto(app));
    }

    public async Task<Result<ApplicationDto>> ScheduleFollowUpAsync(Guid id, ScheduleFollowUpRequest request, CancellationToken ct = default)
    {
        var app = await repository.GetByIdAsync(id, ct);
        if (app is null) return Result<ApplicationDto>.Fail("Application not found.");

        try
        {
            app.ScheduleFollowUp(request.FollowUpOn);
        }
        catch (ArgumentException ex)
        {
            return Result<ApplicationDto>.Fail(ex.Message);
        }

        await repository.UpdateAsync(app, ct);
        await events.PublishAsync(new FollowUpScheduled(app.Id, app.Company, app.Role, request.FollowUpOn), ct);
        return Result<ApplicationDto>.Ok(ToDto(app));
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var app = await repository.GetByIdAsync(id, ct);
        if (app is null) return false;
        await repository.DeleteAsync(id, ct);
        return true;
    }

    private static ApplicationDto ToDto(JobApplication app) => new(
        app.Id, app.Company, app.Role, app.AppliedOn,
        app.JobDescription, app.SubmittedAnswers,
        app.YearsOfExperience, app.CurrentSalary, app.ExpectedSalary,
        app.Status, app.FollowUpOn, app.IsOpen,
        app.History.Select(h => new StatusChangeDto(h.Status, h.ChangedAtUtc)).ToList());
}
