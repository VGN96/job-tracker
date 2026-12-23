namespace JobTracker.Domain.Applications;

public enum ApplicationStatus
{
    Applied = 0,
    Viewed = 1,
    Screening = 2,
    Interview = 3,
    Offer = 4,
    Rejected = 5,
    Ghosted = 6,
    Withdrawn = 7
}
