using Microsoft.AspNetCore.Http.HttpResults;
using PodStorefront.Api.Printify;

namespace PodStorefront.Api.Endpoints;

internal static class PrintifyWebhookEndpoints
{
    public static void MapPrintifyWebhookEndpoints(this WebApplication app)
    {
        app.MapPost("/api/webhooks/printify", async Task<Results<Ok, UnauthorizedHttpResult, BadRequest>> (
            HttpRequest request,
            PrintifyWebhookSignatureValidator signatureValidator,
            PrintifySyncService syncService,
            CancellationToken cancellationToken) =>
        {
            request.EnableBuffering();
            using var memory = new MemoryStream();
            await request.Body.CopyToAsync(memory, cancellationToken);
            var payload = memory.ToArray();

            if (!signatureValidator.IsValid(payload, request.Headers["X-Pfy-Signature"].SingleOrDefault()))
            {
                return TypedResults.Unauthorized();
            }

            await syncService.SyncAsync(cancellationToken);
            return TypedResults.Ok();
        })
        .AllowAnonymous()
        .WithTags("Webhooks")
        .WithName("ReceivePrintifyWebhook")
        .WithSummary("Receives and validates Printify product webhooks")
        .Produces(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status400BadRequest);
    }
}
