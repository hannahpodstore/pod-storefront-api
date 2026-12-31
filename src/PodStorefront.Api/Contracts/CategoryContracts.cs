using PodStorefront.Api.Models;

namespace PodStorefront.Api.Contracts;

/// <summary>Represents a product category.</summary>
public sealed record CategoryResponse(
    int Id,
    string Name,
    bool IsActive);

/// <summary>Request to create a category. New categories are active when status is omitted.</summary>
public sealed record CreateCategoryRequest(
    string? Name,
    bool? IsActive);

/// <summary>Request to rename or change the status of a category.</summary>
public sealed record UpdateCategoryRequest(
    string? Name,
    bool IsActive);

/// <summary>Request to assign a category to a product.</summary>
public sealed record AssignCategoryRequest(
    int CategoryId);

/// <summary>Request to set tags on a product.</summary>
public sealed record UpdateProductTagsRequest(
    IReadOnlyList<string>? Tags);

/// <summary>Request to set the popup store product ID on a product.</summary>
public sealed record UpdatePopupStoreProductIdRequest(
    string? PopupStoreProductId);

/// <summary>Represents a product in the admin catalog.</summary>
public sealed record AdminProductResponse(
    string Id,
    string Title,
    string? ThumbnailUrl,
    bool IsActive,
    int CategoryId,
    string CategoryName,
    bool CategoryIsActive,
    IReadOnlyList<string> Tags,
    string? PopupStoreProductId);

public static class CategoryContractMapper
{
    public static CategoryResponse ToResponse(Category category)
    {
        return new CategoryResponse(category.Id, category.Name, category.IsActive);
    }

    public static AdminProductResponse ToAdminProductResponse(Product product)
    {
        var titleOverride = string.IsNullOrWhiteSpace(product.TitleOverride) ? null : product.TitleOverride;
        var thumbnailUrl = product.Mockups
            .OrderByDescending(mockup => mockup.IsDefault)
            .Select(mockup => mockup.SourceUrl)
            .FirstOrDefault();

        return new AdminProductResponse(
            product.PrintifyProductId,
            titleOverride ?? product.Title,
            thumbnailUrl,
            product.IsActive,
            product.CategoryId,
            product.Category.Name,
            product.Category.IsActive,
            product.Tags.ToArray(),
            product.PopupStoreProductId);
    }
}
