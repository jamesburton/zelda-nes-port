namespace NesEmulator.Memory;

public sealed class MemoryWatch
{
    public record MemoryAccess(long CpuCycle, ushort Address, byte Value, bool IsWrite, ushort PC);

    private readonly HashSet<ushort> _watchAddresses = new();
    private readonly List<MemoryAccess> _accesses = new();
    public bool Enabled { get; set; }

    public void Watch(ushort address) => _watchAddresses.Add(address);
    public void WatchRange(ushort start, ushort end) { for (ushort a = start; a <= end; a++) _watchAddresses.Add(a); }
    public void Unwatch(ushort address) => _watchAddresses.Remove(address);
    public void ClearWatches() => _watchAddresses.Clear();

    public void OnAccess(long cycle, ushort address, byte value, bool isWrite, ushort pc)
    {
        if (!Enabled || !_watchAddresses.Contains(address)) return;
        _accesses.Add(new MemoryAccess(cycle, address, value, isWrite, pc));
    }

    public IReadOnlyList<MemoryAccess> Accesses => _accesses;
    public void ClearLog() => _accesses.Clear();

    // Get all writes to a specific address
    public IEnumerable<MemoryAccess> WritesTo(ushort address) =>
        _accesses.Where(a => a.Address == address && a.IsWrite);

    // Get all reads from a specific address
    public IEnumerable<MemoryAccess> ReadsFrom(ushort address) =>
        _accesses.Where(a => a.Address == address && !a.IsWrite);

    public void SaveToFile(string path)
    {
        using var writer = new StreamWriter(path);
        writer.WriteLine("Cycle,Address,Value,R/W,PC");
        foreach (var a in _accesses)
            writer.WriteLine($"{a.CpuCycle},{a.Address:X4},{a.Value:X2},{(a.IsWrite ? "W" : "R")},{a.PC:X4}");
    }
}
