namespace PodStorefront.Api.Printify;

public sealed class PrintifyWebhookOptions
{
    public const string SectionName = "PrintifyWebhooks";

    public string? SharedSecret { get; set; }
}
