using JobTracker.Domain.Applications;

namespace JobTracker.Infrastructure.Persistence;

public static class ApplicationMapper
{
    public static JobApplication ToDomain(ApplicationRecord r) =>
        JobApplication.Restore(
            r.Id, r.Company, r.Role, r.AppliedOn, r.JobDescription, r.SubmittedAnswers,
            (ApplicationStatus)r.Status, r.FollowUpOn,
            r.History.OrderBy(h => h.ChangedAtUtc)
                .Select(h => new StatusChange((ApplicationStatus)h.Status, h.ChangedAtUtc)),
            r.YearsOfExperience, r.CurrentSalary, r.ExpectedSalary);

    public static ApplicationRecord ToRecord(JobApplication a, string ownerId) => new()
    {
        Id = a.Id,
        OwnerId = ownerId,
        Company = a.Company,
        Role = a.Role,
        AppliedOn = a.AppliedOn,
        JobDescription = a.JobDescription,
        SubmittedAnswers = a.SubmittedAnswers,
        YearsOfExperience = a.YearsOfExperience,
        CurrentSalary = a.CurrentSalary,
        ExpectedSalary = a.ExpectedSalary,
        Status = (int)a.Status,
        FollowUpOn = a.FollowUpOn,
        History = a.History.Select(h => new StatusChangeRecord
        {
            ApplicationId = a.Id,
            Status = (int)h.Status,
            ChangedAtUtc = h.ChangedAtUtc
        }).ToList()
    };
}
