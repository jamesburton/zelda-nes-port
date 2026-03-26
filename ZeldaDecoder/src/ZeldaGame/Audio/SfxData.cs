namespace ZeldaGame.Audio;

/// <summary>
/// All NES Zelda sound effect IDs (~25 effects).
/// </summary>
public enum SfxId
{
    SwordSwing,
    SwordBeam,
    ShieldDeflect,
    EnemyHit,
    EnemyDeath,
    LinkDamage,
    ItemPickupSmall,
    ItemPickupBig,
    HeartPickup,
    BombPlace,
    BombExplode,
    ArrowFire,
    BoomerangThrow,
    CandleFire,
    KeyUse,
    DoorOpen,
    Stairs,
    SecretFound,
    Recorder,
    LowHealthBeep,
    MenuCursor,
    TextDisplay,
    Fairy,
    RupeeClink,
    TriforceGet
}

/// <summary>
/// A single frame of a sound effect (frequency/volume/duty for a duration).
/// </summary>
/// <param name="Frequency">Frequency in Hz.</param>
/// <param name="Volume">Volume 0.0-1.0.</param>
/// <param name="DutyCycle">Pulse duty cycle 0-3.</param>
/// <param name="DurationFrames">Duration in frames at 60fps.</param>
public record SfxFrame(double Frequency, double Volume, int DutyCycle, int DurationFrames);

/// <summary>
/// Definition of a sound effect: which channel, priority, and frame data.
/// </summary>
/// <param name="Id">The SFX identifier.</param>
/// <param name="PreferredChannel">Target channel (0=Pulse1, 1=Pulse2, 2=Triangle, 3=Noise).</param>
/// <param name="Priority">Priority (higher = more important). Higher priority interrupts lower.</param>
/// <param name="Frames">Sequence of SFX frames.</param>
public record SfxDefinition(SfxId Id, int PreferredChannel, int Priority, SfxFrame[] Frames);

/// <summary>
/// Hardcoded NES Zelda sound effect parameter definitions.
/// </summary>
public static class SfxData
{
    // Frequency helpers
    private static double F(int octave, int note) =>
        NesFrequencyTable.NoteFrequencies[NesFrequencyTable.NoteIndex(octave, note)];

    public static SfxDefinition Get(SfxId id) => id switch
    {
        SfxId.SwordSwing => SwordSwing,
        SfxId.SwordBeam => SwordBeam,
        SfxId.ShieldDeflect => ShieldDeflect,
        SfxId.EnemyHit => EnemyHit,
        SfxId.EnemyDeath => EnemyDeath,
        SfxId.LinkDamage => LinkDamage,
        SfxId.ItemPickupSmall => ItemPickupSmall,
        SfxId.ItemPickupBig => ItemPickupBig,
        SfxId.HeartPickup => HeartPickup,
        SfxId.BombPlace => BombPlace,
        SfxId.BombExplode => BombExplode,
        SfxId.ArrowFire => ArrowFire,
        SfxId.BoomerangThrow => BoomerangThrow,
        SfxId.CandleFire => CandleFire,
        SfxId.KeyUse => KeyUse,
        SfxId.DoorOpen => DoorOpen,
        SfxId.Stairs => Stairs,
        SfxId.SecretFound => SecretFound,
        SfxId.Recorder => Recorder,
        SfxId.LowHealthBeep => LowHealthBeep,
        SfxId.MenuCursor => MenuCursor,
        SfxId.TextDisplay => TextDisplay,
        SfxId.Fairy => Fairy,
        SfxId.RupeeClink => RupeeClink,
        SfxId.TriforceGet => TriforceGet,
        _ => SwordSwing
    };

    // Channel 3 (Noise) - short high-to-low burst
    private static readonly SfxDefinition SwordSwing = new(SfxId.SwordSwing, 3, 5, new SfxFrame[]
    {
        new(880, 0.8, 0, 2),
        new(660, 0.6, 0, 2),
        new(440, 0.3, 0, 2),
    });

    // Channel 1 (Pulse2) - descending pitch sweep
    private static readonly SfxDefinition SwordBeam = new(SfxId.SwordBeam, 1, 6, new SfxFrame[]
    {
        new(F(5, NesFrequencyTable.E), 0.8, 2, 4),
        new(F(5, NesFrequencyTable.D), 0.7, 2, 4),
        new(F(5, NesFrequencyTable.C), 0.6, 2, 4),
        new(F(4, NesFrequencyTable.B), 0.5, 2, 4),
        new(F(4, NesFrequencyTable.A), 0.3, 2, 4),
    });

    // Channel 3 (Noise) - metallic ping
    private static readonly SfxDefinition ShieldDeflect = new(SfxId.ShieldDeflect, 3, 4, new SfxFrame[]
    {
        new(1200, 0.7, 0, 2),
        new(1600, 0.5, 0, 2),
        new(1200, 0.2, 0, 2),
    });

    // Channel 3 (Noise) - quick hit
    private static readonly SfxDefinition EnemyHit = new(SfxId.EnemyHit, 3, 5, new SfxFrame[]
    {
        new(600, 0.8, 0, 2),
        new(400, 0.4, 0, 2),
    });

