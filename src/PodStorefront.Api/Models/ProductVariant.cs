namespace PodStorefront.Api.Models;

public sealed class ProductVariant
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public required string PrintifyVariantId { get; set; }
    public required string Title { get; set; }
    public int PriceInCents { get; set; }
    public bool IsEnabled { get; set; }
    public required string OptionValuesJson { get; set; }
    public Product Product { get; set; } = null!;
}