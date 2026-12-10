using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using TentacleOracle.Data;
using TentacleOracle.Interfaces;
using TentacleOracle.Models;

namespace TentacleOracle.Services;

public sealed class SettingsService(IDbContextFactory<AppDbContext> contextFactory) : ISettingsService
{
    public async Task<int> GetMealCountAsync(CancellationToken cancellationToken = default) =>
        (await GetSettingsAsync(cancellationToken)).MealCount;

    public async Task<AppSettings> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var settings = await db.AppSettings.AsNoTracking()
            .SingleOrDefaultAsync(settings => settings.Id == 1, cancellationToken);
        return settings ?? new AppSettings();
    }

    public async Task SaveSettingsAsync(AppSettings input, CancellationToken cancellationToken = default)
    {
        Validator.ValidateObject(input, new ValidationContext(input), validateAllProperties: true);

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var settings = await db.AppSettings.FindAsync([1], cancellationToken);
        if (settings == null)
        {
            settings = new AppSettings { Id = 1 };
            db.AppSettings.Add(settings);
        }

        settings.MealCount = input.MealCount;
        settings.RatingNames = input.RatingNames
            .Select(name => string.IsNullOrWhiteSpace(name) ? null : name.Trim())
            .ToList();
        settings.RatingFieldEnabled = [.. input.RatingFieldEnabled];
        await db.SaveChangesAsync(cancellationToken);
    }
}