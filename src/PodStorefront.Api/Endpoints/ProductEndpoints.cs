using Ganss.Xss;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using PodStorefront.Api.Contracts;
using PodStorefront.Api.Data;

namespace PodStorefront.Api.Endpoints;

internal static class ProductEndpoints
{
    public static void MapProductEndpoints(this WebApplication app)
    {
        var products = app.MapGroup("/api/products")
            .WithTags("Products")
            .AllowAnonymous();

        products.MapGet("/", async (
            StoreDbContext dbContext,
            HtmlSanitizer sanitizer,
            CancellationToken cancellationToken) =>
        {
            var activeProducts = await dbContext.Products
                .AsNoTracking()
                .Include(product => product.Category)
                .Include(product => product.Mockups)
                .Include(product => product.Variants)
                .Where(product => product.IsActive)
                .Where(product => product.Variants.Any(variant => variant.IsEnabled))
                .OrderBy(product => product.Title)
                .ToListAsync(cancellationToken);

            var response = activeProducts.Select(product =>
            {
                var titleOverride = string.IsNullOrWhiteSpace(product.TitleOverride) ? null : product.TitleOverride;
                var descriptionOverride = string.IsNullOrWhiteSpace(product.DescriptionOverride) ? null : product.DescriptionOverride;
                var enabledVariants = product.Variants
                    .Where(variant => variant.IsEnabled)
                    .ToArray();

                return new ProductListResponse(
                    product.PrintifyProductId,
                    product.PopupStoreProductId,
                    titleOverride ?? product.Title,
                    ProductContractMapper.SanitizeDescription(sanitizer, descriptionOverride ?? product.Description),
                    titleOverride,
                    string.IsNullOrWhiteSpace(descriptionOverride)
                        ? null
                        : ProductContractMapper.SanitizeDescription(sanitizer, descriptionOverride),
                    product.CategoryId,
                    product.Category.Name,
                    product.Tags.ToArray(),
                    enabledVariants.Min(variant => variant.PriceInCents),
                    enabledVariants.Max(variant => variant.PriceInCents),
                    product.Mockups
                        .OrderByDescending(mockup => mockup.IsDefault)
                        .Select(mockup => MapMockup(mockup))
                        .ToArray());
            }).ToArray();

            return TypedResults.Ok(response);
        })
        .WithName("ListProducts")
        .WithSummary("Lists active products")
        .Produces<ProductListResponse[]>(StatusCodes.Status200OK);

        products.MapGet("/{id}", async Task<Results<Ok<ProductDetailResponse>, NotFound>> (
            string id,
            StoreDbContext dbContext,
            HtmlSanitizer sanitizer,
            CancellationToken cancellationToken) =>
        {
            var product = await dbContext.Products
                .AsNoTracking()
                .Include(candidate => candidate.Category)
                .Include(candidate => candidate.Mockups)
                .Include(candidate => candidate.Variants)
                .SingleOrDefaultAsync(candidate =>
                    candidate.PrintifyProductId == id && candidate.IsActive,
                    cancellationToken);

            if (product is null)
            {
                return TypedResults.NotFound();
            }

            var enabledVariants = product.Variants
                .Where(variant => variant.IsEnabled)
                .ToArray();

            if (enabledVariants.Length == 0)
            {
                return TypedResults.NotFound();
            }

            var titleOverride = string.IsNullOrWhiteSpace(product.TitleOverride) ? null : product.TitleOverride;
            var descriptionOverride = string.IsNullOrWhiteSpace(product.DescriptionOverride) ? null : product.DescriptionOverride;

            var response = new ProductDetailResponse(
                product.PrintifyProductId,
                product.PopupStoreProductId,
                titleOverride ?? product.Title,
                ProductContractMapper.SanitizeDescription(sanitizer, descriptionOverride ?? product.Description),
                titleOverride,
                string.IsNullOrWhiteSpace(descriptionOverride)
                    ? null
                    : ProductContractMapper.SanitizeDescription(sanitizer, descriptionOverride),
                product.CategoryId,
                product.Category.Name,
                product.Tags.ToArray(),
                enabledVariants
                    .Select(variant => new ProductVariantResponse(
                        variant.PrintifyVariantId,
                        variant.Title,
                        variant.PriceInCents,
                        ProductContractMapper.ParseOptions(variant.OptionValuesJson)))
                    .ToArray(),
                product.Mockups
                    .OrderByDescending(mockup => mockup.IsDefault)
                    .Select(MapMockup)
                    .ToArray());

            return TypedResults.Ok(response);
        })
        .WithName("GetProduct")
        .WithSummary("Gets an active product")
        .Produces<ProductDetailResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound);
    }

    private static ProductMockupResponse MapMockup(Models.ProductMockup mockup)
    {
        return new ProductMockupResponse(
            mockup.PrintifyMockupId,
            mockup.SourceUrl,
            mockup.Position,
            mockup.IsDefault,
            ProductContractMapper.ParseVariantIds(mockup.VariantIdsJson));
    }
}
