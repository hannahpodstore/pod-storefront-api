using Microsoft.EntityFrameworkCore;
using PodStorefront.Api.Catalog;
using PodStorefront.Api.Data;
using PodStorefront.Api.Models;

namespace PodStorefront.Api.Tests;

public sealed class CategoryServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task CreateAsync_TrimsNameAndCreatesActiveCategory()
    {
        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var result = await service.CreateAsync("  Apparel  ", isActive: true, CancellationToken.None);

        Assert.Equal(CategoryMutationStatus.Success, result.Status);
        Assert.NotNull(result.Category);
        Assert.Equal("Apparel", result.Category.Name);
        Assert.True(result.Category.IsActive);
        var saved = await dbContext.Categories.SingleAsync();
        Assert.Equal("Apparel", saved.Name);
        Assert.True(saved.IsActive);
        Assert.Equal(Now.UtcDateTime, saved.CreatedAtUtc);
    }

    [Fact]
    public async Task CreateAsync_CreatesInactiveCategoryWhenRequested()
    {
        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var result = await service.CreateAsync("  Archived  ", isActive: false, CancellationToken.None);

        Assert.Equal(CategoryMutationStatus.Success, result.Status);
        Assert.NotNull(result.Category);
        Assert.Equal("Archived", result.Category.Name);
        Assert.False(result.Category.IsActive);
        var saved = await dbContext.Categories.SingleAsync();
        Assert.Equal("Archived", saved.Name);
        Assert.False(saved.IsActive);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_RejectsMissingName(string? name)
    {
        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var result = await service.CreateAsync(name, isActive: true, CancellationToken.None);

        Assert.Equal(CategoryMutationStatus.Invalid, result.Status);
        Assert.Equal("Category name is required.", result.Error);
        Assert.Empty(dbContext.Categories);
    }

    [Fact]
    public async Task CreateAsync_RejectsNameLongerThanMaxLength()
    {
        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var result = await service.CreateAsync(new string('a', CategoryService.MaxNameLength + 1), isActive: true, CancellationToken.None);

        Assert.Equal(CategoryMutationStatus.Invalid, result.Status);
        Assert.Equal("Category name must be 100 characters or fewer.", result.Error);
        Assert.Empty(dbContext.Categories);
    }

    [Fact]
    public async Task CreateAsync_RejectsDuplicateNamesCaseInsensitively()
    {
        await using var dbContext = CreateDbContext();
        dbContext.Categories.Add(new Category
        {
            Name = "Other",
            IsActive = true,
            CreatedAtUtc = DateTime.UnixEpoch
        });
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext);

        var result = await service.CreateAsync("  other ", isActive: true, CancellationToken.None);

        Assert.Equal(CategoryMutationStatus.Duplicate, result.Status);
        Assert.Single(await dbContext.Categories.ToListAsync());
    }

    [Fact]
    public async Task UpdateAsync_CanRenameAndDeactivateCategory()
    {
        await using var dbContext = CreateDbContext();
        var category = new Category
        {
            Name = "Apparel",
            IsActive = true,
            CreatedAtUtc = DateTime.UnixEpoch
        };
        dbContext.Categories.Add(category);
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext);

        var result = await service.UpdateAsync(category.Id, "  Clothing  ", isActive: false, CancellationToken.None);

        Assert.Equal(CategoryMutationStatus.Success, result.Status);
        Assert.Equal("Clothing", result.Category!.Name);
        Assert.False(result.Category.IsActive);
        var saved = await dbContext.Categories.AsNoTracking().SingleAsync();
        Assert.Equal("Clothing", saved.Name);
        Assert.False(saved.IsActive);
    }

    [Fact]
    public async Task UpdateAsync_RejectsDuplicateNameOnRename()
    {
        await using var dbContext = CreateDbContext();
        var mugs = new Category { Name = "Mugs", IsActive = true, CreatedAtUtc = DateTime.UnixEpoch };
        var apparel = new Category { Name = "Apparel", IsActive = true, CreatedAtUtc = DateTime.UnixEpoch };
        dbContext.Categories.AddRange(mugs, apparel);
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext);

        var result = await service.UpdateAsync(apparel.Id, " mugs ", isActive: true, CancellationToken.None);

        Assert.Equal(CategoryMutationStatus.Duplicate, result.Status);
        Assert.Equal("Apparel", (await dbContext.Categories.AsNoTracking().SingleAsync(c => c.Id == apparel.Id)).Name);
    }

    [Fact]
    public async Task UpdateAsync_ProtectsDefaultCategoryFromRenameAndDeactivation()
    {
        await using var dbContext = CreateDbContext();
        var other = new Category
        {
            Name = CategoryService.DefaultCategoryName,
            IsActive = true,
            CreatedAtUtc = DateTime.UnixEpoch
        };
        dbContext.Categories.Add(other);
        await dbContext.SaveChangesAsync();
        var service = CreateService(dbContext);

        var renameResult = await service.UpdateAsync(other.Id, "Misc", isActive: true, CancellationToken.None);
        var deactivateResult = await service.UpdateAsync(other.Id, "Other", isActive: false, CancellationToken.None);
        var unchangedResult = await service.UpdateAsync(other.Id, "Other", isActive: true, CancellationToken.None);

        Assert.Equal(CategoryMutationStatus.Invalid, renameResult.Status);
        Assert.Equal("The default category cannot be renamed.", renameResult.Error);
        Assert.Equal(CategoryMutationStatus.Invalid, deactivateResult.Status);
        Assert.Equal("The default category cannot be deactivated.", deactivateResult.Error);
        Assert.Equal(CategoryMutationStatus.Success, unchangedResult.Status);
        var saved = await dbContext.Categories.AsNoTracking().SingleAsync();
        Assert.Equal("Other", saved.Name);
        Assert.True(saved.IsActive);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsNotFoundForMissingCategory()
    {
        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var result = await service.UpdateAsync(999, "Apparel", isActive: true, CancellationToken.None);

        Assert.Equal(CategoryMutationStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task GetOrCreateDefaultCategoryIdAsync_CreatesOtherOnce()
    {
        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var firstId = await service.GetOrCreateDefaultCategoryIdAsync(CancellationToken.None);
        var secondId = await service.GetOrCreateDefaultCategoryIdAsync(CancellationToken.None);

        Assert.Equal(firstId, secondId);
        var category = await dbContext.Categories.SingleAsync();
        Assert.Equal("Other", category.Name);
        Assert.True(category.IsActive);
        Assert.Equal(firstId, category.Id);
    }

    private static CategoryService CreateService(StoreDbContext dbContext)
    {
        return new CategoryService(dbContext, new FixedTimeProvider(Now));
    }

    private static StoreDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<StoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new StoreDbContext(options);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
