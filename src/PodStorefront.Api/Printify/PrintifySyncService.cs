using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PodStorefront.Api.Catalog;
using PodStorefront.Api.Data;
using PodStorefront.Api.Models;

namespace PodStorefront.Api.Printify;

public sealed class PrintifySyncService(
    StoreDbContext dbContext,
    IPrintifyCatalogClient catalogClient,
    CategoryService categoryService,
    IOptions<PrintifyOptions> options,
    TimeProvider timeProvider)
{
    public async Task<PrintifySyncResult> SyncAsync(CancellationToken cancellationToken)
    {
        var shopId = options.Value.ShopId;
        if (shopId <= 0)
        {
            throw new InvalidOperationException("Configure Printify:ShopId before syncing products.");
        }

        var remoteProducts = await catalogClient.GetProductsAsync(cancellationToken);
        var syncedAt = timeProvider.GetUtcNow().UtcDateTime;
        var products = await dbContext.Products
            .Include(product => product.Variants)
            .Include(product => product.Mockups)
            .Where(product => product.PrintifyShopId == shopId)
            .ToListAsync(cancellationToken);
        var productsByPrintifyId = products.ToDictionary(product => product.PrintifyProductId, StringComparer.Ordinal);
        var receivedIds = new HashSet<string>(StringComparer.Ordinal);
        int? defaultCategoryId = null;

        foreach (var remote in remoteProducts)
        {
            receivedIds.Add(remote.Id);
            if (!productsByPrintifyId.TryGetValue(remote.Id, out var product))
            {
                defaultCategoryId ??= await categoryService.GetOrCreateDefaultCategoryIdAsync(cancellationToken);
                product = new Product
                {
                    PrintifyShopId = shopId,
                    PrintifyProductId = remote.Id,
                    Title = remote.Title,
                    CategoryId = defaultCategoryId.Value,
                    CreatedAtUtc = syncedAt
                };
                products.Add(product);
                dbContext.Products.Add(product);
                productsByPrintifyId.Add(remote.Id, product);
            }

            product.Title = remote.Title;
            product.Description = remote.Description;
            product.IsActive = remote.Visible;
            product.LastSyncedAtUtc = syncedAt;
            UpsertVariants(product, remote);
            UpsertMockups(product, remote);
        }

        var deactivatedCount = 0;
        foreach (var product in products.Where(product => !receivedIds.Contains(product.PrintifyProductId)))
        {
            if (product.IsActive)
            {
                deactivatedCount++;
            }

            product.IsActive = false;
            product.LastSyncedAtUtc = syncedAt;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new PrintifySyncResult(
            remoteProducts.Count,
            products.Count(product => product.PrintifyShopId == shopId && product.IsActive),
            deactivatedCount,
            timeProvider.GetUtcNow());
    }

    private void UpsertVariants(Product product, PrintifyProduct remote)
    {
        var variantsByPrintifyId = product.Variants.ToDictionary(variant => variant.PrintifyVariantId, StringComparer.Ordinal);
        var receivedIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var remoteVariant in remote.Variants)
        {
            var printifyVariantId = remoteVariant.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            receivedIds.Add(printifyVariantId);
            if (!variantsByPrintifyId.TryGetValue(printifyVariantId, out var variant))
            {
                variant = new ProductVariant
                {
                    PrintifyVariantId = printifyVariantId,
                    Title = remoteVariant.Title,
                    OptionValuesJson = "{}"
                };
                product.Variants.Add(variant);
                variantsByPrintifyId.Add(printifyVariantId, variant);
            }

            variant.Title = remoteVariant.Title;
            variant.PriceInCents = remoteVariant.Price;
            variant.IsEnabled = remoteVariant.IsEnabled;
            variant.OptionValuesJson = JsonSerializer.Serialize(MapOptionValues(remote, remoteVariant));
        }

        foreach (var staleVariant in product.Variants
                     .Where(variant => !receivedIds.Contains(variant.PrintifyVariantId))
                     .ToArray())
        {
            product.Variants.Remove(staleVariant);
            dbContext.ProductVariants.Remove(staleVariant);
        }
    }

    private void UpsertMockups(Product product, PrintifyProduct remote)
    {
        var mockupsByPrintifyId = product.Mockups.ToDictionary(mockup => mockup.PrintifyMockupId, StringComparer.Ordinal);
        var receivedIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var remoteMockup in remote.Images.Where(image =>
                     !string.IsNullOrWhiteSpace(image.MockupId) &&
                     Uri.TryCreate(image.SourceUrl, UriKind.Absolute, out var uri) &&
                     (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)))
        {
            receivedIds.Add(remoteMockup.MockupId);
            if (!mockupsByPrintifyId.TryGetValue(remoteMockup.MockupId, out var mockup))
            {
                mockup = new ProductMockup
                {
                    PrintifyMockupId = remoteMockup.MockupId,
                    SourceUrl = remoteMockup.SourceUrl!,
                    VariantIdsJson = "[]"
                };
                product.Mockups.Add(mockup);
                mockupsByPrintifyId.Add(remoteMockup.MockupId, mockup);
            }

            mockup.SourceUrl = remoteMockup.SourceUrl!;
            mockup.Position = remoteMockup.Position;
            mockup.IsDefault = remoteMockup.IsDefault;
            mockup.VariantIdsJson = JsonSerializer.Serialize(remoteMockup.VariantIds);
        }

        foreach (var staleMockup in product.Mockups
                     .Where(mockup => !receivedIds.Contains(mockup.PrintifyMockupId))
                     .ToArray())
        {
            product.Mockups.Remove(staleMockup);
            dbContext.ProductMockups.Remove(staleMockup);
        }
    }

    private static Dictionary<string, string> MapOptionValues(PrintifyProduct product, PrintifyVariant variant)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var optionCount = Math.Min(product.Options.Count, variant.Options.Count);

        for (var index = 0; index < optionCount; index++)
        {
            var option = product.Options[index];
            var valueId = variant.Options[index];
            var value = option.Values.FirstOrDefault(candidate => candidate.Id == valueId);
            values[option.Name] = value?.Title ?? valueId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return values;
    }
}

public sealed record PrintifySyncResult(
    int ProductsReceived,
    int ActiveProducts,
    int DeactivatedProducts,
    DateTimeOffset CompletedAtUtc);