namespace PodStorefront.Api.Models;

public sealed class Product
{
    public int Id { get; set; }
    public long PrintifyShopId { get; set; }
    public required string PrintifyProductId { get; set; }
    public string? PopupStoreProductId { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public string? TitleOverride { get; set; }
    public string? DescriptionOverride { get; set; }
    public int CategoryId { get; set; }
    public List<string> Tags { get; set; } = [];
    public bool IsActive { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime LastSyncedAtUtc { get; set; }
    public Category Category { get; set; } = null!;
    public List<ProductVariant> Variants { get; set; } = [];
    public List<ProductMockup> Mockups { get; set; } = [];
}