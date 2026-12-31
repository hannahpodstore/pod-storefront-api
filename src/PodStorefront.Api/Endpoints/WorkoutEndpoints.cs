using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using PodStorefront.Api.Data;
using PodStorefront.Api.Models;

namespace PodStorefront.Api.Endpoints;

public static class WorkoutEndpoints
{
    public static IEndpointRouteBuilder MapWorkoutEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/workout");

        group.MapGet("/exercises", async (StoreDbContext db) =>
            await db.Exercises.Where(e => e.IsActive).ToListAsync());

        group.MapGet("/exercises/{id:int}", async Task<Results<Ok<Exercise>, NotFound>> (int id, StoreDbContext db) =>
        {
            var e = await db.Exercises.FindAsync(id);
            return e is null ? TypedResults.NotFound() : TypedResults.Ok(e);
        });

        group.MapPost("/exercises", async (Exercise input, StoreDbContext db) =>
        {
            db.Exercises.Add(input);
            await db.SaveChangesAsync();
            return Results.Created($"/api/workout/exercises/{input.Id}", input);
        });

        group.MapGet("/plans", async (StoreDbContext db) =>
            await db.WorkoutPlans.Include(p => p.Exercises).ThenInclude(e => e.Exercise).ToListAsync());

        group.MapGet("/plans/{id:int}", async Task<Results<Ok<WorkoutPlan>, NotFound>> (int id, StoreDbContext db) =>
        {
            var p = await db.WorkoutPlans.Include(x => x.Exercises).ThenInclude(e => e.Exercise).FirstOrDefaultAsync(x => x.Id == id);
            return p is null ? TypedResults.NotFound() : TypedResults.Ok(p);
        });

        group.MapPost("/plans", async (WorkoutPlan input, StoreDbContext db) =>
        {
            db.WorkoutPlans.Add(input);
            await db.SaveChangesAsync();
            return Results.Created($"/api/workout/plans/{input.Id}", input);
        });

        return app;
    }
}