namespace NesEmulator.Cpu;

public sealed class Breakpoints
{
    private readonly HashSet<ushort> _pcBreakpoints = new();

    public void AddPC(ushort address) => _pcBreakpoints.Add(address);
    public void RemovePC(ushort address) => _pcBreakpoints.Remove(address);
    public void ClearAll() => _pcBreakpoints.Clear();
    public bool ShouldBreak(ushort pc) => _pcBreakpoints.Contains(pc);
    public IReadOnlySet<ushort> PCBreakpoints => _pcBreakpoints;
}
