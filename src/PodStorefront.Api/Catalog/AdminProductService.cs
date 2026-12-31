using Microsoft.EntityFrameworkCore;
using PodStorefront.Api.Contracts;
using PodStorefront.Api.Data;

namespace PodStorefront.Api.Catalog;

public enum AssignCategoryStatus
{
    Success,
    ProductNotFound,
    CategoryNotFound,
    CategoryInactive
}

public sealed record AssignCategoryResult(
    AssignCategoryStatus Status,
    AdminProductResponse? Product = null,
    string? Error = null)
{
    public static AssignCategoryResult Success(AdminProductResponse product)
    {
        return new AssignCategoryResult(AssignCategoryStatus.Success, product);
    }

    public static AssignCategoryResult ProductNotFound(string error)
    {
        return new AssignCategoryResult(AssignCategoryStatus.ProductNotFound, Error: error);
    }

    public static AssignCategoryResult CategoryNotFound(string error)
    {
        return new AssignCategoryResult(AssignCategoryStatus.CategoryNotFound, Error: error);
    }

    public static AssignCategoryResult CategoryInactive(string error)
    {
        return new AssignCategoryResult(AssignCategoryStatus.CategoryInactive, Error: error);
    }
}

public enum UpdateTagsStatus
{
    Success,
    ProductNotFound,
    Invalid
}

public sealed record UpdateTagsResult(
    UpdateTagsStatus Status,
    AdminProductResponse? Product = null,
    string? Error = null)
{
    public static UpdateTagsResult Success(AdminProductResponse product)
    {
        return new UpdateTagsResult(UpdateTagsStatus.Success, product);
    }

    public static UpdateTagsResult ProductNotFound(string error)
    {
        return new UpdateTagsResult(UpdateTagsStatus.ProductNotFound, Error: error);
    }

    public static UpdateTagsResult Invalid(string error)
    {
        return new UpdateTagsResult(UpdateTagsStatus.Invalid, Error: error);
    }
}

public enum UpdatePopupStoreProductIdStatus
{
    Success,
    ProductNotFound
}

public sealed record UpdatePopupStoreProductIdResult(
    UpdatePopupStoreProductIdStatus Status,
    AdminProductResponse? Product = null,
    string? Error = null)
{
    public static UpdatePopupStoreProductIdResult Success(AdminProductResponse product)
    {
        return new UpdatePopupStoreProductIdResult(UpdatePopupStoreProductIdStatus.Success, product);
    }

    public static UpdatePopupStoreProductIdResult ProductNotFound(string error)
    {
        return new UpdatePopupStoreProductIdResult(UpdatePopupStoreProductIdStatus.ProductNotFound, Error: error);
    }
}

public sealed class AdminProductService(StoreDbContext dbContext)
{
    public async Task<IReadOnlyList<AdminProductResponse>> ListProductsAsync(CancellationToken cancellationToken)
    {
        var products = await dbContext.Products
            .AsNoTracking()
            .Include(product => product.Category)
            .Include(product => product.Mockups)
            .OrderBy(product => product.Title)
            .ToListAsync(cancellationToken);

        return products.Select(CategoryContractMapper.ToAdminProductResponse).ToArray();
    }

    public async Task<AssignCategoryResult> AssignCategoryAsync(
        string productId,
        int categoryId,
        CancellationToken cancellationToken)
    {
        var product = await dbContext.Products
            .Include(candidate => candidate.Category)
            .Include(candidate => candidate.Mockups)
            .SingleOrDefaultAsync(
                candidate => candidate.PrintifyProductId == productId,
                cancellationToken);
        if (product is null)
        {
            return AssignCategoryResult.ProductNotFound("Product was not found.");
        }

        var category = await dbContext.Categories
            .SingleOrDefaultAsync(candidate => candidate.Id == categoryId, cancellationToken);
        if (category is null)
        {
            return AssignCategoryResult.CategoryNotFound("Category was not found.");
        }

        if (!category.IsActive)
        {
            return AssignCategoryResult.CategoryInactive("Inactive categories cannot be assigned to products.");
        }

        product.CategoryId = category.Id;
        product.Category = category;
        await dbContext.SaveChangesAsync(cancellationToken);

        return AssignCategoryResult.Success(CategoryContractMapper.ToAdminProductResponse(product));
    }

    public async Task<UpdateTagsResult> UpdateTagsAsync(
        string productId,
        IReadOnlyList<string>? tags,
        CancellationToken cancellationToken)
    {
        var product = await dbContext.Products
            .Include(candidate => candidate.Category)
            .Include(candidate => candidate.Mockups)
            .SingleOrDefaultAsync(
                candidate => candidate.PrintifyProductId == productId,
                cancellationToken);
        if (product is null)
        {
            return UpdateTagsResult.ProductNotFound("Product was not found.");
        }

        var normalized = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (tags is not null)
        {
            foreach (var rawTag in tags)
            {
                var trimmed = rawTag?.Trim();
                if (string.IsNullOrWhiteSpace(trimmed))
                {
                    continue;
                }

                if (trimmed.Length > 50)
                {
                    return UpdateTagsResult.Invalid("Each tag must be 50 characters or fewer.");
                }

                if (seen.Add(trimmed))
                {
                    normalized.Add(trimmed);
                }
            }
        }

        product.Tags = normalized;
        await dbContext.SaveChangesAsync(cancellationToken);

        return UpdateTagsResult.Success(CategoryContractMapper.ToAdminProductResponse(product));
    }

    public async Task<UpdatePopupStoreProductIdResult> UpdatePopupStoreProductIdAsync(
        string productId,
        string? popupStoreProductId,
        CancellationToken cancellationToken)
    {
        var product = await dbContext.Products
            .Include(candidate => candidate.Category)
            .Include(candidate => candidate.Mockups)
            .SingleOrDefaultAsync(
                candidate => candidate.PrintifyProductId == productId,
                cancellationToken);
        if (product is null)
        {
            return UpdatePopupStoreProductIdResult.ProductNotFound("Product was not found.");
        }

        product.PopupStoreProductId = string.IsNullOrWhiteSpace(popupStoreProductId) ? null : popupStoreProductId.Trim();
        await dbContext.SaveChangesAsync(cancellationToken);

        return UpdatePopupStoreProductIdResult.Success(CategoryContractMapper.ToAdminProductResponse(product));
    }
}
