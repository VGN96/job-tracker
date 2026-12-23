using JobTracker.Domain.Applications;

namespace JobTracker.Application.Search;

/// <summary>
/// Pure matching rules for search, kept out of the database so they can be tested directly.
/// The term matches company, role, and job description text, case-insensitively.
/// Infrastructure can translate the same rule into a SQL LIKE query.
/// </summary>
public static class ApplicationSearch
{
    public static bool Matches(JobApplication app, string? term)
    {
        if (string.IsNullOrWhiteSpace(term)) return true;

        var needle = term.Trim();
        return Contains(app.Company, needle)
            || Contains(app.Role, needle)
            || Contains(app.JobDescription, needle);
    }

    public static IEnumerable<JobApplication> Filter(
        IEnumerable<JobApplication> apps,
        string? term,
        ApplicationStatus? status = null)
    {
        foreach (var app in apps)
        {
            if (status is { } s && app.Status != s) continue;
            if (Matches(app, term)) yield return app;
        }
    }

    private static bool Contains(string? haystack, string needle) =>
        haystack is not null &&
        haystack.Contains(needle, StringComparison.OrdinalIgnoreCase);
}
