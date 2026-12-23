using System.Security.Claims;

public static class ClaimsExtensions
{
    /// <summary>The logged-in user's ID, taken from the token. Throws if the token has none.</summary>
    public static string OwnerId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException("Token has no user id.");
}
