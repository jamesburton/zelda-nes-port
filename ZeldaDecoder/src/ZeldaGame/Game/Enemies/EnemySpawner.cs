using ZeldaGame.Data;

namespace ZeldaGame.Game.Enemies;

/// <summary>
/// Creates EnemyInstance lists from decoder JSON enemy placement data.
/// Applies curated NES-accurate stats (not raw decoder stat values).
/// </summary>
public static class EnemySpawner
{
    /// <summary>
    /// Loads enemy instances for a screen from decoded placement data.
    /// Returns a list of EnemyInstance with correct types, positions, and stats.
    /// AI assignment is handled separately by the caller (EnemyManager).
    /// </summary>
    public static List<EnemyInstance> LoadForScreen(int screenId, EnemiesFile? enemyData)
    {
        var result = new List<EnemyInstance>();

        if (enemyData?.Screens == null) return result;

        var screenData = Array.Find(enemyData.Screens, s => s.ScreenId == screenId);
        if (screenData?.Enemies == null) return result;

        foreach (var placement in screenData.Enemies)
        {
            for (int i = 0; i < Math.Max(1, placement.Count); i++)
            {
                var enemy = new EnemyInstance
                {
                    X = placement.X + (i * 24), // Offset multiple enemies
                    Y = placement.Y
                };
                enemy.ApplyStats(placement.TypeId);

                result.Add(enemy);
            }
        }

        return result;
    }
}
