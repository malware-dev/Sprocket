using Sprocket.Host.SpaceEngineers.Features.Sequences;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Running;
using Sprocket.Host.SpaceEngineers.Framework.Text;
using Xunit;

namespace Sprocket.Tests;

/// <summary>The line under a sequence's status says how many starts did not happen and why the last refused one was refused.</summary>
public class LastRunTextTests
{
    static string Said(int busy, int off, RunRefusal why, Sequence? held = null) =>
        NamedText.Plain(new LastRunText(new Automation().AddSequence((Trigger)null!)).Skips(new Texts(), busy, off, why, held));

    /// <summary>Each reason a start is refused is named, with one start said as one.</summary>
    [Theory]
    [InlineData(RunRefusal.SystemOff, "1 start refused while the logic system was switched off")]
    [InlineData(RunRefusal.InstallationOff, "1 start refused while the installation was switched off")]
    [InlineData(RunRefusal.Unpowered, "1 start refused while the programmable block had no power or was switched off")]
    [InlineData(RunRefusal.EmptySlot, "1 start refused while a slot it needs was empty")]
    [InlineData(RunRefusal.Uninstalled, "1 start refused while a mod it needs was missing")]
    public void EachReasonIsNamed(RunRefusal why, string said)
    {
        Assert.Equal(said, Said(0, 1, why));
    }

    /// <summary>Several refused starts name the reason of the last.</summary>
    [Fact]
    public void SeveralNameTheLast()
    {
        Assert.Equal("3 starts refused, the last while a slot it needs was empty", Said(0, 3, RunRefusal.EmptySlot));
    }

    /// <summary>Starts missed while running come first, and the refused ones follow without repeating the word.</summary>
    [Fact]
    public void MissedStartsComeFirst()
    {
        Assert.Equal("2 starts missed while running, 3 refused, the last while a slot it needs was empty", Said(2, 3, RunRefusal.EmptySlot));
        Assert.Equal("1 start missed while running, 1 refused while the logic system was switched off", Said(1, 1, RunRefusal.SystemOff));
    }

    /// <summary>A count whose reason is not known, such as one read from a save that holds no reason, is said without one.</summary>
    [Fact]
    public void AnUnknownReasonIsLeftOut()
    {
        Assert.Equal("1 start refused", Said(0, 1, RunRefusal.Unknown));
        Assert.Equal("2 starts missed while running, 4 refused", Said(2, 4, RunRefusal.Unknown));
    }

    /// <summary>The sequence that held the last missed start is named beside the missed starts, before the refused ones.</summary>
    [Fact]
    public void TheHolderIsNamedBesideTheMissedStarts()
    {
        var program = new Automation();
        var holder = program.AddSequence((Trigger)null!);
        holder.Name = "Purge";

        Assert.Equal("1 start missed while running, the last while \"Purge\" was running, 2 refused, the last while a slot it needs was empty",
            Said(1, 2, RunRefusal.EmptySlot, holder));
    }

    /// <summary>Nothing missed and nothing refused says nothing.</summary>
    [Fact]
    public void NothingSaysNothing()
    {
        Assert.Equal("", Said(0, 0, RunRefusal.Unknown));
    }
}
