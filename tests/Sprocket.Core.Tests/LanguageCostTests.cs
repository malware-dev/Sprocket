using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Running;
using Sprocket.Sim.Fakes;
using Xunit;

namespace Sprocket.Tests;

/// <summary>
/// Every trigger and step of the language allocates nothing on its repeating path: a trigger as it watches, and a step as
/// a sequence that holds it runs again and again. Counted apart from what the simulator's stand-ins for the game's blocks
/// allocate, which the game's own blocks do not.
/// </summary>
public class LanguageCostTests
{
    const int Doors = 10;
    // Long enough for every rota list a row uses to have taken a shift once, which makes its array once: a cost of settling
    // in, never of running again.
    const int Warm = 600;
    const int Ticks = 1000;

    // Two clocks of 60 and 90 ticks and runs of 200 meet on every rota slot they will use only after this long, a cost of
    // settling in; measured over long enough for each to start dozens of times.
    const int GroupWarm = 3000;
    const int GroupTicks = 4000;

    static readonly Values Store = new Values();

    readonly ITestOutputHelper _said;

    /// <summary>The tests, saying what they measured to <paramref name="said" />.</summary>
    public LanguageCostTests(ITestOutputHelper said)
    {
        _said = said;
    }

    static string Named()
    {
        var names = new List<string>();
        for (var i = 1; i <= Doors; i++)
            names.Add("door" + i);

        return "[ " + string.Join(", ", names) + " ]";
    }

    // The program: ten shut doors, a text panel, a seat out in space with no altitude, the system's states, the line given, two whens on the states a set step writes, a first sequence of the steps given, and a second
    // sequence for run and stop to name.
    static string Program(string line, string steps)
    {
        var text = "sprocket 3\n\n";
        for (var i = 1; i <= Doors; i++)
            text += "let door" + i + " = block 'Door/LargeBlockDoor' [ " + (1000 + i) + " ]\n";

        text += "let panel = block 'TextPanel/LargeTextPanel' [ 2000 ]\n";

        text += "let seat = block 'Cockpit/LargeBlockCockpitSeat' [ 3000 ]\n";

        text += "let plot = block 'FunctionalBlock/LargeBlockFarmPlot' [ 4000 ]\n";

        return text + "\nsystem \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as Works\n{\n"
            + "    let cycling = off\n"
            + "    let count = 0\n"
            + "    let label = \"\"\n"
            + "    let door = sprocket.door_status(closed)\n\n"
            + "    " + line + "\n\n"
            + "    sequence 1 {\n" + steps + "    }\n\n"
            + "    sequence 2 {\n        wait 600t\n    }\n}\n";
    }

    // The bytes the runner allocates of its own over the measured ticks, after it has settled, and how many questions it
    // asked the blocks.
    static long Measured(string line, string steps, out int asked, out Automation program, out AutomationRunner runner)
    {
        var ship = new Rigged();
        for (var i = 1; i <= Doors; i++)
            ship.Door(1000 + i, "Door " + i);
        ship.Rig.TextPanel(2000, "Panel");
        ship.Rig.Cockpit(3000, "Seat");
        ship.Rig.FarmPlot(4000, "Plot");

        program = new Automation();
        Assert.Equal("", ProgramReader.Load(Program(line, steps), program, Store));
        runner = new AutomationRunner(program, ship.World);
        var frame = 0;
        for (; frame < Warm; frame++)
        {
            ship.Tick();
            runner.Tick(frame + 1);
        }

        long own = 0;
        asked = Pretend.Asked;
        var running = runner;
        for (var end = frame + Ticks; frame < end; frame++)
        {
            ship.Tick();
            var tick = frame + 1;
            own += StandInLedger.Own(() => running.Tick(tick));
        }

        asked = Pretend.Asked - asked;
        return own;
    }

