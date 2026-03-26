using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Dungeon;

/// <summary>
/// Darknut AI: Walks in cardinal directions, reverses on wall collision.
/// Front-shielded: if sword attack comes from in front (opposite of facing), damage is blocked.
/// Only vulnerable from sides and behind. Red HP=4, Blue HP=8.
/// </summary>
public sealed class DarknutAI : EnemyBase
{
    private readonly bool _isBlue;

    public DarknutAI(EnemyInstance instance, bool isBlue) : base(instance)
    {
        _isBlue = isBlue;
        instance.ObjectTimer = 32 + Random.Shared.Next(32);
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        Instance.ObjectTimer--;
        if (Instance.ObjectTimer <= 0)
        {
            Instance.Facing = RandomDirection();
            Instance.ObjectTimer = 32 + Random.Shared.Next(32);
        }

        // Save position before move attempt
        int prevX = Instance.X;
        int prevY = Instance.Y;

        MoveInFacing(collision);

        // If blocked (didn't move), reverse direction
        if (Instance.X == prevX && Instance.Y == prevY && !Instance.IsMoving)
        {
            Instance.Facing = OppositeDirection(Instance.Facing);
        }
    }

    /// <summary>
    /// Checks if an attack from the given weapon direction is frontal (blocked by shield).
    /// An attack is frontal if the weapon is coming from the direction the Darknut faces.
    /// i.e., weapon swinging Up hits a Darknut facing Down -- that's a frontal (blocked) hit.
    /// Weapon direction is the direction the player is facing when attacking.
    /// Frontal = weapon direction is opposite of enemy facing.
    /// </summary>
    public bool IsFrontalAttack(Direction weaponDirection)
    {
        // If player faces Up and swings, the weapon goes Up.
        // If Darknut faces Down, its front faces Down.
        // Player attacking from below (facing Up) hits the Darknut's front (facing Down).
        // So frontal = weaponDirection is opposite of enemy facing.
        return weaponDirection == OppositeDirection(Instance.Facing);
    }

    private static Direction OppositeDirection(Direction dir) => dir switch
    {
        Direction.Up => Direction.Down,
        Direction.Down => Direction.Up,
        Direction.Left => Direction.Right,
        Direction.Right => Direction.Left,
        _ => Direction.Down
    };
}
