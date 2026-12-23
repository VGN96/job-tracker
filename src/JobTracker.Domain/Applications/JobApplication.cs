namespace JobTracker.Domain.Applications;

/// <summary>
/// A job application. Owns its status rules, so invalid transitions can't be created.
/// Experience and salary are free text, so ranges like "3-5 years" are stored as entered.
/// </summary>
public sealed class JobApplication
{
    private const int MaxShortText = 200;
    private const int MaxLongText = 20000;
    private readonly List<StatusChange> _history = new();

    private JobApplication(
        Guid id, string company, string role, DateOnly appliedOn,
        string? jobDescription, string? submittedAnswers,
        string? yearsOfExperience, string? currentSalary, string? expectedSalary)
    {
        Id = id;
        Company = company;
        Role = role;
        AppliedOn = appliedOn;
        JobDescription = jobDescription;
        SubmittedAnswers = submittedAnswers;
        YearsOfExperience = yearsOfExperience;
        CurrentSalary = currentSalary;
        ExpectedSalary = expectedSalary;
        Status = ApplicationStatus.Applied;
        _history.Add(new StatusChange(ApplicationStatus.Applied, DateTimeOffset.UtcNow));
    }

    public Guid Id { get; }
    public string Company { get; private set; }
    public string Role { get; private set; }
    public DateOnly AppliedOn { get; private set; }
    public string? JobDescription { get; private set; }
    public string? SubmittedAnswers { get; private set; }
    public string? YearsOfExperience { get; private set; }
    public string? CurrentSalary { get; private set; }
    public string? ExpectedSalary { get; private set; }
    public ApplicationStatus Status { get; private set; }
    public DateOnly? FollowUpOn { get; private set; }
    public IReadOnlyList<StatusChange> History => _history;

    public static JobApplication Create(
        string company, string role, DateOnly appliedOn,
        string? jobDescription = null, string? submittedAnswers = null,
        string? yearsOfExperience = null, string? currentSalary = null, string? expectedSalary = null)
    {
        return new JobApplication(
            Guid.NewGuid(),
            Required(company, "Company", MaxShortText),
            Required(role, "Role", MaxShortText),
            appliedOn,
            Optional(jobDescription, "Job description", MaxLongText),
            Optional(submittedAnswers, "What I submitted", MaxLongText),
            Optional(yearsOfExperience, "Experience", MaxShortText),
            Optional(currentSalary, "Current salary", MaxShortText),
            Optional(expectedSalary, "Expected salary", MaxShortText));
    }

    /// <summary>Rebuilds an application from storage. Used by persistence only.</summary>
    public static JobApplication Restore(
        Guid id, string company, string role, DateOnly appliedOn,
        string? jobDescription, string? submittedAnswers,
        ApplicationStatus status, DateOnly? followUpOn,
        IEnumerable<StatusChange> history,
        string? yearsOfExperience = null, string? currentSalary = null, string? expectedSalary = null)
    {
        var app = new JobApplication(
            id, company, role, appliedOn, jobDescription, submittedAnswers,
            yearsOfExperience, currentSalary, expectedSalary);
        app._history.Clear();
        app._history.AddRange(history);
        app.Status = status;
        app.FollowUpOn = followUpOn;
        return app;
    }

    /// <summary>Edits the descriptive fields. Status and history are not changed here.</summary>
    public void UpdateDetails(
        string company, string role, DateOnly appliedOn,
        string? jobDescription, string? submittedAnswers,
        string? yearsOfExperience, string? currentSalary, string? expectedSalary)
    {
        if (FollowUpOn is { } followUp && followUp < appliedOn)
            throw new ArgumentException("The existing follow-up date is before the new applied date.");

        Company = Required(company, "Company", MaxShortText);
        Role = Required(role, "Role", MaxShortText);
        AppliedOn = appliedOn;
        JobDescription = Optional(jobDescription, "Job description", MaxLongText);
        SubmittedAnswers = Optional(submittedAnswers, "What I submitted", MaxLongText);
        YearsOfExperience = Optional(yearsOfExperience, "Experience", MaxShortText);
        CurrentSalary = Optional(currentSalary, "Current salary", MaxShortText);
        ExpectedSalary = Optional(expectedSalary, "Expected salary", MaxShortText);
    }

    public void ChangeStatus(ApplicationStatus next)
    {
        if (!CanTransitionTo(Status, next))
            throw new InvalidOperationException($"Cannot change status from {Status} to {next}.");

        Status = next;
        _history.Add(new StatusChange(next, DateTimeOffset.UtcNow));
    }

    public void ScheduleFollowUp(DateOnly date)
    {
        if (date < AppliedOn)
            throw new ArgumentException("Follow-up cannot be before the application date.");
        FollowUpOn = date;
    }

    public bool IsFollowUpDue(DateOnly today) =>
        FollowUpOn is { } date && date <= today && IsOpen;

    public bool IsOpen =>
        Status is not (ApplicationStatus.Rejected or ApplicationStatus.Withdrawn or ApplicationStatus.Offer);

    /// <summary>Terminal states (Rejected, Withdrawn, Offer) can't move again.</summary>
    public static bool CanTransitionTo(ApplicationStatus from, ApplicationStatus to)
    {
        if (from == to) return false;
        if (from is ApplicationStatus.Rejected or ApplicationStatus.Withdrawn or ApplicationStatus.Offer)
            return false;

        return to is ApplicationStatus.Withdrawn or ApplicationStatus.Rejected
            || (int)to > (int)from;
    }

    private static string Required(string? value, string field, int max)
    {
        var text = value?.Trim();
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException($"{field} is required.");
        if (text.Length > max)
            throw new ArgumentException($"{field} must be {max} characters or fewer.");
        return text;
    }

    private static string? Optional(string? value, string field, int max)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text)) return null;
        if (text.Length > max)
            throw new ArgumentException($"{field} must be {max} characters or fewer.");
        return text;
    }
}

public sealed record StatusChange(ApplicationStatus Status, DateTimeOffset ChangedAtUtc);
