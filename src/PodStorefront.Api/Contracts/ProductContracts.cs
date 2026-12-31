using System.Text.Json;

namespace PodStorefront.Api.Contracts;

/// <summary>Represents an active storefront product with its enabled variant price range.</summary>
public sealed record ProductListResponse(
    string Id,
    string? PopupStoreProductId,
    string Title,
    string? Description,
    string? TitleOverride,
    string? DescriptionOverride,
    int CategoryId,
    string CategoryName,
    IReadOnlyList<string> Tags,
    int MinPriceInCents,
    int MaxPriceInCents,
    IReadOnlyList<ProductMockupResponse> Mockups);

/// <summary>Represents an active storefront product with its enabled variants.</summary>
public sealed record ProductDetailResponse(
    string Id,
    string? PopupStoreProductId,
    string Title,
    string? Description,
    string? TitleOverride,
    string? DescriptionOverride,
    int CategoryId,
    string CategoryName,
    IReadOnlyList<string> Tags,
    IReadOnlyList<ProductVariantResponse> Variants,
    IReadOnlyList<ProductMockupResponse> Mockups);

/// <summary>Represents an enabled product variant.</summary>
public sealed record ProductVariantResponse(
    string Id,
    string Title,
    int PriceInCents,
    IReadOnlyDictionary<string, string> Options);

/// <summary>Represents a Printify mockup associated with product variants.</summary>
public sealed record ProductMockupResponse(
    string Id,
    string SourceUrl,
    string? Position,
    bool IsDefault,
    IReadOnlyList<string> VariantIds);

public static class ProductContractMapper
{
    public static string? SanitizeDescription(Ganss.Xss.HtmlSanitizer sanitizer, string? description)
    {
        return string.IsNullOrWhiteSpace(description) ? description : sanitizer.Sanitize(description);
    }

    public static IReadOnlyDictionary<string, string> ParseOptions(string optionValuesJson)
    {
        return JsonSerializer.Deserialize<Dictionary<string, string>>(optionValuesJson)
            ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    public static IReadOnlyList<string> ParseVariantIds(string variantIdsJson)
    {
        var ids = JsonSerializer.Deserialize<List<int>>(variantIdsJson) ?? [];
        return ids.Select(id => id.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToArray();
    }
}
