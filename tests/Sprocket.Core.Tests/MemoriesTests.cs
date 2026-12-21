using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Storage.Memory;
using Sprocket.Sim.Machine;
using Xunit;

namespace Sprocket.Tests;

/// <summary>What the world remembers of the runtime is read whole as it loads, and what will not read is started afresh.</summary>
public class MemoriesTests
{
    /// <summary>A state that will not read says why, gives a fresh memory on a clock started from the game's time, and the next save writes over it.</summary>
    [Fact]
    public void AStateThatWillNotReadStartsAfresh()
    {
        var memories = new Memories(new ProtoBinary());

        memories.Read("this is no state", 100, 5000);

        Assert.Contains("would not read, and starts afresh", memories.Trouble);
        Assert.Empty(memories.Claim(42).Runs);
        Assert.Equal(5000, memories.Now(100));

        var written = memories.Write(110, new List<ConstructMemory>());
        Assert.NotEqual("this is no state", written);
        Assert.Equal(5010, new ProtoBinary().Unpack<WorldMemory>(written).Clock);
    }

    /// <summary>A world with no clock stored starts it from the game's time.</summary>
    [Fact]
    public void AWorldWithNoClockStartsItFromTheGameTime()
    {
        var memories = new Memories(new ProtoBinary());

        memories.Read(null, 30, 7_000_000_000L);

        Assert.Equal(7_000_000_000L, memories.Now(30));
        Assert.Equal(7_000_000_001L, memories.Now(31));
    }

    /// <summary>A save from the 32-bit clock comes back on a clock started from the game's time, its ticks as far from it as they were.</summary>
    [Fact]
    public void AnOldSaveComesBackOnTheGameTime()
    {
        var binary = new ProtoBinary();
        var construct = new ConstructMemory { Storage = Storage };
        construct.Runs.Add(new RunMemory
        {
            LookedInt32 = 990, LastFiredInt32 = 900, LastSkippedInt32 = -1, WaitUntilInt32 = 5000, WaitTicks = 300,
            Busy = new ShiftMemory { Once = true }
        });
        var world = new WorldMemory { ClockInt32 = 1000 };
        world.Constructs.Add(construct);

        var memories = new Memories(binary);
        memories.Read(binary.Pack(world), 0, 7_000_000_000L);

        var claimed = memories.Claim(Storage).Runs[0];
        Assert.Equal(7_000_000_000L, memories.Now(0));
        Assert.Equal(7_000_000_000L - 10, claimed.Looked);
        Assert.Equal(7_000_000_000L - 100, claimed.LastFired);
        Assert.Equal(7_000_000_000L + 300, claimed.WaitUntil);
        Assert.Equal(7_000_000_000L + 1, claimed.Busy.At);
    }

    /// <summary>The clock counts on through the game's frame counter wrapping past its 32 bits, one tick a frame.</summary>
    [Fact]
    public void TheClockCountsOnAcrossTheGameCounterWrapping()
    {
        var memories = new Memories(new ProtoBinary());
        memories.Read(null, int.MaxValue - 1, 0);
        var start = memories.Now(int.MaxValue - 1);

        Assert.Equal(start + 1, memories.Now(int.MaxValue));
        Assert.Equal(start + 2, memories.Now(int.MinValue));
        Assert.Equal(start + 5, memories.Now(int.MinValue + 3));
    }

    /// <summary>A frame before the last one asked leaves the clock where it is.</summary>
    [Fact]
    public void TheClockNeverGoesBack()
    {
        var memories = new Memories(new ProtoBinary());
        memories.Read(null, 100, 100);

        Assert.Equal(150, memories.Now(150));
        Assert.Equal(150, memories.Now(40));
        Assert.Equal(151, memories.Now(41));
    }

    /// <summary>A clock past 32 bits is saved whole and carried on from after a load.</summary>
    [Fact]
    public void AClockPastThirtyTwoBitsCarriesOnAfterALoad()
    {
        var binary = new ProtoBinary();
        var saved = binary.Pack(new WorldMemory { Clock = 5_000_000_000L });

        var memories = new Memories(binary);
        memories.Read(saved, 7, 0);

        Assert.Equal(5_000_000_000L, memories.Now(7));
        Assert.Equal(5_000_000_010L, memories.Now(17));
        Assert.Equal(5_000_000_010L, binary.Unpack<WorldMemory>(memories.Write(17, new List<ConstructMemory>())).Clock);
    }

    /// <summary>A save from the 32-bit clock keeps how far each of its ticks was from its clock.</summary>
    [Fact]
    public void AnOldSaveKeepsItsTicksWhereTheyWere()
    {
        var run = new RunMemory { WaitTicks = 60, WaitUntilInt32 = 1030, LookedInt32 = 990, HoldSinceInt32 = 980, LastFiredInt32 = 900, LastSkippedInt32 = -1 };
        var memories = Loaded(1000, run);

        var now = memories.Now(0);
        var claimed = memories.Claim(Storage).Runs[0];
        Assert.Equal(30, claimed.WaitUntil - now);
        Assert.Equal(-10, claimed.Looked - now);
        Assert.Equal(-20, claimed.HoldSince - now);
        Assert.Equal(-100, claimed.LastFired - now);
        Assert.Equal(-1, claimed.LastSkipped);
    }

