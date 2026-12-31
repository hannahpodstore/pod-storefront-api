using Microsoft.EntityFrameworkCore;
using PodStorefront.Api.Models;

namespace PodStorefront.Api.Data;

public sealed class StoreDbContext(DbContextOptions<StoreDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<ProductMockup> ProductMockups => Set<ProductMockup>();
    public DbSet<Exercise> Exercises => Set<Exercise>();
    public DbSet<WorkoutPlan> WorkoutPlans => Set<WorkoutPlan>();
    public DbSet<WorkoutPlanExercise> WorkoutPlanExercises => Set<WorkoutPlanExercise>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var categories = modelBuilder.Entity<Category>();
        categories.HasKey(category => category.Id);
        categories.Property(category => category.Name).HasMaxLength(100).IsRequired();
        categories.Property(category => category.IsActive).HasDefaultValue(true);
        categories.HasIndex(category => category.Name).IsUnique();

        var products = modelBuilder.Entity<Product>();
        products.HasKey(product => product.Id);
        products.Property(product => product.PrintifyProductId).HasMaxLength(80).IsRequired();
        products.Property(product => product.PopupStoreProductId).HasMaxLength(80);
        products.Property(product => product.Title).HasMaxLength(500).IsRequired();
        products.Property(product => product.TitleOverride).HasMaxLength(500);
        products.PrimitiveCollection(product => product.Tags)
            .HasColumnType("text[]")
            .HasDefaultValueSql("'{}'::text[]")
            .IsRequired();
        products.HasIndex(product => product.Tags).HasMethod("gin");
        products.HasIndex(product => new { product.PrintifyShopId, product.PrintifyProductId }).IsUnique();
        products.HasOne(product => product.Category)
            .WithMany(category => category.Products)
            .HasForeignKey(product => product.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
        products.HasMany(product => product.Variants)
            .WithOne(variant => variant.Product)
            .HasForeignKey(variant => variant.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
        products.HasMany(product => product.Mockups)
            .WithOne(mockup => mockup.Product)
            .HasForeignKey(mockup => mockup.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        var variants = modelBuilder.Entity<ProductVariant>();
        variants.HasKey(variant => variant.Id);
        variants.Property(variant => variant.PrintifyVariantId).HasMaxLength(40).IsRequired();
        variants.Property(variant => variant.Title).HasMaxLength(500).IsRequired();
        variants.Property(variant => variant.OptionValuesJson).HasColumnType("jsonb").IsRequired();
        variants.HasIndex(variant => new { variant.ProductId, variant.PrintifyVariantId }).IsUnique();

        var mockups = modelBuilder.Entity<ProductMockup>();
        mockups.HasKey(mockup => mockup.Id);
        mockups.Property(mockup => mockup.PrintifyMockupId).HasMaxLength(200).IsRequired();
        mockups.Property(mockup => mockup.SourceUrl).HasMaxLength(2048).IsRequired();
        mockups.Property(mockup => mockup.Position).HasMaxLength(100);
        mockups.Property(mockup => mockup.VariantIdsJson).HasColumnType("jsonb").IsRequired();
        mockups.HasIndex(mockup => new { mockup.ProductId, mockup.PrintifyMockupId }).IsUnique();

        var exercises = modelBuilder.Entity<Exercise>();
        exercises.HasKey(e => e.Id);
        exercises.Property(e => e.Name).HasMaxLength(200).IsRequired();
        exercises.Property(e => e.MediaUrl).HasMaxLength(2048);

        var plans = modelBuilder.Entity<WorkoutPlan>();
        plans.HasKey(p => p.Id);
        plans.Property(p => p.Name).HasMaxLength(200).IsRequired();
        plans.HasMany(p => p.Exercises).WithOne(e => e.WorkoutPlan).HasForeignKey(e => e.WorkoutPlanId).OnDelete(DeleteBehavior.Cascade);

        var planEx = modelBuilder.Entity<WorkoutPlanExercise>();
        planEx.HasKey(e => e.Id);
        planEx.HasOne(e => e.Exercise).WithMany().HasForeignKey(e => e.ExerciseId).OnDelete(DeleteBehavior.Restrict);
    }
}