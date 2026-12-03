using Sprocket.Host.SpaceEngineers.Framework.Running;
using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Sim.Machine;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>
/// A program holding parts not given yet, <c>missing</c>, opens in the editor with each of its steps and triggers shown, says
/// the first unfinished one is missing something, and stops a run there.
/// </summary>
public class MissingPartsEditorTests
{
    const string Program = "sprocket 3 alpha 6\n\n"
        + "system \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as Airlock\n{\n"
        + "    let count = 0\n"
        + "    let label = text(missing)\n\n"
        + "    every missing run 1\n"
        + "    every 1s run missing\n"
        + "    when missing then run 1\n"
        + "    whenever missing then run 1\n\n"
        + "    sequence 1 {\n"
        + "        set count to count + 1\n"
        + "        wait missing * 2\n"
        + "        call missing on []\n"
        + "        set missing to 3\n"
        + "        run missing\n"
        + "        if count > missing then {\n"
        + "            set count to 0\n"
        + "        }\n"
        + "    }\n}\n";

    const string Unstarted = "sprocket 3 alpha 6\n\n"
        + "system \"5e7a9c1b-3d5f-4b7a-9c1e-3f5a7c9e1b37\" as Counter\n{\n"
        + "    let count = integer(missing)\n"
        + "    let lit = off\n\n"
        + "    when count > 2 then run 3\n\n"
        + "    sequence 1 {\n"
        + "        wait 1s\n"
        + "        set lit to count > 2\n"
        + "    }\n\n"
        + "    sequence 2 {\n"
        + "        set lit to on\n"
        + "    }\n\n"
        + "    sequence 3 {\n"
        + "        set lit to on\n"
        + "    }\n}\n";

    /// <summary>
    /// A state with no starting value yet holds only the sequences that read it, at the first step that does, naming the
    /// state; a sequence that never reads it is not held.
    /// </summary>
    [Fact]
    public void AStateWithNoStartHoldsOnlyTheSequencesReadingIt()
    {
        var screen = StateEditingTests.OnSequence(Unstarted, out var reading);
        var editor = screen.Editor;
        var system = editor.Program.Systems[0];

        var held = SequenceSummary.Checked(editor.World, editor.Runner.Bindings, reading, system.First);
        Assert.Equal(SequenceProblem.Unstarted, held.Problem);
        Assert.Equal(1, held.Step);
        Assert.Equal("This step reads \"count\", which has no starting value yet.", NamedText.Plain(SequenceText.Problem(editor.Texts, held, reading)));

        var other = system.FindSequence(2)!;
        Assert.NotEqual(SequenceProblem.Unstarted, SequenceSummary.Checked(editor.World, editor.Runner.Bindings, other, system.First).Problem);
    }

    /// <summary>A trigger that reads a state with no starting value yet holds the sequence it starts, at the trigger, naming the state.</summary>
    [Fact]
    public void ATriggerReadingAStateWithNoStartHoldsItsSequence()
    {
        var screen = StateEditingTests.OnSequence(Unstarted, out _);
        var editor = screen.Editor;
        var system = editor.Program.Systems[0];
        var started = system.FindSequence(3)!;

        var held = SequenceSummary.Checked(editor.World, editor.Runner.Bindings, started, system.First);
        Assert.Equal(SequenceProblem.Unstarted, held.Problem);
        Assert.Equal(SequenceFault.Trigger, held.Step);
        Assert.Equal("This trigger reads \"count\", which has no starting value yet.", NamedText.Plain(SequenceText.Problem(editor.Texts, held, started)));
    }

    /// <summary>The state's own row says it has no starting value yet, on a problem's ground.</summary>
    [Fact]
    public void TheStatesRowSaysItHasNoStart()
    {
        var screen = StateEditingTests.OnSystem(Unstarted, out _);
        var view = screen.Editor.PressTab(screen.Editor.Texts.SystemState);
        screen.Run(1);

        var rows = Target.Within(view).OfType<Features.States.StateRow>().ToList();
        Assert.Equal(screen.Editor.Texts.StateUnstarted, rows[0].Start.Text);
        Assert.True(rows[0].Unstarted);
        Assert.False(rows[1].Unstarted);
    }

    /// <summary>The program reads whole, every unfinished part included.</summary>
    [Fact]
    public void TheProgramReads()
    {
        var program = new Framework.Model.Automation();
        Assert.Equal("", Framework.Language.Reading.ProgramReader.Load(Program, program, new Framework.Model.Values()));
    }

