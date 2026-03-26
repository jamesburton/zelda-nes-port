using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Weapons;

/// <summary>
/// Candle fire projectile. Fires in facing direction.
/// Blue candle: 1 use per screen. Red candle: unlimited.
/// One fire on screen at a time. Deals 1 fire damage.
/// Travels ~3 tiles then stops and lingers for ~32 frames.
/// </summary>
public sealed class CandleFire : Projectile
{
    private const int Speed = 2;
    private const int TravelDistance = 48; // ~3 tiles
    private const int LingerDuration = 32;

    private int _distanceTraveled;
    private int _lingerTimer;
    private bool _lingering;

    public CandleFire(int x, int y, Direction direction)
    {
        X = x;
        Y = y;
        Direction = direction;
        Damage = WeaponDamage.Fire;
    }

    public override void Update(List<EnemyInstance> enemies, CollisionMap collision)
    {
        if (!IsActive) return;

        if (!_lingering)
        {
            MoveInDirection(Speed);
            _distanceTraveled += Speed;

            if (_distanceTraveled >= TravelDistance)
            {
                _lingering = true;
                _lingerTimer = LingerDuration;
            }
        }
        else
        {
            _lingerTimer--;
            if (_lingerTimer <= 0)
            {
                IsActive = false;
                return;
            }
        }

        CheckEnemyHits(enemies);
    }
}
