using TentacleOracle.Models;

namespace TentacleOracle.Interfaces;

public interface IMealPlanGenerator
{
    IReadOnlyList<Dish> Generate(IReadOnlyList<Dish> dishes, int count = AppSettings.DefaultMealCount);
}