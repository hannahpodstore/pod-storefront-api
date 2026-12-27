using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PodStorefront.Api.Catalog;
using PodStorefront.Api.Data;
using PodStorefront.Api.Models;
using PodStorefront.Api.Printify;

namespace PodStorefront.Api.Tests;

public sealed class PrintifySyncServiceTests
{
    [Fact]
    public async Task SyncAsync_UpsertsProductAndVariants_AndDeactivatesMissingProducts()
    {
        await using var dbContext = CreateDbContext();
        var apparel = new Category
        {
            Name = "Apparel",
            IsActive = true,
            CreatedAtUtc = DateTime.UnixEpoch
        };
        dbContext.Categories.Add(apparel);
        dbContext.Products.AddRange(
            new Product
            {
                PrintifyShopId = 42,
                PrintifyProductId = "product-1",
                Title = "Old title",
                Description = "Old description",
                TitleOverride = "Curated title",
                DescriptionOverride = "Curated description",
                Category = apparel,
                IsActive = true,
                CreatedAtUtc = DateTime.UnixEpoch,
                LastSyncedAtUtc = DateTime.UnixEpoch,
                Variants =
                [
                    new ProductVariant
                    {
                        PrintifyVariantId = "101",
                        Title = "Old variant",
                        PriceInCents = 1000,
                        IsEnabled = false,
                        OptionValuesJson = "{}"
                    },
                    new ProductVariant
                    {
                        PrintifyVariantId = "999",
                        Title = "Removed variant",
                        PriceInCents = 1000,
                        IsEnabled = true,
                        OptionValuesJson = "{}"
                    }
                ],
                Mockups =
                [
                    new ProductMockup
                    {
                        PrintifyMockupId = "mock-1",
                        SourceUrl = "https://images.example.test/old.jpg",
                        VariantIdsJson = "[]"
                    }
                ]
            },
            new Product
            {
                PrintifyShopId = 42,
                PrintifyProductId = "product-2",
                Title = "No longer present",
                Category = apparel,
                IsActive = true,
                CreatedAtUtc = DateTime.UnixEpoch,
                LastSyncedAtUtc = DateTime.UnixEpoch
            });
        await dbContext.SaveChangesAsync();

        var catalogClient = new StubPrintifyCatalogClient([CreateRemoteProduct()]);
        var service = CreateService(dbContext, catalogClient);

        var result = await service.SyncAsync(CancellationToken.None);

        Assert.Equal(1, result.ProductsReceived);
        Assert.Equal(1, result.ActiveProducts);
        Assert.Equal(1, result.DeactivatedProducts);

        var products = await dbContext.Products
            .Include(product => product.Variants)
            .Include(product => product.Mockups)
            .OrderBy(product => product.PrintifyProductId)
            .ToListAsync();
        var updated = products[0];

        Assert.Equal(2, products.Count);
        Assert.Equal("New title", updated.Title);
        Assert.Equal("New description", updated.Description);
        Assert.Equal("Curated title", updated.TitleOverride);
        Assert.Equal("Curated description", updated.DescriptionOverride);
        Assert.Equal(apparel.Id, updated.CategoryId);
        Assert.True(products[1].IsActive is false);
        Assert.Equal(apparel.Id, products[1].CategoryId);
        Assert.Equal(2, updated.Variants.Count);

        var enabledVariant = Assert.Single(updated.Variants, variant => variant.PrintifyVariantId == "101");
        Assert.Equal(2500, enabledVariant.PriceInCents);
        Assert.True(enabledVariant.IsEnabled);
        Assert.Equal("Red", JsonDocument.Parse(enabledVariant.OptionValuesJson).RootElement.GetProperty("Color").GetString());

        var disabledVariant = Assert.Single(updated.Variants, variant => variant.PrintifyVariantId == "102");
        Assert.False(disabledVariant.IsEnabled);
        var mockup = Assert.Single(updated.Mockups);
        Assert.Equal("https://images.example.test/new.jpg", mockup.SourceUrl);
        Assert.Equal("[101,102]", mockup.VariantIdsJson);

        await service.SyncAsync(CancellationToken.None);
        Assert.Equal(2, await dbContext.Products.CountAsync());
        Assert.Equal(2, await dbContext.ProductVariants.CountAsync());
    }

