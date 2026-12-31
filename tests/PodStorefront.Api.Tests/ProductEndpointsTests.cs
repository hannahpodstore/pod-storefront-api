using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PodStorefront.Api.Data;
using PodStorefront.Api.Models;

namespace PodStorefront.Api.Tests;

public sealed class ProductEndpointsTests
{
    [Fact]
    public async Task ListProducts_ReturnsEnabledVariantPriceRange()
    {
        await using var factory = new TestApiFactory();
        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<StoreDbContext>();
            var category = new Category
            {
                Name = "Other",
                IsActive = true,
                CreatedAtUtc = DateTime.UnixEpoch
            };
            dbContext.Products.Add(new Product
            {
                PrintifyShopId = 42,
                PrintifyProductId = "product-1",
                Title = "Ceramic Mug",
                Description = "<p>Enjoy your drink.</p><script>alert(1)</script>",
                Category = category,
                Tags = ["coffee", "gift"],
                IsActive = true,
                CreatedAtUtc = DateTime.UnixEpoch,
                LastSyncedAtUtc = DateTime.UnixEpoch,
                Variants =
                [
                    new ProductVariant
                    {
                        PrintifyVariantId = "101",
                        Title = "Mug 11oz",
                        PriceInCents = 1500,
                        IsEnabled = true,
                        OptionValuesJson = "{}"
                    },
                    new ProductVariant
                    {
                        PrintifyVariantId = "102",
                        Title = "Mug 15oz",
                        PriceInCents = 2200,
                        IsEnabled = true,
                        OptionValuesJson = "{}"
                    },
                    new ProductVariant
                    {
                        PrintifyVariantId = "103",
                        Title = "Disabled variant",
                        PriceInCents = 400,
                        IsEnabled = false,
                        OptionValuesJson = "{}"
                    }
                ]
            });
            await dbContext.SaveChangesAsync();
        }

        using var client = factory.CreateClient();
        var response = await client.GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var product = Assert.Single(document.RootElement.EnumerateArray());
        Assert.Equal("product-1", product.GetProperty("id").GetString());
        Assert.Equal(1500, product.GetProperty("minPriceInCents").GetInt32());
        Assert.Equal(2200, product.GetProperty("maxPriceInCents").GetInt32());
        Assert.Equal("Other", product.GetProperty("categoryName").GetString());
        Assert.Equal(
            ["coffee", "gift"],
            product.GetProperty("tags").EnumerateArray().Select(tag => tag.GetString()).ToArray());
        Assert.DoesNotContain("<script>", product.GetProperty("description").GetString());
    }

    private sealed class TestApiFactory : WebApplicationFactory<Program>
    {
        private readonly string databaseName = $"podstorefront-tests-{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Postgres"] = "Host=localhost;Database=unused;Username=unused;Password=unused",
                    ["AdminAuth:Username"] = "admin",
                    ["AdminAuth:Password"] = "test-password",
                    ["AdminAuth:SigningKey"] = "test-signing-key-at-least-32-characters-long"
                });
            });
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<StoreDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<StoreDbContext>>();
                services.AddDbContext<StoreDbContext>(options => options.UseInMemoryDatabase(databaseName));
            });
        }
    }
}
