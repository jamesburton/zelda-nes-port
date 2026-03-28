// ZeldaDecoder/tests/NesEmulator.Tests/Memory/MemoryWatchTests.cs
using NesEmulator.Memory;
using FluentAssertions;

namespace NesEmulator.Tests.Memory;

public class MemoryWatchTests
{
    private readonly MemoryWatch _watch = new();

    [Fact]
    public void Watch_LogsWrite_WhenEnabled()
    {
        _watch.Watch(0x0300);
        _watch.Enabled = true;

        _watch.OnAccess(10, 0x0300, 0xAB, true, 0x8000);

        _watch.Accesses.Should().HaveCount(1);
        var entry = _watch.Accesses[0];
        entry.CpuCycle.Should().Be(10);
        entry.Address.Should().Be(0x0300);
        entry.Value.Should().Be(0xAB);
        entry.IsWrite.Should().BeTrue();
        entry.PC.Should().Be(0x8000);
    }

    [Fact]
    public void Watch_LogsRead_WhenEnabled()
    {
        _watch.Watch(0x0400);
        _watch.Enabled = true;

        _watch.OnAccess(20, 0x0400, 0x55, false, 0x9000);

        _watch.Accesses.Should().HaveCount(1);
        var entry = _watch.Accesses[0];
        entry.IsWrite.Should().BeFalse();
        entry.Value.Should().Be(0x55);
    }

    [Fact]
    public void Watch_DoesNotLog_WhenDisabled()
    {
        _watch.Watch(0x0300);
        _watch.Enabled = false;

        _watch.OnAccess(10, 0x0300, 0xAB, true, 0x8000);

        _watch.Accesses.Should().BeEmpty();
    }

    [Fact]
    public void Watch_DoesNotLog_UnwatchedAddress()
    {
        _watch.Watch(0x0300);
        _watch.Enabled = true;

        _watch.OnAccess(10, 0x0400, 0xAB, true, 0x8000); // different address

        _watch.Accesses.Should().BeEmpty();
    }

    [Fact]
    public void WatchRange_LogsAllAddressesInRange()
    {
        _watch.WatchRange(0x0010, 0x0012);
        _watch.Enabled = true;

        _watch.OnAccess(1, 0x0010, 0x01, false, 0x8000);
        _watch.OnAccess(2, 0x0011, 0x02, false, 0x8001);
        _watch.OnAccess(3, 0x0012, 0x03, false, 0x8002);
        _watch.OnAccess(4, 0x0013, 0x04, false, 0x8003); // outside range

        _watch.Accesses.Should().HaveCount(3);
    }

    [Fact]
    public void WritesTo_ReturnsOnlyWritesToAddress()
    {
        _watch.Watch(0x0300);
        _watch.Enabled = true;

        _watch.OnAccess(1, 0x0300, 0x01, true, 0x8000);
        _watch.OnAccess(2, 0x0300, 0x02, false, 0x8001);
        _watch.OnAccess(3, 0x0300, 0x03, true, 0x8002);

        _watch.WritesTo(0x0300).Should().HaveCount(2);
    }

    [Fact]
    public void ReadsFrom_ReturnsOnlyReadsFromAddress()
    {
        _watch.Watch(0x0300);
        _watch.Enabled = true;

        _watch.OnAccess(1, 0x0300, 0x01, true, 0x8000);
        _watch.OnAccess(2, 0x0300, 0x02, false, 0x8001);
        _watch.OnAccess(3, 0x0300, 0x03, false, 0x8002);

        _watch.ReadsFrom(0x0300).Should().HaveCount(2);
    }

    [Fact]
    public void ClearLog_RemovesAllAccesses()
    {
        _watch.Watch(0x0300);
        _watch.Enabled = true;
        _watch.OnAccess(1, 0x0300, 0x01, true, 0x8000);
        _watch.OnAccess(2, 0x0300, 0x02, true, 0x8001);

        _watch.ClearLog();

        _watch.Accesses.Should().BeEmpty();
    }

    [Fact]
    public void Unwatch_StopsLoggingForAddress()
    {
        _watch.Watch(0x0300);
        _watch.Enabled = true;
        _watch.OnAccess(1, 0x0300, 0x01, true, 0x8000);

        _watch.Unwatch(0x0300);
        _watch.OnAccess(2, 0x0300, 0x02, true, 0x8001);

        _watch.Accesses.Should().HaveCount(1);
    }
}
