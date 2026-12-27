using Microsoft.EntityFrameworkCore;
using PodStorefront.Api.Contracts;
using PodStorefront.Api.Data;
using PodStorefront.Api.Models;

namespace PodStorefront.Api.Catalog;

public enum CategoryMutationStatus
{
    Success,
    NotFound,
    Invalid,
    Duplicate
}

public sealed record CategoryMutationResult(
    CategoryMutationStatus Status,
    CategoryResponse? Category = null,
    string? Error = null)
{
    public static CategoryMutationResult Success(Category category)
    {
        return new CategoryMutationResult(CategoryMutationStatus.Success, CategoryContractMapper.ToResponse(category));
    }

    public static CategoryMutationResult NotFound(string error)
    {
        return new CategoryMutationResult(CategoryMutationStatus.NotFound, Error: error);
    }

    public static CategoryMutationResult Invalid(string error)
    {
        return new CategoryMutationResult(CategoryMutationStatus.Invalid, Error: error);
    }

    public static CategoryMutationResult Duplicate(string error)
    {
        return new CategoryMutationResult(CategoryMutationStatus.Duplicate, Error: error);
    }
}

public sealed class CategoryService(StoreDbContext dbContext, TimeProvider timeProvider)
{
    public const string DefaultCategoryName = "Other";
    public const int MaxNameLength = 100;

    public async Task<IReadOnlyList<CategoryResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var categories = await dbContext.Categories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .ToListAsync(cancellationToken);

        return categories.Select(CategoryContractMapper.ToResponse).ToArray();
    }

    public async Task<CategoryMutationResult> CreateAsync(
        string? name,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var (normalized, error) = ValidateName(name);
        if (error is not null)
        {
            return CategoryMutationResult.Invalid(error);
        }

        if (await NameExistsAsync(normalized!, excludeId: null, cancellationToken))
        {
            return CategoryMutationResult.Duplicate("A category with this name already exists.");
        }

        var category = new Category
        {
            Name = normalized!,
            IsActive = isActive,
            CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime
        };
        dbContext.Categories.Add(category);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CategoryMutationResult.Success(category);
    }

    public async Task<CategoryMutationResult> UpdateAsync(
        int id,
        string? name,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var category = await dbContext.Categories
            .SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
        if (category is null)
        {
            return CategoryMutationResult.NotFound("Category was not found.");
        }

        var (normalized, error) = ValidateName(name);
        if (error is not null)
        {
            return CategoryMutationResult.Invalid(error);
        }

        if (IsDefaultCategory(category))
        {
            if (!string.Equals(normalized, DefaultCategoryName, StringComparison.Ordinal))
            {
                return CategoryMutationResult.Invalid("The default category cannot be renamed.");
            }

            if (!isActive)
            {
                return CategoryMutationResult.Invalid("The default category cannot be deactivated.");
            }

            return CategoryMutationResult.Success(category);
        }

        if (await NameExistsAsync(normalized!, excludeId: id, cancellationToken))
        {
            return CategoryMutationResult.Duplicate("A category with this name already exists.");
        }

        category.Name = normalized!;
        category.IsActive = isActive;
        await dbContext.SaveChangesAsync(cancellationToken);

        return CategoryMutationResult.Success(category);
    }

    public async Task<int> GetOrCreateDefaultCategoryIdAsync(CancellationToken cancellationToken)
    {
        var existing = await dbContext.Categories
            .SingleOrDefaultAsync(
                category => category.Name.ToLower() == DefaultCategoryName.ToLower(),
                cancellationToken);
        if (existing is not null)
        {
            return existing.Id;
        }

        var category = new Category
        {
            Name = DefaultCategoryName,
            IsActive = true,
            CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime
        };
        dbContext.Categories.Add(category);
        await dbContext.SaveChangesAsync(cancellationToken);

        return category.Id;
    }

    private static bool IsDefaultCategory(Category category)
    {
        return string.Equals(category.Name, DefaultCategoryName, StringComparison.OrdinalIgnoreCase);
    }

    private async Task<bool> NameExistsAsync(string name, int? excludeId, CancellationToken cancellationToken)
    {
        var lowered = name.ToLower();
        return await dbContext.Categories.AnyAsync(
            category => category.Name.ToLower() == lowered && (excludeId == null || category.Id != excludeId),
            cancellationToken);
    }

    private static (string? Name, string? Error) ValidateName(string? name)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return (null, "Category name is required.");
        }

        if (trimmed.Length > MaxNameLength)
        {
            return (null, $"Category name must be {MaxNameLength} characters or fewer.");
        }

        return (trimmed, null);
    }
}
