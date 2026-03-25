namespace ZeldaGame.Game.Transitions;

public enum CascadeWipePhase
{
    WipingOut,
    WipingIn,
    Complete
}

/// <summary>
/// Column-by-column cascade wipe for cave/dungeon entry.
/// Stub for TDD RED phase.
/// </summary>
public sealed class CascadeWipe
{
    public const int ColumnCount = 32;

    public CascadeWipePhase Phase => CascadeWipePhase.WipingOut;
    public bool IsComplete => false;
    public int WipedColumns => 0;
    public Action? OnWipeOutComplete { get; set; }

    public void Update() { }
}