    // Channel 3 (Noise) - longer burst with pitch variation
    private static readonly SfxDefinition EnemyDeath = new(SfxId.EnemyDeath, 3, 6, new SfxFrame[]
    {
        new(800, 0.9, 0, 3),
        new(600, 0.8, 0, 3),
        new(900, 0.7, 0, 3),
        new(500, 0.5, 0, 3),
        new(300, 0.3, 0, 3),
    });

    // Channel 1 (Pulse2) - harsh low tone
    private static readonly SfxDefinition LinkDamage = new(SfxId.LinkDamage, 1, 7, new SfxFrame[]
    {
        new(F(3, NesFrequencyTable.A), 0.9, 0, 3),
        new(F(3, NesFrequencyTable.Gs), 0.8, 0, 3),
        new(F(3, NesFrequencyTable.A), 0.6, 0, 2),
        new(F(3, NesFrequencyTable.Gs), 0.3, 0, 2),
    });

    // Channel 1 (Pulse2) - quick ascending 3-note
    private static readonly SfxDefinition ItemPickupSmall = new(SfxId.ItemPickupSmall, 1, 5, new SfxFrame[]
    {
        new(F(5, NesFrequencyTable.C), 0.7, 2, 4),
        new(F(5, NesFrequencyTable.E), 0.7, 2, 4),
        new(F(5, NesFrequencyTable.G), 0.8, 2, 4),
    });

    // Channel 0 (Pulse1) - longer fanfare ascending
    private static readonly SfxDefinition ItemPickupBig = new(SfxId.ItemPickupBig, 0, 8, new SfxFrame[]
    {
        new(F(4, NesFrequencyTable.C), 0.8, 2, 4),
        new(F(4, NesFrequencyTable.E), 0.8, 2, 4),
        new(F(4, NesFrequencyTable.G), 0.8, 2, 4),
        new(F(5, NesFrequencyTable.C), 0.9, 2, 6),
        new(F(5, NesFrequencyTable.E), 0.9, 2, 6),
        new(F(5, NesFrequencyTable.G), 0.9, 2, 4),
    });

    // Channel 1 (Pulse2) - soft ascending
    private static readonly SfxDefinition HeartPickup = new(SfxId.HeartPickup, 1, 4, new SfxFrame[]
    {
        new(F(5, NesFrequencyTable.C), 0.5, 2, 4),
        new(F(5, NesFrequencyTable.E), 0.6, 2, 4),
        new(F(5, NesFrequencyTable.G), 0.7, 2, 4),
    });

    // Channel 3 (Noise) - thud
    private static readonly SfxDefinition BombPlace = new(SfxId.BombPlace, 3, 3, new SfxFrame[]
    {
        new(200, 0.6, 0, 3),
        new(150, 0.3, 0, 3),
    });

    // Channel 3 (Noise) - long rumble with decay
    private static readonly SfxDefinition BombExplode = new(SfxId.BombExplode, 3, 8, new SfxFrame[]
    {
        new(100, 0.9, 0, 4),
        new(200, 1.0, 0, 4),
        new(300, 0.9, 0, 4),
        new(250, 0.7, 0, 4),
        new(200, 0.5, 0, 4),
        new(150, 0.3, 0, 5),
        new(100, 0.1, 0, 5),
    });

    // Channel 1 (Pulse2) - quick high pitched
    private static readonly SfxDefinition ArrowFire = new(SfxId.ArrowFire, 1, 5, new SfxFrame[]
    {
        new(F(5, NesFrequencyTable.A), 0.7, 1, 3),
        new(F(6, NesFrequencyTable.C), 0.6, 1, 3),
        new(F(6, NesFrequencyTable.E), 0.4, 1, 3),
    });

    // Channel 1 (Pulse2) - oscillating whistle
    private static readonly SfxDefinition BoomerangThrow = new(SfxId.BoomerangThrow, 1, 4, new SfxFrame[]
    {
        new(F(5, NesFrequencyTable.E), 0.5, 1, 3),
        new(F(5, NesFrequencyTable.G), 0.5, 1, 3),
        new(F(5, NesFrequencyTable.E), 0.4, 1, 3),
        new(F(5, NesFrequencyTable.G), 0.4, 1, 3),
        new(F(5, NesFrequencyTable.E), 0.3, 1, 3),
    });

    // Channel 3 (Noise) - crackling fire
    private static readonly SfxDefinition CandleFire = new(SfxId.CandleFire, 3, 4, new SfxFrame[]
    {
        new(500, 0.7, 0, 3),
        new(700, 0.6, 0, 3),
        new(400, 0.5, 0, 3),
        new(600, 0.3, 0, 3),
    });

    // Channel 2 (Triangle) - key jingle
    private static readonly SfxDefinition KeyUse = new(SfxId.KeyUse, 2, 5, new SfxFrame[]
    {
        new(F(5, NesFrequencyTable.C), 0.7, 0, 4),
        new(F(5, NesFrequencyTable.E), 0.7, 0, 4),
        new(F(5, NesFrequencyTable.C), 0.5, 0, 4),
    });

