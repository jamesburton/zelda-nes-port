namespace ZeldaGame.Game.World;

/// <summary>
/// Types of overworld secrets.
/// </summary>
public enum SecretType
{
    /// <summary>Bombable wall/rock opening.</summary>
    Bombable,
    /// <summary>Burnable tree revealing staircase.</summary>
    Burnable,
    /// <summary>Pushable rock (power bracelet required).</summary>
    Pushable
}

/// <summary>
/// Manages overworld secrets: bombable walls, burnable trees, and pushable rocks.
/// Tracks discovered secrets per screen so they stay open on revisit.
/// </summary>
public sealed class OverworldSecrets
{
    /// <summary>
    /// Secret definitions keyed by (screenId, gridX, gridY).
    /// </summary>
    private readonly Dictionary<(int screen, int gx, int gy), SecretType> _secretLocations = new();

    /// <summary>
    /// Discovered secrets that have been permanently revealed.
    /// </summary>
    private readonly HashSet<(int screen, int gx, int gy)> _discoveredSecrets = new();

    /// <summary>
    /// Registers a secret location on the overworld.
    /// </summary>
    public void RegisterSecret(int screenId, int gridX, int gridY, SecretType type)
    {
        _secretLocations[(screenId, gridX, gridY)] = type;
    }

    /// <summary>
    /// Attempts to reveal a bombable wall at the given location.
    /// Returns true if a bombable secret existed and was revealed.
    /// </summary>
    public bool RevealBombable(int screenId, int gridX, int gridY, CollisionMap collision)
    {
        var key = (screenId, gridX, gridY);
        if (!_secretLocations.TryGetValue(key, out var type) || type != SecretType.Bombable)
            return false;

        if (_discoveredSecrets.Contains(key))
            return false; // Already revealed

        _discoveredSecrets.Add(key);
        // Change collision to walkable at the revealed location
        collision[gridX, gridY] = CollisionType.Walkable;
        return true;
    }

    /// <summary>
    /// Attempts to reveal a burnable tree at the given location.
    /// Returns true if a burnable secret existed and was revealed.
    /// </summary>
    public bool RevealBurnable(int screenId, int gridX, int gridY, CollisionMap collision)
    {
        var key = (screenId, gridX, gridY);
        if (!_secretLocations.TryGetValue(key, out var type) || type != SecretType.Burnable)
            return false;

        if (_discoveredSecrets.Contains(key))
            return false;

        _discoveredSecrets.Add(key);
        // Change collision to stairs (reveals a staircase)
        collision[gridX, gridY] = CollisionType.Stairs;
        return true;
    }

    /// <summary>
    /// Attempts to push a rock at the given location (requires power bracelet).
    /// Returns true if the rock was pushable and moved.
    /// </summary>
    public bool PushRock(int screenId, int gridX, int gridY, CollisionMap collision)
    {
        var key = (screenId, gridX, gridY);
        if (!_secretLocations.TryGetValue(key, out var type) || type != SecretType.Pushable)
            return false;

        if (_discoveredSecrets.Contains(key))
            return false;

        _discoveredSecrets.Add(key);
        collision[gridX, gridY] = CollisionType.Walkable;
        return true;
    }

    /// <summary>
    /// Checks if a secret has already been discovered.
    /// </summary>
    public bool IsDiscovered(int screenId, int gridX, int gridY)
        => _discoveredSecrets.Contains((screenId, gridX, gridY));

    /// <summary>
    /// Applies discovered secrets to a collision map when revisiting a screen.
    /// </summary>
    public void ApplyDiscoveredSecrets(int screenId, CollisionMap collision)
    {
        foreach (var secret in _discoveredSecrets)
        {
            if (secret.screen != screenId) continue;

            if (_secretLocations.TryGetValue(secret, out var type))
            {
                collision[secret.gx, secret.gy] = type == SecretType.Burnable
                    ? CollisionType.Stairs
                    : CollisionType.Walkable;
            }
        }
    }

    /// <summary>
    /// Resets all discovered secrets (for Second Quest).
    /// </summary>
    public void Reset()
    {
        _discoveredSecrets.Clear();
    }
}
