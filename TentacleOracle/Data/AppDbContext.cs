using Microsoft.EntityFrameworkCore;
using TentacleOracle.Models;
using AppSettingsModel = TentacleOracle.Models.AppSettings;

namespace TentacleOracle.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Dish> Dishes { get; set; }

    public DbSet<AppSettings> AppSettings { get; set; }

    public DbSet<Recipe> Recipes { get; set; }

    public DbSet<RecipeVersion> RecipeVersions { get; set; }

    public DbSet<RecipeVersionImage> RecipeVersionImages { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<AppSettings>(entity =>
        {
            entity.Property(settings => settings.Id).ValueGeneratedNever();
            entity.Property(settings => settings.MealCount).HasDefaultValue(AppSettingsModel.DefaultMealCount);
            entity.HasData(new AppSettingsModel { Id = 1 });
        });

        modelBuilder.Entity<Recipe>()
            .HasOne(recipe => recipe.Dish)
            .WithMany()
            .HasForeignKey(recipe => recipe.DishId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Recipe>()
            .HasMany(recipe => recipe.Versions)
            .WithOne(version => version.Recipe)
            .HasForeignKey(version => version.RecipeId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RecipeVersion>(entity =>
        {
            entity.Property(version => version.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(version => version.LastEditedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<RecipeVersionImage>()
            .HasOne(image => image.RecipeVersion)
            .WithMany(version => version.Images)
            .HasForeignKey(image => image.RecipeVersionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}