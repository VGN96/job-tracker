using JobTracker.Application.Abstractions;
using JobTracker.Application.Applications;
using JobTracker.Domain.Applications;
using JobTracker.Infrastructure;
using JobTracker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddJobTrackerInfrastructure(builder.Configuration);
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins("http://localhost:4200").AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseCors();

// Create or update the database tables on startup.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

var api = app.MapGroup("/api/applications");

api.MapPost("/", async (CreateApplicationRequest req, ApplicationService svc) =>
{
    var result = await svc.CreateAsync(req);
    return result.IsSuccess
        ? Results.Created($"/api/applications/{result.Value!.Id}", result.Value)
        : Results.BadRequest(new { error = result.Error });
});

api.MapGet("/", async (string? search, string? status, ApplicationService svc) =>
{
    ApplicationStatus? parsed = null;
    if (!string.IsNullOrWhiteSpace(status))
    {
        if (!Enum.TryParse<ApplicationStatus>(status, true, out var s))
            return Results.BadRequest(new { error = $"Unknown status '{status}'." });
        parsed = s;
    }
    return Results.Ok(await svc.ListAsync(search, parsed));
});

api.MapGet("/{id:guid}", async (Guid id, ApplicationService svc) =>
    ToHttp(await svc.GetAsync(id)));

api.MapPut("/{id:guid}/status", async (Guid id, ChangeStatusRequest req, ApplicationService svc) =>
    ToHttp(await svc.ChangeStatusAsync(id, req)));

api.MapPut("/{id:guid}/follow-up", async (Guid id, ScheduleFollowUpRequest req, ApplicationService svc) =>
    ToHttp(await svc.ScheduleFollowUpAsync(id, req)));

app.Run();

static IResult ToHttp<T>(Result<T> result) =>
    result.IsSuccess ? Results.Ok(result.Value)
    : result.Error == "Application not found." ? Results.NotFound(new { error = result.Error })
    : Results.BadRequest(new { error = result.Error });