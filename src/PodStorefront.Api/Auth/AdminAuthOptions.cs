namespace PodStorefront.Api.Auth;

public sealed class AdminAuthOptions
{
    public const string SectionName = "AdminAuth";

    public string Issuer { get; set; } = "PodStorefront";
    public string Audience { get; set; } = "PodStorefront.Api";
    public string? SigningKey { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
    public int LifetimeMinutes { get; set; } = 60;
}