    /// <summary>
    /// Two installations of one blueprint each joining text of their own allocate nothing as they run again and again: a join
    /// remembers what it last made on each installation, though the blueprint's expression is one.
    /// </summary>
    [Fact]
    public void TwoInstallationsJoiningTextAllocateNothing()
    {
        var ship = new Rigged();
        ship.Rig.TextPanel(2001, "Panel A");
        ship.Rig.TextPanel(2002, "Panel B");
        const string text = "sprocket 3\n\n"
            + "let panelA = block 'TextPanel/LargeTextPanel' [ 2001 ]\n"
            + "let panelB = block 'TextPanel/LargeTextPanel' [ 2002 ]\n\n"
            + "system blueprint \"5b7d9f1a-3c4e-4a6b-8d0f-2a4c6e8b0d25\" as Works.Sign\n{\n"
            + "    required slot panel expects TextPanel\n"
            + "    optional slot label expects text = \"A\"\n\n"
            + "    every 60t run 1\n\n"
            + "    sequence 1 {\n        call sprocket.show_text(label + \"!\") on [ panel ]\n    }\n}\n\n"
            + "instance 1 of Works.Sign {\n    panel = [ panelA ]\n}\n\n"
            + "instance 2 of Works.Sign {\n    panel = [ panelB ]\n    label = \"B\"\n}\n";
        var program = new Automation();
        Assert.Equal("", ProgramReader.Load(text, program, Store));
        var runner = new AutomationRunner(program, ship.World);
        var frame = 0;
        for (; frame < Warm; frame++)
        {
            ship.Tick();
            runner.Tick(frame + 1);
        }

        long own = 0;
        for (var end = frame + Ticks; frame < end; frame++)
        {
            ship.Tick();
            var tick = frame + 1;
            own += StandInLedger.Own(() => runner.Tick(tick));
        }

        var system = program.Systems[0];
        var fired = runner.Get(system.FindSequence(1)!, system.Uses[1])!.FiredCount;
        _said.WriteLine($"two installations joining text: {own} bytes of their own over {Ticks} ticks, the second run {fired} times");
        Assert.True(fired >= (Warm + Ticks) / 120, $"the second installation's sequence ran {fired} times");
        Assert.Equal(0, own);
    }

    /// <summary>
    /// Two sequences of a group started in turn, again and again, allocate nothing as they run: in an exclusive group, each
    /// rejected while the other runs; in a preemptive one, each stopping the other, and waiting for its finally where it has one.
    /// </summary>
    [Theory]
    [InlineData("exclusive", "")]
    [InlineData("preemptive", "")]
    [InlineData("preemptive", "        finally {\n            wait 10t\n            set cleaned to on\n        }\n")]
    public void AGroupStartedInTurnAllocatesNothing(string mode, string cleanup)
    {
        var ship = new Rigged();
        var text = "sprocket 3\n\n"
            + "system \"7c3e5a1b-9d2f-4b6a-8e0c-1f4a7d9b2e63\" as Works\n{\n"
            + "    let cleaned = off\n\n"
            + "    every 60t run 1\n"
            + "    every 90t run 2\n\n"
            + "    " + mode + " group Turns\n\n"
            + "    sequence 1 in Turns {\n        wait 200t\n" + cleanup + "    }\n\n"
            + "    sequence 2 in Turns {\n        wait 200t\n" + cleanup + "    }\n}\n";
        var program = new Automation();
        Assert.Equal("", ProgramReader.Load(text, program, Store));
        var runner = new AutomationRunner(program, ship.World);
        var frame = 0;
        for (; frame < GroupWarm; frame++)
        {
            ship.Tick();
            runner.Tick(frame + 1);
        }

        long own = 0;
        for (var end = frame + GroupTicks; frame < end; frame++)
        {
            ship.Tick();
            var tick = frame + 1;
            own += StandInLedger.Own(() => runner.Tick(tick));
        }

        var system = program.Systems[0];
        var first = runner.Get(system.FindSequence(1)!, system.Uses[0])!;
        var second = runner.Get(system.FindSequence(2)!, system.Uses[0])!;
        _said.WriteLine($"{mode} group, cleanup {cleanup.Length > 0}: {own} bytes of its own over {GroupTicks} ticks, started {first.FiredCount} and {second.FiredCount} times");
        Assert.True(first.FiredCount >= 5 && second.FiredCount >= 5, $"the sequences started {first.FiredCount} and {second.FiredCount} times");
        Assert.Equal(0, own);
    }

    /// <summary>A trigger watching blocks or a state that do not change, or a block with no answer, allocates nothing as it looks.</summary>
    [Theory]
    [InlineData("when any sprocket.status on DOORS == open then run 1")]
    [InlineData("when all sprocket.status on DOORS == open then run 1")]
    [InlineData("when sum sprocket.how_far_open on DOORS > 50 then run 1")]
    [InlineData("when any sprocket.how_far_open on DOORS > 50 every 30t then run 1")]
    [InlineData("whenever sprocket.finishes_opening on DOORS then run 1")]
    [InlineData("when cycling == on then run 1")]
    [InlineData("when any sprocket.status on DOORS == open or cycling then run 1")]
    [InlineData("when count + 1 > 3 then run 1")]
    [InlineData("when door == open then run 1")]
    [InlineData("when any sprocket.status on DOORS == door then run 1")]
    [InlineData("when altitude on [ seat ] < 1500 then run 1")]
    [InlineData("when max altitude on [ seat ] < 1500 then run 1")]
    [InlineData("when altitude on [ seat ] < 1500 or cycling then run 1")]
    [InlineData("when any sprocket.growth on [ plot ] == ready then run 1")]
    [InlineData("when any sprocket.text_shown on [ panel ] == \"Shut\" then run 1")]
    public void AWatchingTriggerAllocatesNothing(string line)
    {
        line = line.Replace("DOORS", Named());
        var own = Measured(line, "        wait 1t\n", out var asked, out _, out _);

        _said.WriteLine($"{line}: {own} bytes of its own over {Ticks} ticks, {asked} questions to the blocks");
        Assert.Equal(0, own);
    }

