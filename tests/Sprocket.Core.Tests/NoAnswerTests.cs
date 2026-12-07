using Sprocket.Host.SpaceEngineers.Framework.Language.Format;
using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Running;
using Xunit;

namespace Sprocket.Tests;

/// <summary>A value a block has no answer for, such as an altitude near no planet, fails the step that reads it and keeps a trigger from firing.</summary>
public class NoAnswerTests
{
    const string Identity = "6c1e8a3f-2b7d-4f9a-8e05-1d3c5b7a9e24";

    static readonly Values Store = new Values();

    // A seat on block 1, with a state set by the sequence's steps.
    static string Program(string trigger, string steps) =>
        ScriptFormat.Line + "\n\n"
        + "let seat = block 'Cockpit/LargeBlockCockpitSeat' [ 1 ]\n\n"
        + "system \"" + Identity + "\" as Works\n{\n"
        + "    let hit = off\n\n"
        + (trigger.Length > 0 ? "    " + trigger + "\n\n" : "")
        + "    sequence 1 {\n" + steps + "    }\n}\n";

    static Automation Read(string text)
    {
        var program = new Automation();
        Assert.Equal("", ProgramReader.Load(text, program, Store));
        return program;
    }

    // Runs the program on ship for ticks, and returns the runner.
    static AutomationRunner Run(Automation program, Rigged ship, int ticks)
    {
        var runner = new AutomationRunner(program, ship.World);
        for (var frame = 1; frame <= ticks; frame++)
        {
            ship.Tick();
            runner.Tick(frame);
        }

        return runner;
    }

    /// <summary>A when comparing an altitude never fires while the seat is near no planet, and fires once it comes low near one.</summary>
    [Fact]
    public void AWhenOnAValueWithNoAnswerDoesNotFire()
    {
        var ship = new Rigged();
        var seat = ship.Rig.Cockpit(1, "Seat");
        var program = Read(Program("when altitude on [ seat ] < 1500 then run 1", "        set hit to on\n"));
        var runner = Run(program, ship, 30);
        var sequence = program.Systems[0].FindSequence(1)!;
        Assert.Equal(0, runner.Get(sequence)!.FiredCount);

        seat.Altitude = 1000;
        for (var frame = 31; frame <= 60; frame++)
        {
            ship.Tick();
            runner.Tick(frame);
        }

        Assert.Equal(1, runner.Get(sequence)!.FiredCount);
    }

    /// <summary>A step meeting no answer, where the reading says nothing of waiting, ends the run and switches the logic system off.</summary>
    [Fact]
    public void AStepMeetingNoAnswerSwitchesItsSystemOff()
    {
        var ship = new Rigged();
        ship.Rig.Cockpit(1, "Seat");
        var program = Read(Program("every 10t run 1", "        if altitude on [ seat ] < 1500 then {\n            set hit to on\n        }\n"));
        Run(program, ship, 60);
        var system = program.Systems[0];
        Assert.False(system.Enabled);
        Assert.Equal(SequenceProblem.NoAnswer, system.Halt!.Problem);
    }

    /// <summary>
    /// A step reading an altitude told to wait for an answer holds there while the seat is near no planet, naming the seat, and
    /// goes on once it has an altitude, the logic system switched on throughout.
    /// </summary>
    [Theory]
    [InlineData("        if altitude(wait) on [ seat ] < 1500 then {\n            set hit to on\n        }\n")]
    [InlineData("        if all sea_level_altitude(wait) on [ seat ] < 1500 then {\n            set hit to on\n        }\n")]
    [InlineData("        set hit to altitude(wait) on [ seat ] < 1500\n")]
    [InlineData("        set hit to altitude(1) on [ seat ] < 1500\n")]
    public void AStepToldToWaitHoldsUntilThereIsAnAnswer(string steps)
    {
        var ship = new Rigged();
        var seat = ship.Rig.Cockpit(1, "Seat");
        var program = Read(Program("every 10t run 1", steps));
        var runner = Run(program, ship, 60);
        var system = program.Systems[0];
        var self = system.Uses[0];
        var run = runner.Get(system.FindSequence(1)!, self)!;
        var fault = SequenceSummary.Fault(run);
        Assert.True(system.Enabled);
        Assert.Equal(SequenceProblem.AwaitingAnswer, fault.Problem);
        Assert.Equal("Seat", fault.Which);
        Assert.Equal(1, run.FiredCount);
        Assert.Equal(Literal.Of(false), runner.States.Read(system, self, system.FindState("hit")!));

        seat.Altitude = 1000;
        seat.SeaLevel = 1000;
        for (var frame = 61; frame <= 120; frame++)
        {
            ship.Tick();
            runner.Tick(frame);
        }

        Assert.True(system.Enabled);
        Assert.Equal(Literal.Of(true), runner.States.Read(system, self, system.FindState("hit")!));
        Assert.False(SequenceSummary.Fault(run).Exists);
    }

