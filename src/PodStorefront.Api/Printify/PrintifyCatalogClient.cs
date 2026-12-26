using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace PodStorefront.Api.Printify;

public sealed class PrintifyCatalogClient(
    HttpClient httpClient,
    IOptions<PrintifyOptions> options) : IPrintifyCatalogClient
{
    public async Task<IReadOnlyList<PrintifyProduct>> GetProductsAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (settings.ShopId <= 0)
        {
            throw new InvalidOperationException("Configure Printify:ShopId before syncing products.");
        }

        if (string.IsNullOrWhiteSpace(settings.AccessToken))
        {
            throw new InvalidOperationException("Configure Printify:AccessToken before syncing products.");
        }

        var products = new List<PrintifyProduct>();
        var lastPage = 1;

        for (var page = 1; page <= lastPage; page++)
        {
            var result = await GetAsync<PrintifyProductsPage>(
                $"shops/{settings.ShopId}/products.json?limit=50&page={page}",
                settings.AccessToken,
                cancellationToken);

            if (result.CurrentPage != 0 && result.CurrentPage != page)
            {
                throw new InvalidDataException("Printify returned an unexpected product page number.");
            }

            products.AddRange(result.Data);
            lastPage = Math.Max(page, result.LastPage);
        }

        foreach (var product in products)
        {
            if (string.IsNullOrWhiteSpace(product.Id))
            {
                throw new InvalidDataException("Printify returned a product without an ID.");
            }

            if (product.Images.Count == 0 || product.Images.Any(image => string.IsNullOrWhiteSpace(image.SourceUrl)))
            {
                var detail = await GetAsync<PrintifyProduct>(
                    $"shops/{settings.ShopId}/products/{Uri.EscapeDataString(product.Id)}.json",
                    settings.AccessToken,
                    cancellationToken);
                product.Images = detail.Images;
            }
        }

        if (products.Select(product => product.Id).Distinct(StringComparer.Ordinal).Count() != products.Count)
        {
            throw new InvalidDataException("Printify returned duplicate product IDs during the sync.");
        }

        return products;
    }

    private async Task<T> GetAsync<T>(string relativeUri, string accessToken, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, relativeUri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken)
            ?? throw new InvalidDataException("Printify returned an empty response body.");
    }
}