using System.Text;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using PodStorefront.Api.Auth;
using PodStorefront.Api.Catalog;
using PodStorefront.Api.Contracts;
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

        protectedAdmin.MapGet("/categories", async (
            CategoryService categoryService,
            CancellationToken cancellationToken) =>
        {
            var categories = await categoryService.ListAsync(cancellationToken);
            return TypedResults.Ok(categories);
        })
        .WithName("ListCategories")
        .WithSummary("Lists all product categories")
        .Produces<IReadOnlyList<CategoryResponse>>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden);

        protectedAdmin.MapPost("/categories", async Task<Results<Created<CategoryResponse>, BadRequest<ProblemDetails>, Conflict<ProblemDetails>>> (
            [FromBody] CreateCategoryRequest request,
            CategoryService categoryService,
            CancellationToken cancellationToken) =>
        {
            var result = await categoryService.CreateAsync(request.Name, request.IsActive ?? true, cancellationToken);
            return result.Status switch
            {
                CategoryMutationStatus.Success => TypedResults.Created(
                    $"/api/admin/categories/{result.Category!.Id}",
                    result.Category),
                CategoryMutationStatus.Duplicate => TypedResults.Conflict(
                    CreateProblem(StatusCodes.Status409Conflict, "Category already exists", result.Error!)),
                _ => TypedResults.BadRequest(
                    CreateProblem(StatusCodes.Status400BadRequest, "Invalid category", result.Error!))
            };
        })
        .WithName("CreateCategory")
        .WithSummary("Creates a product category with the requested active status")
        .Produces<CategoryResponse>(StatusCodes.Status201Created)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        protectedAdmin.MapPut("/categories/{id:int}", async Task<Results<Ok<CategoryResponse>, NotFound<ProblemDetails>, BadRequest<ProblemDetails>, Conflict<ProblemDetails>>> (
            int id,
            [FromBody] UpdateCategoryRequest request,
            CategoryService categoryService,
            CancellationToken cancellationToken) =>
        {
            var result = await categoryService.UpdateAsync(id, request.Name, request.IsActive, cancellationToken);
            return result.Status switch
            {
                CategoryMutationStatus.Success => TypedResults.Ok(result.Category!),
                CategoryMutationStatus.NotFound => TypedResults.NotFound(
                    CreateProblem(StatusCodes.Status404NotFound, "Category not found", result.Error!)),
                CategoryMutationStatus.Duplicate => TypedResults.Conflict(
                    CreateProblem(StatusCodes.Status409Conflict, "Category already exists", result.Error!)),
                _ => TypedResults.BadRequest(
                    CreateProblem(StatusCodes.Status400BadRequest, "Invalid category", result.Error!))
            };
        })
        .WithName("UpdateCategory")
        .WithSummary("Renames or changes the status of a product category")
        .Produces<CategoryResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
        .Produces<ProblemDetails>(StatusCodes.Status409Conflict);

        protectedAdmin.MapGet("/products", async (
            AdminProductService adminProductService,
            CancellationToken cancellationToken) =>
        {
            var products = await adminProductService.ListProductsAsync(cancellationToken);
            return TypedResults.Ok(products);
        })
        .WithName("ListAdminProducts")
        .WithSummary("Lists all products with their categories")
        .Produces<IReadOnlyList<AdminProductResponse>>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden);

        protectedAdmin.MapPut("/products/{id}/category", async Task<Results<Ok<AdminProductResponse>, NotFound<ProblemDetails>, BadRequest<ProblemDetails>>> (
            string id,
            [FromBody] AssignCategoryRequest request,
            AdminProductService adminProductService,
            CancellationToken cancellationToken) =>
        {
            var result = await adminProductService.AssignCategoryAsync(id, request.CategoryId, cancellationToken);
            return result.Status switch
            {
                AssignCategoryStatus.Success => TypedResults.Ok(result.Product!),
                AssignCategoryStatus.ProductNotFound => TypedResults.NotFound(
                    CreateProblem(StatusCodes.Status404NotFound, "Product not found", result.Error!)),
                AssignCategoryStatus.CategoryNotFound => TypedResults.NotFound(
                    CreateProblem(StatusCodes.Status404NotFound, "Category not found", result.Error!)),
                _ => TypedResults.BadRequest(
                    CreateProblem(StatusCodes.Status400BadRequest, "Invalid category", result.Error!))
            };
        })
        .WithName("AssignProductCategory")
        .WithSummary("Assigns an active category to a product")
        .Produces<AdminProductResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        protectedAdmin.MapPut("/products/{id}/tags", async Task<Results<Ok<AdminProductResponse>, NotFound<ProblemDetails>, BadRequest<ProblemDetails>>> (
            string id,
            [FromBody] UpdateProductTagsRequest request,
            AdminProductService adminProductService,
            CancellationToken cancellationToken) =>
        {
            var result = await adminProductService.UpdateTagsAsync(id, request.Tags, cancellationToken);
            return result.Status switch
            {
                UpdateTagsStatus.Success => TypedResults.Ok(result.Product!),
                UpdateTagsStatus.ProductNotFound => TypedResults.NotFound(
                    CreateProblem(StatusCodes.Status404NotFound, "Product not found", result.Error!)),
                _ => TypedResults.BadRequest(
                    CreateProblem(StatusCodes.Status400BadRequest, "Invalid tags", result.Error!))
            };
        })
        .WithName("UpdateProductTags")
        .WithSummary("Sets tags on a product")
        .Produces<AdminProductResponse>(StatusCodes.Status200OK)
        .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);

        protectedAdmin.MapPut("/products/{id}/popup-store-id", async Task<Results<Ok<AdminProductResponse>, NotFound<ProblemDetails>>> (
            string id,
            [FromBody] UpdatePopupStoreProductIdRequest request,
            AdminProductService adminProductService,
            CancellationToken cancellationToken) =>
        {
            var result = await adminProductService.UpdatePopupStoreProductIdAsync(id, request.PopupStoreProductId, cancellationToken);
            return result.Status switch
            {
                UpdatePopupStoreProductIdStatus.Success => TypedResults.Ok(result.Product!),
                _ => TypedResults.NotFound(
                    CreateProblem(StatusCodes.Status404NotFound, "Product not found", result.Error!))
            };
        })
        .WithName("UpdateProductPopupStoreId")
        .WithSummary("Sets the popup store product ID on a product")
        .Produces<AdminProductResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces<ProblemDetails>(StatusCodes.Status404NotFound);
    }

    private static ProblemDetails CreateProblem(int status, string title, string detail)
    {
        return new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail
        };
    }
}

/// <summary>Admin login credentials.</summary>
public sealed record AdminLoginRequest(
    string Username,
    string Password);

/// <summary>Issued Admin bearer token.</summary>
public sealed record AdminLoginResponse(
    string AccessToken);
