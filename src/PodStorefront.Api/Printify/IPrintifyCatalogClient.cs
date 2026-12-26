namespace PodStorefront.Api.Printify;

public interface IPrintifyCatalogClient
{
    Task<IReadOnlyList<PrintifyProduct>> GetProductsAsync(CancellationToken cancellationToken);
}