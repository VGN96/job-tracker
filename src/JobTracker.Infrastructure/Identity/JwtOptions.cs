namespace JobTracker.Infrastructure.Identity;

/// <summary>Token settings. The signing key comes from the Jwt__Key environment variable, never from source files.</summary>
public sealed class JwtOptions
{
    public string Key { get; set; } = "";
    public string Issuer { get; set; } = "job-tracker";
    public string Audience { get; set; } = "job-tracker-web";
    public int ExpiryMinutes { get; set; } = 1440;
}
