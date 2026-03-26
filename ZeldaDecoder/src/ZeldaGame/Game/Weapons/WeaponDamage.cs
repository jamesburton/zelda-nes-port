namespace ZeldaGame.Game.Weapons;

/// <summary>
/// NES-accurate weapon damage constants from ROM data tables.
/// Damage is in half-hearts (matching EnemyInstance.HP and PlayerState.HP).
/// </summary>
public static class WeaponDamage
{
    public const int WoodenSword = 1;
    public const int WhiteSword = 2;
    public const int MagicalSword = 4;
    public const int SwordBeam = 1;
    public const int Arrow = 2;
    public const int SilverArrow = 4;
    public const int Bomb = 4;
    public const int Boomerang = 0; // Stuns, does not damage (except Gels/Keese)
    public const int WandBeam = 2;
    public const int Fire = 1;
}
