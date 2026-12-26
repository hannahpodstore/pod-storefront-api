using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace PodStorefront.Api.Printify;

public sealed class PrintifyWebhookSignatureValidator(IOptions<PrintifyWebhookOptions> options)
{
    public bool IsValid(ReadOnlySpan<byte> payload, string? signatureHeader)
    {
        var secret = options.Value.SharedSecret;
        if (string.IsNullOrWhiteSpace(secret) ||
            string.IsNullOrWhiteSpace(signatureHeader) ||
            !signatureHeader.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        Span<byte> expected = stackalloc byte[32];
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        if (!hmac.TryComputeHash(payload, expected, out _))
        {
            return false;
        }

        var suppliedHex = signatureHeader["sha256=".Length..];
        if (suppliedHex.Length != 64)
        {
            return false;
        }

        byte[] supplied;
        try
        {
            supplied = Convert.FromHexString(suppliedHex);
        }
        catch (FormatException)
        {
            return false;
        }

        return supplied.Length == expected.Length
            && CryptographicOperations.FixedTimeEquals(expected, supplied);
    }
}
