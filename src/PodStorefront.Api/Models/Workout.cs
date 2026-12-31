using System.ComponentModel.DataAnnotations;

namespace PodStorefront.Api.Models;

public sealed class Exercise
{
    public int Id { get; set; }
    [MaxLength(200)] public required string Name { get; set; }
    public string? Description { get; set; }
    [MaxLength(50)] public string? MuscleGroup { get; set; }
    [MaxLength(50)] public string? Equipment { get; set; }
    [MaxLength(2048)] public string? MediaUrl { get; set; } // pic or video stored locally/over drive
    public string? MediaType { get; set; } // image/video
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class WorkoutPlan
{
    public int Id { get; set; }
    [MaxLength(200)] public required string Name { get; set; }
    public string? Description { get; set; }
    public int? UserId { get; set; }
    public bool IsPublic { get; set; } = true;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public List<WorkoutPlanExercise> Exercises { get; set; } = new();
}

public sealed class WorkoutPlanExercise
{
    public int Id { get; set; }
    public int WorkoutPlanId { get; set; }
    public WorkoutPlan WorkoutPlan { get; set; } = null!;
    public int ExerciseId { get; set; }
    public Exercise Exercise { get; set; } = null!;
    public int Sets { get; set; } = 3;
    public int Reps { get; set; } = 10;
    public int Order { get; set; }
}