// ZeldaDecoder/src/NesEmulator/Cpu/ExecutionTrace.cs
namespace NesEmulator.Cpu;

public sealed class ExecutionTrace
{
    public record TraceEntry(long Cycle, ushort PC, byte Opcode, byte? Operand1, byte? Operand2,
                              byte A, byte X, byte Y, byte SP, StatusFlags P);

    private readonly List<TraceEntry> _entries = new();
    private readonly int _maxEntries;
    public bool Enabled { get; set; }

    public ExecutionTrace(int maxEntries = 100_000)
    {
        _maxEntries = maxEntries;
    }

    public void Record(TraceEntry entry)
    {
        if (!Enabled) return;
        if (_entries.Count >= _maxEntries) _entries.RemoveAt(0);
        _entries.Add(entry);
    }

    public IReadOnlyList<TraceEntry> Entries => _entries;
    public void Clear() => _entries.Clear();

    // Find all entries where PC is in a given range
    public IEnumerable<TraceEntry> InRange(ushort startPC, ushort endPC) =>
        _entries.Where(e => e.PC >= startPC && e.PC <= endPC);

    // Find all entries executing a specific opcode
    public IEnumerable<TraceEntry> WithOpcode(byte opcode) =>
        _entries.Where(e => e.Opcode == opcode);

    // Get unique PC addresses executed (for code coverage)
    public HashSet<ushort> UniqueAddresses() =>
        new(_entries.Select(e => e.PC));

    // Export trace to text file
    public void SaveToFile(string path)
    {
        using var writer = new StreamWriter(path);
        foreach (var e in _entries)
        {
            string ops = e.Operand2.HasValue ? $"{e.Operand1:X2} {e.Operand2:X2}" :
                         e.Operand1.HasValue ? $"{e.Operand1:X2}" : "";
            writer.WriteLine($"{e.Cycle,8} {e.PC:X4} {e.Opcode:X2} {ops,-5} A={e.A:X2} X={e.X:X2} Y={e.Y:X2} SP={e.SP:X2} P={e.P}");
        }
    }
}
