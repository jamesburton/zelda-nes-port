namespace NesEmulator.Cpu;

public sealed class CallGraph
{
    public record SubroutineCall(long Cycle, ushort CallerPC, ushort TargetPC);

    private readonly List<SubroutineCall> _calls = new();
    public bool Enabled { get; set; }

    public void RecordCall(long cycle, ushort callerPC, ushort targetPC)
    {
        if (!Enabled) return;
        _calls.Add(new SubroutineCall(cycle, callerPC, targetPC));
    }

    public IReadOnlyList<SubroutineCall> Calls => _calls;
    public void Clear() => _calls.Clear();

    // Get all unique subroutines called
    public HashSet<ushort> UniqueTargets() => new(_calls.Select(c => c.TargetPC));

    // Get call count per subroutine
    public Dictionary<ushort, int> CallCounts() =>
        _calls.GroupBy(c => c.TargetPC).ToDictionary(g => g.Key, g => g.Count());

    public void SaveToFile(string path)
    {
        using var writer = new StreamWriter(path);
        writer.WriteLine("Cycle,CallerPC,TargetPC");
        foreach (var c in _calls)
            writer.WriteLine($"{c.Cycle},{c.CallerPC:X4},{c.TargetPC:X4}");
    }
}
