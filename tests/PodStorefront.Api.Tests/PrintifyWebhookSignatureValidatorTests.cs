using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using PodStorefront.Api.Printify;

namespace PodStorefront.Api.Tests;

public sealed class PrintifyWebhookSignatureValidatorTests
{
    [Fact]
    public void ValidSignature_ReturnsTrue()
    {
        const string secret = "test-webhook-secret";
        var payload = Encoding.UTF8.GetBytes("{\"resource\":{\"id\":\"product-1\"}}");
        var validator = CreateValidator(secret);
        var signature = ComputeSignature(secret, payload);

        Assert.True(validator.IsValid(payload, $"sha256={signature}"));
    }

    [Fact]
    public void ModifiedPayload_ReturnsFalse()
    {
        const string secret = "test-webhook-secret";
        var originalPayload = Encoding.UTF8.GetBytes("{\"resource\":{\"id\":\"product-1\"}}");
        var modifiedPayload = Encoding.UTF8.GetBytes("{\"resource\":{\"id\":\"product-2\"}}");
        var validator = CreateValidator(secret);
        var signature = ComputeSignature(secret, originalPayload);

        Assert.False(validator.IsValid(modifiedPayload, $"sha256={signature}"));
    }

    [Fact]
    public void MissingOrMalformedSignature_ReturnsFalse()
    {
        var payload = Encoding.UTF8.GetBytes("{}");
        var validator = CreateValidator("test-webhook-secret");

        Assert.False(validator.IsValid(payload, null));
        Assert.False(validator.IsValid(payload, "sha1=abc"));
        Assert.False(validator.IsValid(payload, "sha256=not-hex"));
    }

    private static PrintifyWebhookSignatureValidator CreateValidator(string secret)
    {
        return new PrintifyWebhookSignatureValidator(
            Options.Create(new PrintifyWebhookOptions { SharedSecret = secret }));
    }

    private static string ComputeSignature(string secret, byte[] payload)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(payload)).ToLowerInvariant();
    }
}