    /// <summary>
    /// A step whose argument reads an altitude told to wait for an answer holds while the seat is near no planet, and is carried
    /// out once the seat has an altitude, with the altitude of that moment.
    /// </summary>
    [Fact]
    public void AnActionToldToWaitIsCarriedOutOnceThereIsAnAnswer()
    {
        var ship = new Rigged();
        var seat = ship.Rig.Cockpit(1, "Seat");
        var panel = ship.Rig.TextPanel(2, "Panel");
        var program = Read(ScriptFormat.Line + "\n\n"
            + "let seat = block 'Cockpit/LargeBlockCockpitSeat' [ 1 ]\n"
            + "let panel = block 'TextPanel/LargeTextPanel' [ 2 ]\n\n"
            + "system \"" + Identity + "\" as Works\n{\n"
            + "    sequence 1 {\n"
            + "        call sprocket.show_text(\"Waited: \" + altitude(wait) on [ seat ]) on [ panel ]\n"
            + "    }\n}\n");
        var runner = Run(program, ship, 1);
        var system = program.Systems[0];
        var run = runner.Get(system.FindSequence(1)!, system.Uses[0])!;
        runner.Call(system.FindSequence(1)!, system.Uses[0]);
        for (var frame = 2; frame <= 60; frame++)
        {
            ship.Tick();
            runner.Tick(frame);
        }

        Assert.Equal(SequenceProblem.AwaitingAnswer, SequenceSummary.Fault(run).Problem);
        Assert.Equal("", panel.Text);

        seat.Altitude = 1000;
        for (var frame = 61; frame <= 120; frame++)
        {
            ship.Tick();
            runner.Tick(frame);
        }

        Assert.Equal("Waited: 1000", panel.Text);
        Assert.NotEqual(SequenceProblem.AwaitingAnswer, SequenceSummary.Fault(run).Problem);
    }

    /// <summary>
    /// A sequence started again and again whose step waits for an answer goes on once there is one, whenever it comes between
    /// the looks and the starts.
    /// </summary>
    [Theory]
    [InlineData(61)]
    [InlineData(75)]
    [InlineData(90)]
    [InlineData(100)]
    [InlineData(119)]
    [InlineData(200)]
    [InlineData(333)]
    public void ARepeatedSequenceWaitingForAnAnswerGoesOnOnceThereIsOne(int answeredAt)
    {
        var ship = new Rigged();
        var seat = ship.Rig.Cockpit(1, "Seat");
        var panel = ship.Rig.TextPanel(2, "Panel");
        var program = Read(ScriptFormat.Line + "\n\n"
            + "let seat = block 'Cockpit/LargeBlockCockpitSeat' [ 1 ]\n"
            + "let panel = block 'TextPanel/LargeTextPanel' [ 2 ]\n\n"
            + "system \"" + Identity + "\" as Works\n{\n"
            + "    every 1s run 1\n\n"
            + "    sequence 1 {\n"
            + "        call sprocket.show_text(\"waiting\") on [ panel ]\n"
            + "        call sprocket.show_text(\"Waited: \" + altitude(wait) on [ seat ]) on [ panel ]\n"
            + "    }\n}\n");
        var runner = Run(program, ship, 1);
        for (var frame = 2; frame <= answeredAt + 180; frame++)
        {
            if (frame == answeredAt)
                seat.Altitude = 1000;

            ship.Tick();
            runner.Tick(frame);
        }

        Assert.Equal("Waited: 1000", panel.Text);
    }

    /// <summary>An if reading an altitude near no planet ends the run at its step and says so; asking near a planet first, it does not.</summary>
    [Theory]
    [InlineData("if altitude on [ seat ] < 1500 then {", true)]
    [InlineData("if all altitude on [ seat ] < 1500 then {", true)]
    [InlineData("if average altitude on [ seat ] < 1500 then {", true)]
    [InlineData("if altitude on [ seat ] - 100 > 0 then {", true)]
    [InlineData("if near_planet on [ seat ] and altitude on [ seat ] < 1500 then {", false)]
    public void AnIfReadingAValueWithNoAnswerFails(string step, bool fails)
    {
        var ship = new Rigged();
        ship.Rig.Cockpit(1, "Seat");
        var program = Read(Program("", "        " + step + "\n            set hit to on\n        }\n"));
        var runner = Run(program, ship, 2);
        var system = program.Systems[0];
        var self = system.Uses[0];
        var sequence = system.FindSequence(1)!;

        runner.Call(sequence, self, true);
        runner.Tick(3);
        runner.Tick(4);

        var fault = SequenceSummary.Fault(runner.Get(sequence, self)!);
        Assert.Equal(fails, fault.Problem == SequenceProblem.NoAnswer);
        Assert.Equal(Literal.Of(false), runner.States.Read(system, self, system.FindState("hit")!));
    }
}