    /// <summary>Every step opens on the sequence's page, and its check says the first is missing something.</summary>
    [Fact]
    public void EveryStepShowsAndTheSequenceSaysItIsMissingSomething()
    {
        var screen = StateEditingTests.OnSequence(Program, out var sequence);
        var editor = screen.Editor;
        Assert.True(editor.StepRows().Count >= 7, "a step is not shown");

        var system = editor.Program.Systems[0];
        var fault = SequenceSummary.Checked(editor.World, editor.Runner.Bindings, sequence, system.First);
        Assert.Equal(SequenceProblem.Unfilled, fault.Problem);
        Assert.Equal("This step is missing something it needs.", NamedText.Plain(SequenceText.Problem(editor.Texts, fault, sequence)));
    }

    /// <summary>Every trigger opens on the logic system's page.</summary>
    [Fact]
    public void EveryTriggerShows()
    {
        var screen = StateEditingTests.OnSystem(Program, out var system);
        Assert.Equal(4, system.Triggers.Count);
        screen.Run(2);
    }

    /// <summary>A run carries out the steps before the first unfinished one, and stops there: the count goes up once, and the step after the unfinished one, which would set it back, is never reached.</summary>
    [Fact]
    public void ARunStopsAtTheFirstUnfinishedStep()
    {
        var screen = StateEditingTests.OnSequence(Program, out var sequence);
        var editor = screen.Editor;
        var system = editor.Program.Systems[0];
        editor.SwitchSystem(system, true);
        editor.Runner.Call(sequence, system.First);
        screen.Run(120);

        Assert.Equal(1L, editor.Runner.States.Read(system, system.First, system.FindState("count")!).Integer);
    }

    /// <summary>
    /// The builder left with an empty place stores what it holds as the editor goes, <c>missing</c> in the empty place, and
    /// opens on it again with that place empty.
    /// </summary>
    [Fact]
    public void TheBuilderStoresItsExpressionWithMissingInItsEmptyPlace()
    {
        const string program = "sprocket 3 alpha 6\n\n"
            + "system \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as Airlock\n{\n"
            + "    let cycling = off\n"
            + "    let count = 0\n\n"
            + "    sequence 1 {\n"
            + "        if cycling or count > 2 then {\n"
            + "        }\n"
            + "    }\n}\n";
        var screen = StateEditingTests.OnSequence(program, out var sequence);
        var editor = screen.Editor;
        editor.PressStepSlot(0, 0);
        screen.Run(2);
        var draft = Assert.IsType<Features.Expressions.ExpressionPage>(editor.Current).Panel.Draft;
        draft.Remove(((Features.Expressions.DraftJoin)draft.Root).Parts[1]);
        screen.Run(2);

        editor.StoreUnfinished();
        screen.Run(2);

        Assert.Equal(1, editor.Depth);
        var condition = Assert.IsType<Framework.Model.ExpressionTest>(((Framework.Model.If)sequence.Steps[0]).Test).Condition;
        Assert.Equal("cycling or missing", condition.Written);

        editor.Push(new Features.Sequences.SequencePage(editor, sequence));
        screen.Run(1);
        editor.PressStepSlot(0, 0);
        screen.Run(2);
        var again = Assert.IsType<Features.Expressions.ExpressionPage>(editor.Current).Panel.Draft;
        Assert.IsType<Features.Expressions.DraftHole>(((Features.Expressions.DraftJoin)again.Root).Parts[1]);
    }

    /// <summary>
    /// Shift+Escape on the builder stores what it holds, <c>missing</c> in its empty place, and closes every page; Escape alone
    /// goes back a page as ever, leaving the if as it was.
    /// </summary>
    [Theory]
    [InlineData(true, "cycling or missing")]
    [InlineData(false, "cycling or count > 2")]
    public void ShiftEscapeStoresTheBuildersWorkAndEscapeGoesBack(bool shift, string stored)
    {
        const string program = "sprocket 3 alpha 6\n\n"
            + "system \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as Airlock\n{\n"
            + "    let cycling = off\n"
            + "    let count = 0\n\n"
            + "    sequence 1 {\n"
            + "        if cycling or count > 2 then {\n"
            + "        }\n"
            + "    }\n}\n";
        var screen = StateEditingTests.OnSequence(program, out var sequence);
        var editor = screen.Editor;
        editor.PressStepSlot(0, 0);
        screen.Run(2);
        var draft = Assert.IsType<Features.Expressions.ExpressionPage>(editor.Current).Panel.Draft;
        draft.Remove(((Features.Expressions.DraftJoin)draft.Root).Parts[1]);
        screen.Run(2);

        screen.Scene.Key(VRage.Input.MyKeys.Escape, shift, false);
        screen.Run(2);

        Assert.Equal(shift ? 1 : 2, editor.Depth);
        Assert.Equal(stored, Assert.IsType<Framework.Model.ExpressionTest>(((Framework.Model.If)sequence.Steps[0]).Test).Condition.Written);
    }

