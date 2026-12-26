using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace PodStorefront.Api.Auth;

public sealed class AdminTokenService(IOptions<AdminAuthOptions> options, TimeProvider timeProvider)
{
    public string? AuthenticateAndCreateToken(string username, string password)
    {
        var settings = options.Value;

        if (string.IsNullOrWhiteSpace(settings.Username) ||
            string.IsNullOrWhiteSpace(settings.Password) ||
            string.IsNullOrWhiteSpace(settings.SigningKey))
        {
            throw new InvalidOperationException("Configure AdminAuth:Username, AdminAuth:Password, and AdminAuth:SigningKey through user secrets.");
        }

        if (!FixedTimeEquals(username, settings.Username) || !FixedTimeEquals(password, settings.Password))
        {
            return null;
        }

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey));
        var now = timeProvider.GetUtcNow();
        var claims = new[]
        {
            new Claim("name", settings.Username),
            new Claim("role", "Admin")
        };

        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: now.AddMinutes(settings.LifetimeMinutes).UtcDateTime,
            signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static bool FixedTimeEquals(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);
        var comparableLength = Math.Max(leftBytes.Length, rightBytes.Length);

        Array.Resize(ref leftBytes, comparableLength);
        Array.Resize(ref rightBytes, comparableLength);

        return CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }
}
