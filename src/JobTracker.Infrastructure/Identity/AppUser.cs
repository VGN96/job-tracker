using Microsoft.AspNetCore.Identity;

namespace JobTracker.Infrastructure.Identity;

/// <summary>A registered user. Passwords are hashed by ASP.NET Core Identity.</summary>
public sealed class AppUser : IdentityUser
{
}