    /// <summary>
    /// Shift+Escape on the builder opened from a step's values panel stores what it holds through that panel, whole or with
    /// <c>missing</c> in its empty place, though the panel is not shown while the builder is open.
    /// </summary>
    [Theory]
    [InlineData(true, "'state 1' + 1")]
    [InlineData(false, "'state 1' + missing")]
    public void ShiftEscapeStoresTheBuildersWorkThroughThePanelItWasOpenedFrom(bool whole, string stored)
    {
        var screen = ExpressionEntryTests.OnNumberState(out var sequence);
        var giving = Assert.IsType<Features.Sequences.SequencePage>(screen.Editor.Current).Giving!;
        ExpressionEntryTests.Expression(screen, giving);
        ExpressionEntryTests.Fill(screen, whole);

        screen.Scene.Key(VRage.Input.MyKeys.Escape, true, false);
        screen.Run(2);

        Assert.Equal(1, screen.Editor.Depth);
        Assert.Equal(stored, Assert.IsType<Framework.Model.SetState>(sequence.Steps[0]).Expression?.Written);
    }

    /// <summary>A new step picked whole on the picker, Done not yet pressed, is added as the editor goes, as Done would add it.</summary>
    [Fact]
    public void ThePickerStoresAWholePick()
    {
        var screen = Screen.On(Rig.Demo());
        screen.Editor.NewButtonSystem("Airlock");
        screen.Run(2);
        screen.Editor.PressAdd("task");
        screen.Editor.PressBlock("Airlock Vent");
        screen.Editor.PressChoice("depressurizing");
        screen.Run(2);
        Assert.IsType<Features.Selector.PickPage>(screen.Editor.Current);

        screen.Editor.StoreUnfinished();
        screen.Run(2);

        Assert.Equal(1, screen.Editor.Depth);
        var step = Assert.IsType<Framework.Model.Act>(Assert.Single(screen.Editor.Program.Sequences[0].Steps));
        Assert.Equal("Depressurize", step.ActionId);
    }

    /// <summary>A new step with its block picked and nothing chosen to do to it yet is added as the editor goes, its member missing.</summary>
    [Fact]
    public void ThePickerStoresBlocksWithNothingToDoToThemYet()
    {
        var screen = Screen.On(Rig.Demo());
        screen.Editor.NewButtonSystem("Airlock");
        screen.Run(2);
        screen.Editor.PressAdd("task");
        screen.Editor.PressBlock("Airlock Vent");
        screen.Run(2);
        Assert.IsType<Features.Selector.PickPage>(screen.Editor.Current);

        screen.Editor.StoreUnfinished();
        screen.Run(2);

        Assert.Equal(1, screen.Editor.Depth);
        var step = Assert.IsType<Framework.Model.Act>(Assert.Single(screen.Editor.Program.Sequences[0].Steps));
        Assert.True(Framework.Model.MissingParts.In(step));
        Assert.Single(step.Targets);
        var saved = Framework.Language.Writing.ProgramWriter.Save(screen.Editor.Program, screen.Editor.World.Values);
        Assert.Contains("call missing on [", saved);
        Assert.Equal("", Framework.Language.Reading.ProgramReader.Load(saved, new Framework.Model.Automation(), screen.Editor.World.Values));

        // Opened again, the step's picker stands on its block, to be finished.
        screen.Editor.Push(new Features.Sequences.SequencePage(screen.Editor, screen.Editor.Program.Sequences[0]));
        screen.Run(2);
        screen.Editor.StepRows()[0].Slots[0].Opens!.Execute();
        screen.Run(2);
        Assert.IsType<Features.Selector.PickPage>(screen.Editor.Current);
        Assert.True(screen.Shows("depressurizing"), "the reopened picker offers nothing to do to the vent");
        screen.Editor.PressChoice("depressurizing");
        screen.Run(2);
        screen.Do("press", "toggle");
        screen.Editor.PressPrimary();
        screen.Run(2);
        Assert.Equal("Depressurize", Assert.IsType<Framework.Model.Act>(Assert.Single(screen.Editor.Program.Sequences[0].Steps)).ActionId);
    }

