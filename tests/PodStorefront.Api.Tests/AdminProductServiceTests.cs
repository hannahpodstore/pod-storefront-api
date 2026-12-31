using Microsoft.EntityFrameworkCore;
using PodStorefront.Api.Catalog;
using PodStorefront.Api.Data;
using PodStorefront.Api.Models;

namespace PodStorefront.Api.Tests;

public sealed class AdminProductServiceTests
{
    [Fact]
    public async Task ListProductsAsync_ReturnsAllProductsWithCategoryAndDefaultThumbnail()
    {
        await using var dbContext = CreateDbContext();
        await SeedCatalogAsync(dbContext);
        var service = new AdminProductService(dbContext);

        var products = await service.ListProductsAsync(CancellationToken.None);

        Assert.Equal(2, products.Count);
        var hat = Assert.Single(products, product => product.Id == "product-2");
        Assert.Equal("Hidden Hat", hat.Title);
        Assert.False(hat.IsActive);
        Assert.Null(hat.ThumbnailUrl);
        Assert.Equal("Apparel", hat.CategoryName);
        Assert.True(hat.CategoryIsActive);

        var mug = Assert.Single(products, product => product.Id == "product-1");
        Assert.Equal("Curated Mug", mug.Title);
        Assert.True(mug.IsActive);
        Assert.Equal("https://images.example.test/default.jpg", mug.ThumbnailUrl);
        Assert.Equal("Other", mug.CategoryName);
        Assert.True(mug.CategoryIsActive);
    }

    [Fact]
    public async Task AssignCategoryAsync_AssignsActiveCategoryAndReturnsUpdatedProduct()
    {
        await using var dbContext = CreateDbContext();
        var (_, apparel, _) = await SeedCatalogAsync(dbContext);
        var service = new AdminProductService(dbContext);

        var result = await service.AssignCategoryAsync("product-1", apparel.Id, CancellationToken.None);

        Assert.Equal(AssignCategoryStatus.Success, result.Status);
        Assert.NotNull(result.Product);
        Assert.Equal(apparel.Id, result.Product.CategoryId);
        Assert.Equal("Apparel", result.Product.CategoryName);
        Assert.True(result.Product.CategoryIsActive);
        var saved = await dbContext.Products.AsNoTracking().SingleAsync(product => product.PrintifyProductId == "product-1");
        Assert.Equal(apparel.Id, saved.CategoryId);
    }

    [Fact]
    public async Task AssignCategoryAsync_RejectsInactiveCategory()
    {
        await using var dbContext = CreateDbContext();
        var (other, _, archived) = await SeedCatalogAsync(dbContext);
        var service = new AdminProductService(dbContext);

        var result = await service.AssignCategoryAsync("product-1", archived.Id, CancellationToken.None);

        Assert.Equal(AssignCategoryStatus.CategoryInactive, result.Status);
        Assert.Equal("Inactive categories cannot be assigned to products.", result.Error);
        var saved = await dbContext.Products.AsNoTracking().SingleAsync(product => product.PrintifyProductId == "product-1");
        Assert.Equal(other.Id, saved.CategoryId);
    }

    [Fact]
    public async Task AssignCategoryAsync_ReturnsNotFoundForUnknownProductOrCategory()
    {
        await using var dbContext = CreateDbContext();
        var (_, apparel, _) = await SeedCatalogAsync(dbContext);
        var service = new AdminProductService(dbContext);

        var missingProduct = await service.AssignCategoryAsync("missing-product", apparel.Id, CancellationToken.None);
        var missingCategory = await service.AssignCategoryAsync("product-1", 9999, CancellationToken.None);

        Assert.Equal(AssignCategoryStatus.ProductNotFound, missingProduct.Status);
        Assert.Equal(AssignCategoryStatus.CategoryNotFound, missingCategory.Status);
    }