    [Fact]
    public async Task SyncAsync_InsertsNewProduct_WhenStoreIsEmpty()
    {
        await using var dbContext = CreateDbContext();
        var catalogClient = new StubPrintifyCatalogClient([CreateRemoteProduct()]);
        var service = CreateService(dbContext, catalogClient);

        var result = await service.SyncAsync(CancellationToken.None);

        Assert.Equal(1, result.ProductsReceived);
        Assert.Equal(1, result.ActiveProducts);

        var saved = await dbContext.Products
            .Include(product => product.Category)
            .Include(product => product.Variants)
            .Include(product => product.Mockups)
            .SingleAsync();
        Assert.Equal("product-1", saved.PrintifyProductId);
        Assert.Equal("New title", saved.Title);
        Assert.True(saved.IsActive);
        Assert.Equal("Other", saved.Category.Name);
        Assert.Equal(saved.Category.Id, saved.CategoryId);
        Assert.Equal(2, saved.Variants.Count);
        Assert.Single(saved.Mockups);

        await service.SyncAsync(CancellationToken.None);
        Assert.Equal(1, await dbContext.Categories.CountAsync());
        Assert.Equal(1, await dbContext.Products.CountAsync());
    }

    [Fact]
    public async Task SyncAsync_DoesNotDeactivateProductsWhenRemoteFetchFails()
    {
        await using var dbContext = CreateDbContext();
        var other = new Category
        {
            Name = "Other",
            IsActive = true,
            CreatedAtUtc = DateTime.UnixEpoch
        };
        dbContext.Categories.Add(other);
        dbContext.Products.Add(new Product
        {
            PrintifyShopId = 42,
            PrintifyProductId = "product-1",
            Title = "Existing",
            Category = other,
            IsActive = true,
            CreatedAtUtc = DateTime.UnixEpoch,
            LastSyncedAtUtc = DateTime.UnixEpoch
        });
        await dbContext.SaveChangesAsync();

        var catalogClient = new StubPrintifyCatalogClient(null, new InvalidOperationException("Remote request failed."));
        var service = CreateService(dbContext, catalogClient);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SyncAsync(CancellationToken.None));

        var product = await dbContext.Products.SingleAsync();
        Assert.True(product.IsActive);
    }

    private static StoreDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<StoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new StoreDbContext(options);
    }

    private static PrintifySyncService CreateService(
        StoreDbContext dbContext,
        IPrintifyCatalogClient catalogClient)
    {
        var timeProvider = new FixedTimeProvider(DateTimeOffset.Parse("2026-12-24T12:00:00Z"));
        return new PrintifySyncService(
            dbContext,
            catalogClient,
            new CategoryService(dbContext, timeProvider),
            Options.Create(new PrintifyOptions { ShopId = 42 }),
            timeProvider);
    }

    private static PrintifyProduct CreateRemoteProduct()
    {
        return new PrintifyProduct
        {
            Id = "product-1",
            Title = "New title",
            Description = "New description",
            Visible = true,
            Options =
            [
                new PrintifyOption
                {
                    Name = "Color",
                    Values = [new PrintifyOptionValue { Id = 11, Title = "Red" }]
                },
                new PrintifyOption
                {
                    Name = "Size",
                    Values = [new PrintifyOptionValue { Id = 2, Title = "M" }]
                }
            ],
            Variants =
            [
                new PrintifyVariant { Id = 101, Title = "Red / M", Price = 2500, IsEnabled = true, Options = [11, 2] },
                new PrintifyVariant { Id = 102, Title = "Red / L", Price = 2700, IsEnabled = false, Options = [11, 2] }
            ],
            Images =
            [
                new PrintifyMockup
                {
                    MockupId = "mock-1",
                    SourceUrl = "https://images.example.test/new.jpg",
                    VariantIds = [101, 102],
                    Position = "front",
                    IsDefault = true
                }
            ]
        };
    }

    private sealed class StubPrintifyCatalogClient(
        IReadOnlyList<PrintifyProduct>? products,
        Exception? exception = null) : IPrintifyCatalogClient
    {
        public Task<IReadOnlyList<PrintifyProduct>> GetProductsAsync(CancellationToken cancellationToken)
        {
            if (exception is not null)
            {
                return Task.FromException<IReadOnlyList<PrintifyProduct>>(exception);
            }

            return Task.FromResult(products ?? []);
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}