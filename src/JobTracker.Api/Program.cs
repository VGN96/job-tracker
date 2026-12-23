using System.Security.Claims;
using JobTracker.Application.Abstractions;
using JobTracker.Application.Applications;
using JobTracker.Domain.Applications;
using JobTracker.Infrastructure;
using JobTracker.Infrastructure.Identity;
using JobTracker.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddJobTrackerInfrastructure(builder.Configuration);

builder.Services.AddIdentityCore<AppUser>(o =>
{
    o.User.RequireUniqueEmail = true;
    o.Password.RequiredLength = 8;
})
.AddEntityFrameworkStores<AppDbContext>();

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
    throw new InvalidOperationException("Set Jwt__Key to at least 32 characters (see .env).");

builder.Services.AddSingleton<JwtTokenService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.SetIsOriginAllowed(origin => new Uri(origin).Host == "localhost")
     .AllowAnyHeader()
     .AllowAnyMethod()));

var app = builder.Build();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

// Public: anyone can register or log in.
var auth = app.MapGroup("/api/auth");

auth.MapPost("/register", async (RegisterRequest req, UserManager<AppUser> users, JwtTokenService tokens) =>
{
    var email = req.Email.Trim().ToLowerInvariant();
    var user = new AppUser { UserName = email, Email = email };

    var result = await users.CreateAsync(user, req.Password);
    if (!result.Succeeded)
        return Results.BadRequest(new { error = string.Join(" ", result.Errors.Select(e => e.Description)) });

    return Results.Ok(new AuthResponse(tokens.CreateToken(user), email));
});

auth.MapPost("/login", async (LoginRequest req, UserManager<AppUser> users, JwtTokenService tokens) =>
{
    var user = await users.FindByEmailAsync(req.Email.Trim().ToLowerInvariant());
    if (user is null || !await users.CheckPasswordAsync(user, req.Password))
        return Results.Unauthorized();

    return Results.Ok(new AuthResponse(tokens.CreateToken(user), user.Email!));
});

// Private: every route below requires a valid token.
var api = app.MapGroup("/api/applications").RequireAuthorization();

api.MapPost("/", async (CreateApplicationRequest req, ClaimsPrincipal user, ApplicationService svc) =>
{
    var result = await svc.CreateAsync(req, user.OwnerId());
    return result.IsSuccess
        ? Results.Created($"/api/applications/{result.Value!.Id}", result.Value)
        : Results.BadRequest(new { error = result.Error });
});

api.MapGet("/", async (string? search, string? status, ClaimsPrincipal user, ApplicationService svc) =>
{
    ApplicationStatus? parsed = null;
    if (!string.IsNullOrWhiteSpace(status))
    {
        if (!Enum.TryParse<ApplicationStatus>(status, true, out var s))
            return Results.BadRequest(new { error = $"Unknown status '{status}'." });
        parsed = s;
    }
    return Results.Ok(await svc.ListAsync(user.OwnerId(), search, parsed));
});

api.MapGet("/{id:guid}", async (Guid id, ClaimsPrincipal user, ApplicationService svc) =>
    ToHttp(await svc.GetAsync(id, user.OwnerId())));

api.MapPut("/{id:guid}", async (Guid id, UpdateApplicationRequest req, ClaimsPrincipal user, ApplicationService svc) =>
    ToHttp(await svc.UpdateAsync(id, req, user.OwnerId())));

api.MapPut("/{id:guid}/status", async (Guid id, ChangeStatusRequest req, ClaimsPrincipal user, ApplicationService svc) =>
    ToHttp(await svc.ChangeStatusAsync(id, req, user.OwnerId())));

api.MapPut("/{id:guid}/follow-up", async (Guid id, ScheduleFollowUpRequest req, ClaimsPrincipal user, ApplicationService svc) =>
    ToHttp(await svc.ScheduleFollowUpAsync(id, req, user.OwnerId())));

api.MapDelete("/{id:guid}", async (Guid id, ClaimsPrincipal user, ApplicationService svc) =>
    await svc.DeleteAsync(id, user.OwnerId())
        ? Results.NoContent()
        : Results.NotFound(new { error = "Application not found." }));

app.Run();

static IResult ToHttp<T>(Result<T> result) =>
    result.IsSuccess ? Results.Ok(result.Value)
    : result.Error == "Application not found." ? Results.NotFound(new { error = result.Error })
    : Results.BadRequest(new { error = result.Error });
