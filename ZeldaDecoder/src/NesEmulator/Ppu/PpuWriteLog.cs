// ZeldaDecoder/src/NesEmulator/Ppu/PpuWriteLog.cs
namespace NesEmulator.Ppu;

public sealed class PpuWriteLog
{
    public enum WriteType { VramData, OamData, OamDma, PaletteData, Register }

    public record PpuWrite(long CpuCycle, WriteType Type, ushort PpuAddress, byte Value,
                           ushort? SourceCpuAddress = null);

    private readonly List<PpuWrite> _writes = new();
    public bool Enabled { get; set; }

    public void Record(PpuWrite write)
    {
        if (!Enabled) return;
        _writes.Add(write);
    }

    public IReadOnlyList<PpuWrite> Writes => _writes;
    public void Clear() => _writes.Clear();

    // Find all writes to a PPU address range (e.g., pattern table $0000-$0FFF)
    public IEnumerable<PpuWrite> InRange(ushort start, ushort end) =>
        _writes.Where(w => w.PpuAddress >= start && w.PpuAddress <= end);

    // Find all writes of a specific type
    public IEnumerable<PpuWrite> OfType(WriteType type) =>
        _writes.Where(w => w.Type == type);

    // Get the final state of a PPU address range (last write wins)
    public Dictionary<ushort, byte> FinalState(ushort start, ushort end)
    {
        var state = new Dictionary<ushort, byte>();
        foreach (var w in _writes.Where(w => w.PpuAddress >= start && w.PpuAddress <= end))
            state[w.PpuAddress] = w.Value;
        return state;
    }

    // Summarize write regions (which PPU address ranges were written to)
    public List<(ushort Start, ushort End, int Count)> Summarize()
    {
        if (_writes.Count == 0) return new();
        var sorted = _writes.Where(w => w.Type == WriteType.VramData || w.Type == WriteType.PaletteData)
                           .Select(w => w.PpuAddress).Distinct().OrderBy(a => a).ToList();
        if (sorted.Count == 0) return new();

        var regions = new List<(ushort Start, ushort End, int Count)>();
        ushort regionStart = sorted[0], prev = sorted[0];
        int count = 1;
        for (int i = 1; i < sorted.Count; i++)
        {
            if (sorted[i] == prev + 1) { prev = sorted[i]; count++; }
            else { regions.Add((regionStart, prev, count)); regionStart = sorted[i]; prev = sorted[i]; count = 1; }
        }
        regions.Add((regionStart, prev, count));
        return regions;
    }

    public void SaveToFile(string path)
    {
        using var writer = new StreamWriter(path);
        writer.WriteLine("CpuCycle,Type,PpuAddr,Value,SourceCpuAddr");
        foreach (var w in _writes)
        {
            writer.WriteLine($"{w.CpuCycle},{w.Type},{w.PpuAddress:X4},{w.Value:X2},{w.SourceCpuAddress?.ToString("X4") ?? ""}");
        }
    }
}
