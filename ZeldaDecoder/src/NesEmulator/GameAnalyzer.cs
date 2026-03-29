// ZeldaDecoder/src/NesEmulator/GameAnalyzer.cs
using System.Text;
using NesEmulator.Cpu;
using NesEmulator.Memory;
using NesEmulator.Memory.Mapper;
using NesEmulator.Ppu;

namespace NesEmulator;

/// <summary>
/// Performs deep trace analysis of the Zelda ROM: CHR-RAM loading, call graph,
/// memory access patterns, bank switching, and level data access.
/// </summary>
public sealed class GameAnalyzer
{
    private readonly string _romPath;

    public GameAnalyzer(string romPath)
    {
        _romPath = romPath;
    }

    /// <summary>
    /// Runs the full analysis and writes results to the given output directory.
    /// </summary>
    public void Run(string outputDir)
    {
        Directory.CreateDirectory(outputDir);

        var report = new StringBuilder();
        report.AppendLine("# Zelda ROM Deep Trace Analysis");
        report.AppendLine();

        var nes = new Nes(_romPath);

        // Enable PPU write logging and call graph throughout (lightweight)
        nes.PpuLog.Enabled = true;
        nes.CallGraph.Enabled = true;

        // Execution trace and memory watch are expensive; enable selectively.
        // Trace is disabled by default; we enable for short sampling windows.
        // Memory watch only during specific analysis windows.

        // =====================================================================
        // 1. BOOT PHASE (20 frames)
        // =====================================================================
        nes.Reset();
        nes.RunFrames(20);
        var bootPpuSummary = nes.PpuLog.Summarize();
        int bootPpuCount = nes.PpuLog.Writes.Count;

        report.AppendLine("## 1. CHR-RAM / PPU Write Analysis");
        report.AppendLine();
        report.AppendLine("### Boot Phase (20 frames)");
        report.AppendLine();
        WritePpuSummary(report, bootPpuSummary, bootPpuCount);

        // =====================================================================
        // 2. TITLE SCREEN PHASE (frames 20-180)
        // =====================================================================
        int preTitle = nes.PpuLog.Writes.Count;
        nes.RunFrames(160);
        var titlePpuSummary = SummarizeRange(nes.PpuLog, preTitle);
        int titlePpuCount = nes.PpuLog.Writes.Count - preTitle;

        report.AppendLine("### Title Screen Phase (frames 20-180)");
        report.AppendLine();
        WritePpuSummary(report, titlePpuSummary, titlePpuCount);

        // =====================================================================
        // 3. NAVIGATE TO GAMEPLAY
        // =====================================================================
        int preGameplay = nes.PpuLog.Writes.Count;

        PressButton(nes, 0x08, 2);
        nes.RunFrames(60);
        PressButton(nes, 0x08, 2);
        nes.RunFrames(60);

        // Shortcut: write save name directly (same as RomExtractor)
        byte[] name = { 0x15, 0x12, 0x17, 0x14, 0x24, 0x24, 0x24, 0x24 };
        for (int i = 0; i < 8; i++)
            nes.Bus.Write((ushort)(0x0630 + i), name[i]);
        foreach (var sramBase in new ushort[] { 0x6000, 0x6500, 0x6A00 })
            for (int i = 0; i < 8; i++)
                nes.Bus.Write((ushort)(sramBase + i), name[i]);

        nes.Bus.Write(0x12, 0x01);
        nes.Bus.Write(0x13, 0x00);
        nes.RunFrames(120);

        for (int attempt = 0; attempt < 10; attempt++)
        {
            PressButton(nes, 0x08, 3);
            nes.RunFrames(60);
            byte mode = nes.Bus.Read(0x12);
            if (mode == 0x05 || mode == 0x06) break;
        }

        // Enable memory watch and trace for the gameplay rendering window
        nes.MemoryWatch.Enabled = true;
        nes.MemoryWatch.WatchRange(0x00, 0xFF);      // zero page
        nes.MemoryWatch.WatchRange(0x0200, 0x02FF);   // OAM shadow
        nes.MemoryWatch.WatchRange(0x0300, 0x03FF);   // game buffers
        nes.MemoryWatch.WatchRange(0x6000, 0x60FF);   // SRAM subset

        nes.Trace.Enabled = true;

        // Run a limited gameplay window: 30 frames is enough to capture the
        // screen build + a few game-loop iterations without generating
        // millions of trace entries.
        nes.RunFrames(30);

        nes.Trace.Enabled = false;
        nes.MemoryWatch.Enabled = false;

        // Run remaining gameplay frames without heavy tracing
        nes.RunFrames(210);

        var gameplayPpuSummary = SummarizeRange(nes.PpuLog, preGameplay);
        int gameplayPpuCount = nes.PpuLog.Writes.Count - preGameplay;

        report.AppendLine("### Gameplay Phase");
        report.AppendLine();
        WritePpuSummary(report, gameplayPpuSummary, gameplayPpuCount);

        // Pattern table source analysis
        report.AppendLine("### Pattern Table Write Sources (CPU -> PPU)");
        report.AppendLine();
        report.AppendLine("| PPU Region | Write Count | Unique Source CPU Addresses |");
        report.AppendLine("|------------|-------------|---------------------------|");

        var patternWrites = nes.PpuLog.Writes
            .Where(w => w.Type == PpuWriteLog.WriteType.VramData && (w.PpuAddress & 0x3FFF) < 0x2000)
            .ToList();

        var patternRegions = patternWrites
            .GroupBy(w => (w.PpuAddress & 0x3FFF) >> 8)
            .OrderBy(g => g.Key);
        foreach (var region in patternRegions)
        {
            ushort regionStart = (ushort)(region.Key << 8);
            ushort regionEnd = (ushort)(regionStart + 0xFF);
            var sources = region.Where(w => w.SourceCpuAddress.HasValue)
                                .Select(w => w.SourceCpuAddress!.Value).Distinct().OrderBy(a => a).ToList();
            string srcStr = sources.Count > 0
                ? string.Join(", ", sources.Take(8).Select(a => $"${a:X4}")) + (sources.Count > 8 ? "..." : "")
                : "(none)";
            report.AppendLine($"| ${regionStart:X4}-${regionEnd:X4} | {region.Count()} | {srcStr} |");
        }
        report.AppendLine();

        // =====================================================================
        // 4. CALL GRAPH ANALYSIS
        // =====================================================================
        report.AppendLine("## 2. Call Graph Analysis");
        report.AppendLine();

        var callCounts = nes.CallGraph.CallCounts();
        var topCalls = callCounts.OrderByDescending(kv => kv.Value).Take(20).ToList();

        report.AppendLine("### Top 20 Most-Called Subroutines");
        report.AppendLine();
        report.AppendLine("| Rank | Address | Call Count |");
        report.AppendLine("|------|---------|------------|");
        for (int i = 0; i < topCalls.Count; i++)
            report.AppendLine($"| {i + 1} | ${topCalls[i].Key:X4} | {topCalls[i].Value} |");
        report.AppendLine();

        // NMI vector
        byte nmiLo = nes.Bus.Read(0xFFFA);
        byte nmiHi = nes.Bus.Read(0xFFFB);
        ushort nmiAddr = (ushort)(nmiLo | (nmiHi << 8));
        report.AppendLine($"### NMI Handler");
        report.AppendLine();
        report.AppendLine($"NMI vector ($FFFA/$FFFB) points to: **${nmiAddr:X4}**");
        report.AppendLine();

        var nmiCalls = nes.CallGraph.Calls
            .Where(c => c.CallerPC >= nmiAddr && c.CallerPC < (ushort)(nmiAddr + 0x100))
            .Select(c => c.TargetPC).Distinct().OrderBy(a => a).ToList();

        if (nmiCalls.Count > 0)
        {
            report.AppendLine("Subroutines called from NMI handler region:");
            report.AppendLine();
            foreach (var target in nmiCalls.Take(20))
            {
                int count = callCounts.GetValueOrDefault(target);
                report.AppendLine($"- ${target:X4} (called {count} times)");
            }
            report.AppendLine();
        }

        // RESET vector
        byte resetLo = nes.Bus.Read(0xFFFC);
        byte resetHi = nes.Bus.Read(0xFFFD);
        ushort resetAddr = (ushort)(resetLo | (resetHi << 8));
        report.AppendLine($"### Reset Vector");
        report.AppendLine();
        report.AppendLine($"Reset vector ($FFFC/$FFFD) points to: **${resetAddr:X4}**");
        report.AppendLine();

        // =====================================================================
        // 5. MEMORY MAP ANALYSIS
        // =====================================================================
        report.AppendLine("## 3. Memory Map Analysis");
        report.AppendLine();

        var zpAccesses = nes.MemoryWatch.Accesses
            .Where(a => a.Address <= 0xFF)
            .GroupBy(a => a.Address)
            .Select(g => new { Address = g.Key, Total = g.Count(), Reads = g.Count(a => !a.IsWrite), Writes = g.Count(a => a.IsWrite) })
            .OrderByDescending(x => x.Total)
            .Take(30)
            .ToList();

        report.AppendLine("### Top 30 Zero-Page Addresses by Access Count");
        report.AppendLine($"(sampled during 30-frame gameplay window)");
        report.AppendLine();
        report.AppendLine("| Address | Total | Reads | Writes | Likely Purpose |");
        report.AppendLine("|---------|-------|-------|--------|----------------|");
        foreach (var zp in zpAccesses)
        {
            string purpose = GuessZeroPagePurpose(zp.Address);
            report.AppendLine($"| ${zp.Address:X2} | {zp.Total} | {zp.Reads} | {zp.Writes} | {purpose} |");
        }
        report.AppendLine();

        var oamWrites = nes.MemoryWatch.Accesses
            .Count(a => a.Address >= 0x0200 && a.Address <= 0x02FF && a.IsWrite);
        report.AppendLine($"### OAM Shadow ($0200-$02FF)");
        report.AppendLine();
        report.AppendLine($"Total writes (sampled window): {oamWrites}");
        report.AppendLine();

        var bufferAccesses = nes.MemoryWatch.Accesses
            .Where(a => a.Address >= 0x0300 && a.Address <= 0x03FF)
            .GroupBy(a => a.Address)
            .Select(g => new { Address = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(10)
            .ToList();
        if (bufferAccesses.Count > 0)
        {
            report.AppendLine("### Game Data Buffers ($0300-$03FF) - Top Accessed");
            report.AppendLine();
            report.AppendLine("| Address | Access Count |");
            report.AppendLine("|---------|-------------|");
            foreach (var ba in bufferAccesses)
                report.AppendLine($"| ${ba.Address:X4} | {ba.Count} |");
            report.AppendLine();
        }

        var sramAccesses = nes.MemoryWatch.Accesses
            .Where(a => a.Address >= 0x6000 && a.Address <= 0x60FF)
            .ToList();
        report.AppendLine($"### SRAM ($6000-$60FF)");
        report.AppendLine();
        report.AppendLine($"Total accesses (sampled window): {sramAccesses.Count} (reads: {sramAccesses.Count(a => !a.IsWrite)}, writes: {sramAccesses.Count(a => a.IsWrite)})");
        report.AppendLine();

        // =====================================================================
        // 6. BANK SWITCHING ANALYSIS
        // =====================================================================
        report.AppendLine("## 4. Bank Switching Analysis");
        report.AppendLine();
        report.AppendLine($"Final mapper state:");
        report.AppendLine();
        if (nes.Mapper is Mmc1Mapper mmc1)
        {
            report.AppendLine($"- Control register: ${mmc1.Control:X2} (PRG mode: {(mmc1.Control >> 2) & 3}, CHR mode: {(mmc1.Control >> 4) & 1}, Mirroring: {mmc1.Control & 3})");
            report.AppendLine($"- PRG bank: {mmc1.PrgBank} (of {mmc1.PrgBankCount} banks)");
            report.AppendLine($"- CHR bank 0: {mmc1.ChrBank0}");
            report.AppendLine($"- CHR bank 1: {mmc1.ChrBank1}");
        }
        else
        {
            report.AppendLine($"- Mapper type: {nes.Mapper.GetType().Name}");
        }
        report.AppendLine();

        // Detect mapper writes from the sampled trace window
        var mapperWrites = nes.Trace.Entries
            .Where(e => e.Opcode == 0x8D || e.Opcode == 0x9D || e.Opcode == 0x99 || e.Opcode == 0x8E) // STA/STX abs variants
            .Where(e => e.Operand1.HasValue && e.Operand2.HasValue)
            .Select(e => new { e.Cycle, e.PC, Address = (ushort)(e.Operand1!.Value | (e.Operand2!.Value << 8)) })
            .Where(x => x.Address >= 0x8000)
            .ToList();

        report.AppendLine($"Mapper writes in sampled trace window: {mapperWrites.Count}");
        report.AppendLine();

        var mapperByReg = mapperWrites.GroupBy(w => (w.Address >> 13) & 3).OrderBy(g => g.Key);
        report.AppendLine("| MMC1 Register | Address Range | Write Count |");
        report.AppendLine("|---------------|---------------|-------------|");
        foreach (var g in mapperByReg)
        {
            string regName = g.Key switch
            {
                0 => "Control ($8000)",
                1 => "CHR Bank 0 ($A000)",
                2 => "CHR Bank 1 ($C000)",
                3 => "PRG Bank ($E000)",
                _ => "Unknown"
            };
            report.AppendLine($"| {regName} | ${(g.Key << 13) + 0x8000:X4}-${(g.Key << 13) + 0x9FFF:X4} | {g.Count()} |");
        }
        report.AppendLine();

        // Show unique caller PCs that triggered bank switches (PRG bank register)
        var prgBankCallers = mapperWrites
            .Where(w => ((w.Address >> 13) & 3) == 3)
            .Select(w => w.PC).Distinct().OrderBy(a => a).ToList();
        if (prgBankCallers.Count > 0)
        {
            report.AppendLine("PRG bank switch initiated from CPU addresses:");
            report.AppendLine();
            foreach (var pc in prgBankCallers)
                report.AppendLine($"- ${pc:X4}");
            report.AppendLine();
        }

        // =====================================================================
        // 7. SCREEN / LEVEL DATA ANALYSIS
        // =====================================================================
        report.AppendLine("## 5. Screen / Level Data Access Patterns");
        report.AppendLine();

        var nametableWrites = nes.PpuLog.Writes
            .Skip(preGameplay)
            .Where(w => w.Type == PpuWriteLog.WriteType.VramData)
            .Where(w => (w.PpuAddress & 0x3FFF) >= 0x2000 && (w.PpuAddress & 0x3FFF) < 0x3F00)
            .ToList();

        report.AppendLine($"### Nametable Writes During Gameplay");
        report.AppendLine();
        report.AppendLine($"Total nametable VRAM writes: {nametableWrites.Count}");
        report.AppendLine();

        var ntRegions = nametableWrites
            .GroupBy(w => (w.PpuAddress & 0x3FFF) >> 10)
            .OrderBy(g => g.Key);
        report.AppendLine("| Nametable | PPU Range | Write Count |");
        report.AppendLine("|-----------|-----------|-------------|");
        foreach (var g in ntRegions)
        {
            string ntName = g.Key switch
            {
                8 => "NT0 ($2000)",
                9 => "NT1 ($2400)",
                10 => "NT2 ($2800)",
                11 => "NT3 ($2C00)",
                _ => $"Other (${g.Key << 10:X4})"
            };
            report.AppendLine($"| {ntName} | ${(g.Key << 10):X4}-${((g.Key << 10) + 0x3FF):X4} | {g.Count()} |");
        }
        report.AppendLine();

        var ntSources = nametableWrites
            .Where(w => w.SourceCpuAddress.HasValue)
            .GroupBy(w => w.SourceCpuAddress!.Value)
            .OrderByDescending(g => g.Count())
            .Take(10)
            .ToList();
        if (ntSources.Count > 0)
        {
            report.AppendLine("### Top CPU Source Addresses for Nametable Data");
            report.AppendLine();
            report.AppendLine("| CPU Address | Write Count |");
            report.AppendLine("|-------------|-------------|");
            foreach (var src in ntSources)
                report.AppendLine($"| ${src.Key:X4} | {src.Count()} |");
            report.AppendLine();
        }

        report.AppendLine("### Execution Coverage (sampled 30-frame gameplay window)");
        report.AppendLine();
        var uniquePCs = nes.Trace.UniqueAddresses();
        report.AppendLine($"Total unique PC addresses executed: {uniquePCs.Count}");
        report.AppendLine($"Total trace entries: {nes.Trace.Entries.Count}");
        report.AppendLine();

        int switchablePCs = uniquePCs.Count(a => a >= 0x8000 && a < 0xC000);
        int fixedPCs = uniquePCs.Count(a => a >= 0xC000);
        int ramPCs = uniquePCs.Count(a => a < 0x800);
        report.AppendLine($"- Switchable bank ($8000-$BFFF): {switchablePCs} unique addresses");
        report.AppendLine($"- Fixed bank ($C000-$FFFF): {fixedPCs} unique addresses");
        report.AppendLine($"- RAM ($0000-$07FF): {ramPCs} unique addresses");
        report.AppendLine();

        // =====================================================================
        // Write output files
        // =====================================================================
        nes.PpuLog.SaveToFile(Path.Combine(outputDir, "ppu-writes.csv"));
        nes.CallGraph.SaveToFile(Path.Combine(outputDir, "call-graph.csv"));
        File.WriteAllText(Path.Combine(outputDir, "rom-analysis.md"), report.ToString());
    }

    private static void PressButton(Nes nes, byte button, int frames)
    {
        nes.Bus.ControllerState = button;
        nes.RunFrames(frames);
        nes.Bus.ControllerState = 0;
    }

    private static List<(ushort Start, ushort End, int Count)> SummarizeRange(PpuWriteLog log, int fromIndex)
    {
        var writes = log.Writes.Skip(fromIndex)
            .Where(w => w.Type == PpuWriteLog.WriteType.VramData || w.Type == PpuWriteLog.WriteType.PaletteData)
            .Select(w => w.PpuAddress).Distinct().OrderBy(a => a).ToList();
        if (writes.Count == 0) return new();

        var regions = new List<(ushort Start, ushort End, int Count)>();
        ushort regionStart = writes[0], prev = writes[0];
        int count = 1;
        for (int i = 1; i < writes.Count; i++)
        {
            if (writes[i] == prev + 1) { prev = writes[i]; count++; }
            else { regions.Add((regionStart, prev, count)); regionStart = writes[i]; prev = writes[i]; count = 1; }
        }
        regions.Add((regionStart, prev, count));
        return regions;
    }

    private static void WritePpuSummary(StringBuilder report,
        List<(ushort Start, ushort End, int Count)> regions, int totalWrites)
    {
        report.AppendLine($"Total PPU writes: {totalWrites}");
        report.AppendLine();
        if (regions.Count == 0)
        {
            report.AppendLine("(no VRAM/palette data writes)");
            report.AppendLine();
            return;
        }
        report.AppendLine("| PPU Region | Start | End | Bytes | Description |");
        report.AppendLine("|------------|-------|-----|-------|-------------|");
        foreach (var (start, end, cnt) in regions)
        {
            string desc = DescribePpuRegion(start);
            report.AppendLine($"| ${start:X4}-${end:X4} | ${start:X4} | ${end:X4} | {cnt} | {desc} |");
        }
        report.AppendLine();
    }

    private static string DescribePpuRegion(ushort addr)
    {
        addr &= 0x3FFF;
        if (addr < 0x1000) return "Pattern Table 0 (sprites/BG tiles)";
        if (addr < 0x2000) return "Pattern Table 1 (sprites/BG tiles)";
        if (addr < 0x2400) return "Nametable 0";
        if (addr < 0x2800) return "Nametable 1";
        if (addr < 0x2C00) return "Nametable 2";
        if (addr < 0x3000) return "Nametable 3";
        if (addr >= 0x3F00 && addr < 0x3F10) return "BG Palette";
        if (addr >= 0x3F10) return "Sprite Palette";
        return "Mirror / unused";
    }

    private static string GuessZeroPagePurpose(ushort addr)
    {
        return addr switch
        {
            0x00 => "General purpose / temp",
            0x01 => "General purpose / temp",
            0x02 => "Scroll direction / temp",
            0x10 => "NMI counter / frame flag",
            0x11 => "Game sub-state",
            0x12 => "Game mode",
            0x13 => "Game sub-mode",
            0x14 => "Frame counter",
            0x15 => "Controller 1 current",
            0x16 => "Controller 1 previous",
            0xEB => "Scroll X",
            0xEC => "Scroll Y",
            0xED => "Screen X position",
            0xEE => "Screen Y position",
            0xF5 => "PPU control shadow",
            0xF6 => "PPU mask shadow",
            0xFE => "Temp / pointer low",
            0xFF => "Temp / pointer high",
            _ when addr <= 0x0F => "Temp / scratch",
            _ when addr >= 0x60 && addr <= 0x6F => "Link state / inventory",
            _ when addr >= 0x80 && addr <= 0x9F => "Object / enemy state",
            _ => ""
        };
    }
}