    /// <summary>
    /// A step's values panel left with a value that will not do as it stands stores the values as the editor goes, <c>missing</c> for that
    /// one, and the panel is put away.
    /// </summary>
    [Fact]
    public void TheValuesPanelStoresMissingForAValueThatWillNotDo()
    {
        var sim = Simulation.Fresh();
        sim.Machine.Piston(50, "Arm Piston");
        sim.Tick();
        const string program = "sprocket 3 alpha 6\n\n"
            + "let 'Arm Piston' = block 'ExtendedPistonBase/LargePistonBase' [ 50, [ (50 0 0) ], \"Arm Piston\" ]\n\n"
            + "system \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as Malware.Arm\n{\n"
            + "    sequence 1 {\n"
            + "        call sprocket.move_to(10, 0.3) on [ 'Arm Piston' ]\n"
            + "    }\n"
            + "}\n";
        Assert.Equal("", Framework.Language.Reading.ProgramReader.Load(program, sim.Editor.Program, sim.World.Values));
        var system = sim.Editor.Program.Systems[0];
        system.Enabled = false;
        sim.Editor.Program.Edited();
        sim.Editor.Invalidate();
        sim.Tick();
        var sequence = system.Sequences[0];
        var page = new Features.Sequences.SequencePage(sim.Editor, sequence);
        sim.Editor.Push(page);
        for (var i = 0; i < 5; i++)
            sim.Tick();

        sim.Editor.StepRows()[0].Slots.OfType<Framework.Ui.Parts.ArgumentsSlot>().Single(part => part.Holds == Framework.Ui.Parts.ArgumentRole.Options).Opens!.Execute();
        sim.Tick();
        sim.Tick();
        var giving = page.Giving!;
        giving.Form.Fields[0].Text = "far";
        sim.Tick();

        sim.Editor.StoreUnfinished();
        sim.Tick();
        sim.Tick();

        Assert.False(giving.IsOpen);
        var move = Assert.IsAssignableFrom<Framework.Model.Act>(Assert.Single(sequence.Steps));
        Assert.Equal("call sprocket.move_to(missing, 0.3) on [ 'Arm Piston' ]", Framework.Language.Writing.ProgramWriter.Save(sim.Editor.Program, sim.World.Values).Split('\n').Single(line => line.Contains("move_to")).Trim());
        Assert.True(Framework.Model.MissingParts.In(move));
    }

    /// <summary>A trigger holding a part not given yet never fires, where one given every part fires.</summary>
    [Theory]
    [InlineData("every 1s run 1", 5L)]
    [InlineData("every missing run 1", 0L)]
    [InlineData("every missing * 2 run 1", 0L)]
    [InlineData("when missing then run 1", 0L)]
    [InlineData("when (count == missing) then run 1", 0L)]
    [InlineData("whenever missing then run 1", 0L)]
    public void AnUnfinishedTriggerNeverFires(string trigger, long count)
    {
        var program = "sprocket 3 alpha 6\n\n"
            + "system \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as Airlock\n{\n"
            + "    let count = 0\n\n"
            + "    " + trigger + "\n\n"
            + "    sequence 1 {\n        set count to 5\n    }\n}\n";
        var screen = StateEditingTests.OnSequence(program, out _);
        var editor = screen.Editor;
        var system = editor.Program.Systems[0];
        editor.SwitchSystem(system, true);
        screen.Run(300);

        Assert.Equal(count, editor.Runner.States.Read(system, system.First, system.FindState("count")!).Integer);
    }

    /// <summary>A run that reaches any unfinished step stops there, without carrying it out or the step after it.</summary>
    [Theory]
    [InlineData("call missing on []")]
    [InlineData("set missing on [] to on")]
    [InlineData("set missing to 3")]
    [InlineData("run missing")]
    [InlineData("stop missing")]
    [InlineData("wait missing")]
    [InlineData("set count to missing")]
    [InlineData("if missing then {\n        }")]
    public void ARunNeverCarriesOutAnUnfinishedStep(string step)
    {
        var program = "sprocket 3 alpha 6\n\n"
            + "system \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as Airlock\n{\n"
            + "    let count = 0\n\n"
            + "    sequence 1 {\n        " + step + "\n        set count to 5\n    }\n}\n";
        var screen = StateEditingTests.OnSequence(program, out var sequence);
        var editor = screen.Editor;
        var system = editor.Program.Systems[0];
        editor.SwitchSystem(system, true);
        editor.Runner.Call(sequence, system.First);
        screen.Run(120);

        Assert.Equal(0L, editor.Runner.States.Read(system, system.First, system.FindState("count")!).Integer);
    }
}