    // Channel 3 (Noise) - heavy stone scrape
    private static readonly SfxDefinition DoorOpen = new(SfxId.DoorOpen, 3, 5, new SfxFrame[]
    {
        new(200, 0.6, 0, 4),
        new(250, 0.7, 0, 4),
        new(200, 0.5, 0, 4),
        new(150, 0.3, 0, 4),
    });

    // Channel 2 (Triangle) - descending steps
    private static readonly SfxDefinition Stairs = new(SfxId.Stairs, 2, 5, new SfxFrame[]
    {
        new(F(4, NesFrequencyTable.G), 0.6, 0, 4),
        new(F(4, NesFrequencyTable.E), 0.6, 0, 4),
        new(F(4, NesFrequencyTable.C), 0.6, 0, 4),
        new(F(3, NesFrequencyTable.G), 0.5, 0, 4),
    });

    // Channel 0 (Pulse1) - iconic ascending phrase, high priority
    private static readonly SfxDefinition SecretFound = new(SfxId.SecretFound, 0, 9, new SfxFrame[]
    {
        new(F(4, NesFrequencyTable.G), 0.8, 2, 6),
        new(F(4, NesFrequencyTable.A), 0.8, 2, 6),
        new(F(4, NesFrequencyTable.B), 0.8, 2, 6),
        new(F(5, NesFrequencyTable.C), 0.9, 2, 6),
        new(F(5, NesFrequencyTable.D), 0.9, 2, 6),
        new(F(5, NesFrequencyTable.E), 0.9, 2, 6),
        new(F(5, NesFrequencyTable.F), 0.9, 2, 6),
        new(F(5, NesFrequencyTable.G), 1.0, 2, 12),
    });

    // Channel 0 (Pulse1) - recorder melody
    private static readonly SfxDefinition Recorder = new(SfxId.Recorder, 0, 8, new SfxFrame[]
    {
        new(F(5, NesFrequencyTable.A), 0.8, 2, 6),
        new(F(5, NesFrequencyTable.B), 0.8, 2, 6),
        new(F(6, NesFrequencyTable.C), 0.9, 2, 6),
        new(F(5, NesFrequencyTable.A), 0.7, 2, 6),
        new(F(5, NesFrequencyTable.B), 0.8, 2, 6),
        new(F(6, NesFrequencyTable.C), 0.9, 2, 12),
    });

    // Channel 0 (Pulse1) - single beep tone (repeatable by caller)
    private static readonly SfxDefinition LowHealthBeep = new(SfxId.LowHealthBeep, 0, 3, new SfxFrame[]
    {
        new(F(5, NesFrequencyTable.A), 0.7, 2, 8),
        new(0, 0.0, 2, 7),
    });

    // Channel 1 (Pulse2) - quick blip
    private static readonly SfxDefinition MenuCursor = new(SfxId.MenuCursor, 1, 2, new SfxFrame[]
    {
        new(F(5, NesFrequencyTable.E), 0.5, 1, 3),
    });

    // Channel 1 (Pulse2) - typewriter tick
    private static readonly SfxDefinition TextDisplay = new(SfxId.TextDisplay, 1, 1, new SfxFrame[]
    {
        new(F(5, NesFrequencyTable.C), 0.3, 0, 2),
    });

    // Channel 2 (Triangle) - shimmering ascending
    private static readonly SfxDefinition Fairy = new(SfxId.Fairy, 2, 4, new SfxFrame[]
    {
        new(F(5, NesFrequencyTable.C), 0.6, 0, 4),
        new(F(5, NesFrequencyTable.E), 0.6, 0, 4),
        new(F(5, NesFrequencyTable.G), 0.7, 0, 4),
        new(F(6, NesFrequencyTable.C), 0.7, 0, 4),
        new(F(5, NesFrequencyTable.G), 0.5, 0, 4),
    });

    // Channel 1 (Pulse2) - coin clink
    private static readonly SfxDefinition RupeeClink = new(SfxId.RupeeClink, 1, 3, new SfxFrame[]
    {
        new(F(5, NesFrequencyTable.G), 0.6, 1, 3),
        new(F(6, NesFrequencyTable.C), 0.5, 1, 3),
    });

    // Channel 0 (Pulse1) - triumphant ascending
    private static readonly SfxDefinition TriforceGet = new(SfxId.TriforceGet, 0, 10, new SfxFrame[]
    {
        new(F(4, NesFrequencyTable.A), 0.9, 2, 6),
        new(F(4, NesFrequencyTable.B), 0.9, 2, 6),
        new(F(5, NesFrequencyTable.Cs), 0.9, 2, 6),
        new(F(5, NesFrequencyTable.D), 0.9, 2, 6),
        new(F(5, NesFrequencyTable.E), 1.0, 2, 6),
        new(F(5, NesFrequencyTable.Fs), 1.0, 2, 6),
        new(F(5, NesFrequencyTable.Gs), 1.0, 2, 6),
        new(F(6, NesFrequencyTable.A), 1.0, 2, 18),
    });
}
