using JobTracker.Domain.Applications;

namespace JobTracker.Application.Applications;

public sealed record CreateApplicationRequest(
    string Company, string Role, DateOnly AppliedOn,
    string? JobDescription, string? SubmittedAnswers,
    string? YearsOfExperience, string? CurrentSalary, string? ExpectedSalary);

public sealed record UpdateApplicationRequest(
    string Company, string Role, DateOnly AppliedOn,
    string? JobDescription, string? SubmittedAnswers,
    string? YearsOfExperience, string? CurrentSalary, string? ExpectedSalary);

public sealed record ChangeStatusRequest(ApplicationStatus Status);

public sealed record ScheduleFollowUpRequest(DateOnly FollowUpOn);

public sealed record ApplicationDto(
    Guid Id, string Company, string Role, DateOnly AppliedOn,
    string? JobDescription, string? SubmittedAnswers,
    string? YearsOfExperience, string? CurrentSalary, string? ExpectedSalary,
    ApplicationStatus Status, DateOnly? FollowUpOn, bool IsOpen,
    IReadOnlyList<StatusChangeDto> History);

public sealed record StatusChangeDto(ApplicationStatus Status, DateTimeOffset ChangedAtUtc);
