namespace PodStorefront.Api.Models;

public sealed class ProductMockup
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public required string PrintifyMockupId { get; set; }
    public required string SourceUrl { get; set; }
    public string? Position { get; set; }
    public bool IsDefault { get; set; }
    public required string VariantIdsJson { get; set; }
    public Product Product { get; set; } = null!;
}