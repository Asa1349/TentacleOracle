using TentacleOracle.Models;

namespace TentacleOracle.Interfaces;

public interface ISettingsService
{
    Task<int> GetMealCountAsync(CancellationToken cancellationToken = default);
    Task<AppSettings> GetSettingsAsync(CancellationToken cancellationToken = default);
    Task SaveSettingsAsync(AppSettings settings, CancellationToken cancellationToken = default);
}