    /// <summary>
    /// A step in a sequence an every runs again and again allocates nothing as it runs, and nothing as it waits; a run that
    /// outlasts the every's turn is skipped once, as a busy sequence is.
    /// </summary>
    [Theory]
    [InlineData("wait 10t")]
    [InlineData("wait count * 1t + 5t")]
    [InlineData("call sprocket.open on [ door1 ]")]
    [InlineData("call sprocket.open on [ door1 ]\n        await\n        call sprocket.close on [ door1 ]\n        await")]
    [InlineData("set cycling to on")]
    [InlineData("set cycling to count > 3")]
    [InlineData("set count to clamp(count + 1, 0, 5) + sign(count) + abs(min(count, 3) - max(count, 1))")]
    [InlineData("set count to round(sqrt(count + 4) * 2, 0) + floor(pow(count, 0.5)) - ceil(exp(1))")]
    [InlineData("set count to round(log(count + 1) + log10(count + 10), 0)")]
    [InlineData("set count to round(sin(count * 10) + cos(count) + tan(45) + asin(0.5) + acos(0.5) + atan(count) + atan2(1, count + 1), 0)")]
    [InlineData("call sprocket.show_text(\"Shut\") on [ panel ]")]
    [InlineData("call sprocket.show_text(\"Count: \" + count) on [ panel ]")]
    [InlineData("call sprocket.show_text(count) on [ panel ]")]
    [InlineData("call sprocket.show_text(cycling) on [ panel ]")]
    [InlineData("call sprocket.show_text(format(count, 2)) on [ panel ]")]
    [InlineData("call sprocket.show_text(\"Door: \" + sprocket.status on [ door1 ]) on [ panel ]")]
    [InlineData("set label to count")]
    [InlineData("set label to count + 1")]
    [InlineData("set door to closing\n        set door to closed")]
    [InlineData("if any sprocket.status on [ door1 ] == door then {\n            wait 1t\n        }")]
    [InlineData("if any sprocket.status on [ door1 ] == open then {\n            wait 1t\n        }")]
    [InlineData("if cycling or count > 1 then {\n            wait 1t\n        }\n        else {\n            wait 2t\n        }")]
    [InlineData("if sprocket.how_far_open on [ door1 ] > count + 1 then {\n            wait 1t\n        }")]
    [InlineData("set count to round(sum sprocket.how_far_open on [ door1, door2 ], 0)")]
    [InlineData("run 2")]
    [InlineData("run 2\n        stop 2")]
    [InlineData("wait 1t\n        abort")]
    [InlineData("wait 1t\n        catch {\n            set cycling to on\n        }\n        finally {\n            set cycling to off\n        }")]
    public void ARepeatedStepAllocatesNothing(string steps)
    {
        var own = Measured("every 60t run 1", "        " + steps + "\n", out _, out var program, out var runner);

        var system = program.Systems[0];
        var fired = runner.Get(system.FindSequence(1)!, system.Uses[0])!.FiredCount;
        _said.WriteLine($"{steps.Replace("\n", " ")}: {own} bytes of its own over {Ticks} ticks, run {fired} times");
        Assert.True(fired >= (Warm + Ticks) / 120, $"the sequence ran {fired} times");
        Assert.Equal(0, own);
    }

    /// <summary>A step held for a block's answer, an altitude out in space, allocates nothing as it looks again and again.</summary>
    [Theory]
    [InlineData("if altitude(wait) on [ seat ] < 1500 then {\n            wait 1t\n        }")]
    [InlineData("set cycling to altitude(wait) on [ seat ] < 1500")]
    [InlineData("call sprocket.show_text(\"Altitude: \" + altitude(wait) on [ seat ]) on [ panel ]")]
    public void AStepHeldForAnAnswerAllocatesNothing(string steps)
    {
        var own = Measured("every 60t run 1", "        " + steps + "\n", out _, out var program, out var runner);

        var system = program.Systems[0];
        var run = runner.Get(system.FindSequence(1)!, system.Uses[0])!;
        _said.WriteLine($"{steps.Replace("\n", " ")}: {own} bytes of its own over {Ticks} ticks, held for {run.FiredCount} run");
        Assert.Equal(SequenceProblem.AwaitingAnswer, SequenceSummary.Fault(run).Problem);
        Assert.Equal(0, own);
    }
}
