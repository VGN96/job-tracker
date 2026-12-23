using JobTracker.Application.Abstractions;
using JobTracker.Application.Applications;
using JobTracker.Application.Search;
using JobTracker.Domain.Applications;

public sealed class FakeRepo : IApplicationRepository
{
    public readonly Dictionary<Guid, JobApplication> Store = new();
    public Task<JobApplication?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Store.GetValueOrDefault(id));
    public Task<IReadOnlyList<JobApplication>> ListAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<JobApplication>>(Store.Values.ToList());
    public Task AddAsync(JobApplication a, CancellationToken ct = default) { Store[a.Id] = a; return Task.CompletedTask; }
    public Task UpdateAsync(JobApplication a, CancellationToken ct = default) { Store[a.Id] = a; return Task.CompletedTask; }
}

public sealed class FakeEvents : IEventPublisher
{
    public readonly List<object> Published = new();
    public Task PublishAsync<TEvent>(TEvent e, CancellationToken ct = default) where TEvent : class
    { Published.Add(e); return Task.CompletedTask; }
}

public static class AppChecks
{
    public static async Task<(int pass, int fail)> RunAsync(Action<string, bool> check)
    {
        var repo = new FakeRepo();
        var events = new FakeEvents();
        var svc = new ApplicationService(repo, events);

        var created = await svc.CreateAsync(new CreateApplicationRequest(
            "Acme Ltd", "Senior .NET Engineer", new DateOnly(2026, 12, 1), "Build APIs with ASP.NET Core and SQL Server", "5 years C#"));
        check("create returns success", created.IsSuccess);
        var id = created.Value!.Id;

        var bad = await svc.CreateAsync(new CreateApplicationRequest(" ", "Dev", new DateOnly(2026, 1, 1), null, null));
        check("create with blank company returns a failure, not an exception", !bad.IsSuccess && bad.Error!.Contains("Company"));

        check("search by partial company name finds it", (await svc.ListAsync("acme")).Count == 1);
        check("search by role words finds it", (await svc.ListAsync("senior .net")).Count == 1);
        check("search by JD text finds it", (await svc.ListAsync("asp.net core")).Count == 1);
        check("search is case-insensitive", (await svc.ListAsync("ACME")).Count == 1);
        check("search for something absent returns nothing", (await svc.ListAsync("zzz-none")).Count == 0);
        check("blank search returns everything", (await svc.ListAsync("   ")).Count == 1);

        var st = await svc.ChangeStatusAsync(id, new ChangeStatusRequest(ApplicationStatus.Interview));
        check("forward status change succeeds", st.IsSuccess && st.Value!.Status == ApplicationStatus.Interview);
        var back = await svc.ChangeStatusAsync(id, new ChangeStatusRequest(ApplicationStatus.Applied));
        check("invalid backward change returns a failure", !back.IsSuccess);
        check("status filter works", (await svc.ListAsync(null, ApplicationStatus.Interview)).Count == 1);
        check("status filter excludes other statuses", (await svc.ListAsync(null, ApplicationStatus.Offer)).Count == 0);

        var fu = await svc.ScheduleFollowUpAsync(id, new ScheduleFollowUpRequest(new DateOnly(2026, 12, 10)));
        check("follow-up succeeds", fu.IsSuccess);
        check("follow-up publishes exactly one FollowUpScheduled event",
            events.Published.Count == 1 && events.Published[0] is FollowUpScheduled);

        var early = await svc.ScheduleFollowUpAsync(id, new ScheduleFollowUpRequest(new DateOnly(2026, 11, 1)));
        check("follow-up before applied date fails and publishes nothing more", !early.IsSuccess && events.Published.Count == 1);

        var missing = await svc.GetAsync(Guid.NewGuid());
        check("unknown id returns not-found failure", !missing.IsSuccess && missing.Error == "Application not found.");

        return (0, 0);
    }
}
