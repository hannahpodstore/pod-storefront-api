namespace PodStorefront.Api.Printify;

public sealed class PrintifyOptions
{
    public const string SectionName = "Printify";

    public string? AccessToken { get; set; }
    public long ShopId { get; set; }
}