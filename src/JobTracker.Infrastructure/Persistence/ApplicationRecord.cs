namespace JobTracker.Infrastructure.Persistence;

public sealed class ApplicationRecord
{
    public Guid Id { get; set; }
    /// <summary>The Identity user who owns this application. Null only for rows created before accounts existed.</summary>
    public string? OwnerId { get; set; }
    public string Company { get; set; } = "";
    public string Role { get; set; } = "";
    public DateOnly AppliedOn { get; set; }
    public string? JobDescription { get; set; }
    public string? SubmittedAnswers { get; set; }
    public string? YearsOfExperience { get; set; }
    public string? CurrentSalary { get; set; }
    public string? ExpectedSalary { get; set; }
    public int Status { get; set; }
    public DateOnly? FollowUpOn { get; set; }
    public List<StatusChangeRecord> History { get; set; } = new();
}

public sealed class StatusChangeRecord
{
    public int Id { get; set; }
    public Guid ApplicationId { get; set; }
    public int Status { get; set; }
    public DateTimeOffset ChangedAtUtc { get; set; }
}