    [Fact]
    public async Task AssignCategoryAsync_AllowsMovingProductOutOfInactiveCategory()
    {
        await using var dbContext = CreateDbContext();
        var (_, apparel, archived) = await SeedCatalogAsync(dbContext);
        var product = await dbContext.Products.SingleAsync(candidate => candidate.PrintifyProductId == "product-1");
        product.CategoryId = archived.Id;
        await dbContext.SaveChangesAsync();
        var service = new AdminProductService(dbContext);

        var result = await service.AssignCategoryAsync("product-1", apparel.Id, CancellationToken.None);

        Assert.Equal(AssignCategoryStatus.Success, result.Status);
        Assert.Equal("Apparel", result.Product!.CategoryName);
    }

    [Fact]
    public async Task UpdateTagsAsync_TrimsDeduplicatesAndSavesTags()
    {
        await using var dbContext = CreateDbContext();
        await SeedCatalogAsync(dbContext);
        var service = new AdminProductService(dbContext);

        var result = await service.UpdateTagsAsync(
            "product-1",
            ["  coffee ", "", "Gifts", "COFFEE", "mug"],
            CancellationToken.None);

        Assert.Equal(UpdateTagsStatus.Success, result.Status);
        Assert.NotNull(result.Product);
        Assert.Equal(["coffee", "Gifts", "mug"], result.Product.Tags);

        var saved = await dbContext.Products.AsNoTracking().SingleAsync(product => product.PrintifyProductId == "product-1");
        Assert.Equal(["coffee", "Gifts", "mug"], saved.Tags);
    }

    [Fact]
    public async Task UpdateTagsAsync_RejectsTagLongerThan50Characters()
    {
        await using var dbContext = CreateDbContext();
        await SeedCatalogAsync(dbContext);
        var service = new AdminProductService(dbContext);

        var result = await service.UpdateTagsAsync(
            "product-1",
            [new string('a', 51)],
            CancellationToken.None);

        Assert.Equal(UpdateTagsStatus.Invalid, result.Status);
        Assert.Equal("Each tag must be 50 characters or fewer.", result.Error);
    }

    [Fact]
    public async Task UpdateTagsAsync_ReturnsNotFoundForUnknownProduct()
    {
        await using var dbContext = CreateDbContext();
        await SeedCatalogAsync(dbContext);
        var service = new AdminProductService(dbContext);

        var result = await service.UpdateTagsAsync("missing-product", ["gifts"], CancellationToken.None);

        Assert.Equal(UpdateTagsStatus.ProductNotFound, result.Status);
    }

    private static async Task<(Category Other, Category Apparel, Category Archived)> SeedCatalogAsync(StoreDbContext dbContext)
    {
        var other = new Category { Name = "Other", IsActive = true, CreatedAtUtc = DateTime.UnixEpoch };
        var apparel = new Category { Name = "Apparel", IsActive = true, CreatedAtUtc = DateTime.UnixEpoch };
        var archived = new Category { Name = "Archived", IsActive = false, CreatedAtUtc = DateTime.UnixEpoch };
        dbContext.Categories.AddRange(other, apparel, archived);
        dbContext.Products.AddRange(
            new Product
            {
                PrintifyShopId = 42,
                PrintifyProductId = "product-1",
                Title = "Mug",
                TitleOverride = "Curated Mug",
                Category = other,
                IsActive = true,
                CreatedAtUtc = DateTime.UnixEpoch,
                LastSyncedAtUtc = DateTime.UnixEpoch,
                Mockups =
                [
                    new ProductMockup
                    {
                        PrintifyMockupId = "mock-1",
                        SourceUrl = "https://images.example.test/regular.jpg",
                        VariantIdsJson = "[]"
                    },
                    new ProductMockup
                    {
                        PrintifyMockupId = "mock-2",
                        SourceUrl = "https://images.example.test/default.jpg",
                        IsDefault = true,
                        VariantIdsJson = "[]"
                    }
                ]
            },
            new Product
            {
                PrintifyShopId = 42,
                PrintifyProductId = "product-2",
                Title = "Hidden Hat",
                Category = apparel,
                IsActive = false,
                CreatedAtUtc = DateTime.UnixEpoch,
                LastSyncedAtUtc = DateTime.UnixEpoch
            });
        await dbContext.SaveChangesAsync();
        return (other, apparel, archived);
    }

    private static StoreDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<StoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new StoreDbContext(options);
    }
}
