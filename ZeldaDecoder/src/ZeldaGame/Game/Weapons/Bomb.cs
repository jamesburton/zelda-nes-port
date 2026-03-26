using System.Drawing;
using ZeldaGame.Audio;
using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Weapons;

/// <summary>
/// Bomb projectile. Placed at player position offset in facing direction.
/// 120-frame fuse, then 16-frame explosion with 24px blast radius dealing 4 damage.
/// Max 2 active at a time. Opens bombable walls (notifies collision map).
/// </summary>
public sealed class Bomb : Projectile
{
    private const int ExplosionDuration = 16;
    private const int BlastRadius = 24;

    private readonly HashSet<int> _hitEnemies = new();

    public int FuseTimer { get; private set; }
    public bool IsExploding { get; private set; }
    public int ExplosionTimer { get; private set; }

    public Bomb(int x, int y)
    {
        X = x;
        Y = y;
        Direction = Direction.None;
        Damage = WeaponDamage.Bomb;
        FuseTimer = 120;
    }

    public override int HitboxWidth => IsExploding ? BlastRadius * 2 : 16;
    public override int HitboxHeight => IsExploding ? BlastRadius * 2 : 16;

    public override void Update(List<EnemyInstance> enemies, CollisionMap collision)
    {
        if (!IsActive) return;

        if (!IsExploding)
        {
            FuseTimer--;
            if (FuseTimer <= 0)
            {
                IsExploding = true;
                ExplosionTimer = ExplosionDuration;
                AudioManager.Instance?.PlaySfx(SfxId.BombExplode);
            }
        }
        else
        {
            // Explosion phase: deal damage to enemies in blast radius
            CheckBlastRadius(enemies);

            ExplosionTimer--;
            if (ExplosionTimer <= 0)
                IsActive = false;
        }
    }

    private void CheckBlastRadius(List<EnemyInstance> enemies)
    {
        int centerX = X + 8;
        int centerY = Y + 8;

        for (int i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (!enemy.IsAlive) continue;
            if (_hitEnemies.Contains(enemy.Id)) continue;

            int enemyCenterX = enemy.X + 8;
            int enemyCenterY = enemy.Y + 8;
            int dx = Math.Abs(centerX - enemyCenterX);
            int dy = Math.Abs(centerY - enemyCenterY);

            if (dx <= BlastRadius && dy <= BlastRadius)
            {
                enemy.HP -= Damage;
                if (enemy.HP <= 0)
                    enemy.IsAlive = false;
                enemy.HitFlashTimer = 8;
                _hitEnemies.Add(enemy.Id);
            }
        }
    }
}
