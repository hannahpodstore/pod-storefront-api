using System.Text;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using PodStorefront.Api.Auth;
using PodStorefront.Api.Printify;

namespace PodStorefront.Api.Endpoints;

internal static class AdminEndpoints
{
    public static void MapAdminEndpoints(this WebApplication app)
    {
        var admin = app.MapGroup("/api/admin")
            .WithTags("Admin")
            .AllowAnonymous();

        admin.MapPost("/login", Results<Ok<AdminLoginResponse>, UnauthorizedHttpResult> (
            [FromBody] AdminLoginRequest request,
            AdminTokenService tokenService) =>
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            {
                return TypedResults.Unauthorized();
            }

            var token = tokenService.AuthenticateAndCreateToken(request.Username, request.Password);
            return token is null
                ? TypedResults.Unauthorized()
                : TypedResults.Ok(new AdminLoginResponse(token));
        })
        .WithName("AdminLogin")
        .WithSummary("Authenticates an Admin and returns a bearer token")
        .Produces<AdminLoginResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized);

        var protectedAdmin = app.MapGroup("/api/admin")
            .RequireAuthorization("AdminOnly")
            .WithTags("Admin");

        protectedAdmin.MapPost("/printify/sync", async (
            PrintifySyncService syncService,
            CancellationToken cancellationToken) =>
        {
            var result = await syncService.SyncAsync(cancellationToken);
            return TypedResults.Ok(result);
        })
        .WithName("SyncPrintifyProducts")
        .WithSummary("Synchronizes the configured Printify shop")
        .Produces<PrintifySyncResult>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden);
    }
}

/// <summary>Admin login credentials.</summary>
public sealed record AdminLoginRequest(
    string Username,
    string Password);

/// <summary>Issued Admin bearer token.</summary>
public sealed record AdminLoginResponse(
    string AccessToken);