    /// <summary>
    /// A save whose 32-bit clock had gone negative comes back on a clock at nought or above, with each tick as far from it
    /// as it was and each mark of never still a mark.
    /// </summary>
    [Fact]
    public void AnOldSaveWithANegativeClockComesBackOnAClockAtNoughtOrAbove()
    {
        const int clock = -2111179044;
        var run = new RunMemory { WaitTicks = 90, WaitUntilInt32 = clock + 90, LookedInt32 = clock, LastFiredInt32 = clock - 44, LastSkippedInt32 = -1 };
        run.Acts.Add(new ActMemory { Seen = new ReaderMemory { FrameInt32 = int.MinValue } });
        var memories = Loaded(clock, run);

        var now = memories.Now(0);
        var claimed = memories.Claim(Storage).Runs[0];
        Assert.True(now >= 0);
        Assert.Equal(90, claimed.WaitUntil - now);
        Assert.Equal(0, claimed.Looked - now);
        Assert.Equal(-44, claimed.LastFired - now);
        Assert.Equal(-1, claimed.LastSkipped);
        Assert.False(claimed.Acts[0].Seen.Seen);
    }

    /// <summary>
    /// Every other tick of an old save keeps how far it was from its clock too: a timer's due tick, a shift's, what a reader
    /// saw, when a player last looked at the shares and when a share changed.
    /// </summary>
    [Fact]
    public void AnOldSaveKeepsEveryOtherTickWhereItWas()
    {
        var binary = new ProtoBinary();
        var construct = new ConstructMemory { Storage = Storage };
        var watch = new WatchMemory { DueInt32 = 1500, Shift = new ShiftMemory { Once = true } };
        var reading = new ReadingMemory { Seen = new ReaderMemory { FrameInt32 = 950 } };
        watch.Readings.Add(reading);
        construct.Watches.Add(watch);
        var world = new WorldMemory { ClockInt32 = 1000 };
        world.Constructs.Add(construct);
        world.Players.Add(new PlayerMemory { Player = 5, SawSharesInt32 = 800 });
        world.Shares.Add(new SharedBlueprint { Sharer = 5, ChangedInt32 = 900 });

        var memories = new Memories(binary);
        memories.Read(binary.Pack(world), 0, 0);
        var now = memories.Now(0);
        var claimed = memories.Claim(Storage).Watches[0];

        Assert.Equal(500, claimed.Due - now);
        Assert.Equal(1, claimed.Shift.At - now);
        Assert.Equal(-50, claimed.Readings[0].Seen.Frame - now);
        Assert.Equal(-200, memories.Player(5).SawShares - now);
        Assert.Equal(-100, memories.Shares[0].Changed - now);
    }

    /// <summary>
    /// A save whose 32-bit clock had wrapped keeps the ticks written before the wrap behind its clock, as far as the 32-bit
    /// difference says.
    /// </summary>
    [Fact]
    public void AnOldSaveKeepsTicksFromBeforeTheWrapBehindItsClock()
    {
        const int clock = int.MinValue + 5;
        var run = new RunMemory { LastFiredInt32 = int.MaxValue - 4, LookedInt32 = clock, LastSkippedInt32 = -1 };
        var memories = Loaded(clock, run);

        var now = memories.Now(0);
        var claimed = memories.Claim(Storage).Runs[0];
        Assert.Equal(-10, claimed.LastFired - now);
        Assert.Equal(0, claimed.Looked - now);
    }

    /// <summary>A wait in an old save pinned further off than its whole length ends no later than its whole length from the load.</summary>
    [Fact]
    public void AnOldWaitEndsNoLaterThanItsWholeLength()
    {
        var run = new RunMemory { WaitTicks = 60, WaitUntilInt32 = 900000 };
        var memories = Loaded(1000, run);

        Assert.Equal(60, memories.Claim(Storage).Runs[0].WaitUntil - memories.Now(0));
    }

    const long Storage = 42;

    /// <summary>A world saved by the 32-bit clock at <paramref name="clock" />, holding <paramref name="run" />, loaded on the game's frame nought.</summary>
    static Memories Loaded(int clock, RunMemory run)
    {
        var binary = new ProtoBinary();
        var construct = new ConstructMemory { Storage = Storage };
        construct.Runs.Add(run);
        var world = new WorldMemory { ClockInt32 = clock };
        world.Constructs.Add(construct);

        var memories = new Memories(binary);
        memories.Read(binary.Pack(world), 0, 0);
        Assert.Equal("", memories.Trouble);
        return memories;
    }
}
