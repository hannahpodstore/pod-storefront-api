using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Options;
using PodStorefront.Api.Auth;

namespace PodStorefront.Api.Tests;

public sealed class AdminAuthTests
{
    [Fact]
    public void AdminTokenService_RejectsWrongCredentials()
    {
        var service = new AdminTokenService(
            Options.Create(new AdminAuthOptions
            {
                Issuer = "PodStorefront.Test",
                Audience = "PodStorefront.Api.Test",
                SigningKey = "test-signing-key-that-is-at-least-32-bytes-long",
                Username = "admin",
                Password = "correct-password",
                LifetimeMinutes = 30
            }),
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero)));

        Assert.Null(service.AuthenticateAndCreateToken("admin", "wrong-password"));
    }

    [Fact]
    public void AdminTokenService_IssuesAdminRoleToken()
    {
        var service = new AdminTokenService(
            Options.Create(new AdminAuthOptions
            {
                Issuer = "PodStorefront.Test",
                Audience = "PodStorefront.Api.Test",
                SigningKey = "test-signing-key-that-is-at-least-32-bytes-long",
                Username = "admin",
                Password = "correct-password",
                LifetimeMinutes = 30
            }),
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero)));

        var token = service.AuthenticateAndCreateToken("admin", "correct-password");

        Assert.NotNull(token);
        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Contains(parsed.Claims, claim => claim.Type == "role" && claim.Value == "Admin");
        Assert.Equal("PodStorefront.Test", parsed.Issuer);
        Assert.Contains("PodStorefront.Api.Test", parsed.Audiences);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
