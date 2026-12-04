using Sprocket.Host.SpaceEngineers.Features.LogicSystems;
using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Sim.Machine;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>A trigger whose block has no answer for what it watches, such as an altitude with no planet near, says so on its row while that lasts.</summary>
public class UnansweredTriggerTests
{
    const string Waits = "\"Pilot Seat\" has no answer for this right now, so this waits until it has one.";

    // A pilot seat on block 30, watched by a when on its altitude, with the logic system's screen open.
    static Simulation Watching(string trigger, out Seat seat)
    {
        var sim = Simulation.Fresh();
        seat = sim.Machine.Cockpit(30, "Pilot Seat");
        sim.Tick();
        var program = "sprocket 3 alpha 7\n\n"
            + "let 'Pilot Seat' = block 'Cockpit/LargeBlockCockpitSeat' [ 30, [ (30 0 0) ], \"Pilot Seat\" ]\n\n"
            + "system \"5d2a7c1e-9b3f-4e6a-8d10-2f4c6e8a0b13\" as Lander\n{\n"
            + "    " + trigger + "\n\n"
            + "    sequence 1 {\n        wait 1s\n    }\n}\n";
        Assert.Equal("", ProgramReader.Load(program, sim.Editor.Program, sim.World.Values));
        var system = sim.Editor.Program.Systems[0];
        sim.Editor.Program.Edited();
        sim.Editor.Invalidate();
        sim.Tick();
        sim.Editor.Push(new LogicSystemPage(sim.Editor, system));
        for (var i = 0; i < 30; i++)
            sim.Tick();

        return sim;
    }

    /// <summary>A when on a block value, an expression and a sum each warn while the seat has no altitude, and stop once it has one.</summary>
    [Theory]
    [InlineData("when altitude on [ 'Pilot Seat' ] < 1500 then run 1")]
    [InlineData("when altitude on [ 'Pilot Seat' ] < 1500 or speed on [ 'Pilot Seat' ] > 50 then run 1")]
    [InlineData("when max altitude on [ 'Pilot Seat' ] < 1500 then run 1")]
    public void ATriggerWithNoAnswerSaysItWaits(string trigger)
    {
        var sim = Watching(trigger, out var seat);
        Assert.Equal(Waits, NamedText.Plain(sim.Editor.Triggers()[0].Problem));

        seat.Altitude = 3000;
        for (var i = 0; i < 30; i++)
            sim.Tick();

        Assert.Equal("", sim.Editor.Triggers()[0].Problem);
    }

    /// <summary>A when that asks near a planet first reads no altitude out in space, so it has nothing to warn of.</summary>
    [Fact]
    public void ATriggerAskingNearAPlanetFirstHasNothingToWarnOf()
    {
        var sim = Watching("when near_planet on [ 'Pilot Seat' ] and altitude on [ 'Pilot Seat' ] < 1500 then run 1", out _);
        Assert.Equal("", sim.Editor.Triggers()[0].Problem);
    }
}
