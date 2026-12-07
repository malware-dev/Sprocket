using Sprocket.Host.SpaceEngineers.Features.Expressions;
using Sprocket.Host.SpaceEngineers.Features.LogicSystems;
using Sprocket.Host.SpaceEngineers.Features.Sequences;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Host.SpaceEngineers.Framework.Language.Writing;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Sprocket.Sim.Machine;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>
/// Every value that offers Expression… under its mark takes an expression built on the expression page, and the program saved
/// holds it as the expression, read back as one.
/// </summary>
public class ExpressionEntryTests
{
    /// <summary>A wait's length built as an expression is saved as the expression.</summary>
    [Fact]
    public void AWaitsLengthIsBuiltAsAnExpression()
    {
        var sim = ExpressionEditorTests.Arm("wait 1s", out _, out var sequence);
        sim.Editor.StepRows()[0].Slots.OfType<DurationSlot>().Single().Opens!.Execute();
        sim.Tick();
        var panel = Assert.IsType<SequencePage>(sim.Editor.Current).Lengths!;
        panel.Mark.Command!.Execute();
        sim.Tick();
        sim.Editor.PressAnswer(sim.Editor.Texts.ValueExpression);
        sim.Tick();

        Build(sim, Times("Pause"));

        var wait = Assert.IsType<Wait>(Assert.Single(sequence.Steps));
        Assert.Equal("Pause * 2", wait.Expression?.Written);
        var read = Assert.IsType<Wait>(Assert.Single(Reloaded(sim).Systems[0].Sequences[0].Steps));
        Assert.Equal("Pause * 2", read.Expression?.Written);
        Assert.Contains("Pause × 2", sim.Editor.Screen.UndoText);
    }

    /// <summary>A clock's interval built as an expression is saved as the expression.</summary>
    [Fact]
    public void AClocksIntervalIsBuiltAsAnExpression()
    {
        var sim = ExpressionEditorTests.Loaded("every 1s run 1", out var system);
        sim.Editor.Triggers()[0].Starts.OfType<DurationSlot>().Single().Opens!.Execute();
        sim.Tick();
        var panel = Assert.IsType<LogicSystemPage>(sim.Editor.Current).Rate!;
        panel.Mark.Command!.Execute();
        sim.Tick();
        sim.Editor.PressAnswer(sim.Editor.Texts.ValueExpression);
        sim.Tick();

        Build(sim, Times("Pause"));

        var every = Assert.IsType<EveryTrigger>(Assert.Single(system.Triggers));
        Assert.Equal("Pause * 2", every.IntervalExpression?.Written);
        Assert.Equal("Pause * 2", Assert.IsType<EveryTrigger>(Assert.Single(Reloaded(sim).Systems[0].Triggers)).IntervalExpression?.Written);
    }

    /// <summary>What an if compares with, built as an expression, is saved as the expression.</summary>
    [Fact]
    public void WhatAnIfComparesWithIsBuiltAsAnExpression()
    {
        var sim = ExpressionEditorTests.Arm("if all sprocket.position on [ arm ] > 1 then {\n            wait 1s\n        }", out _, out var sequence);
        sim.Editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.Checked).Opens!.Execute();
        sim.Tick();
        var giving = Assert.IsType<SequencePage>(sim.Editor.Current).Giving!;
        Expression(sim, giving);

        Build(sim, Times("Reach"));
        giving.Done();
        sim.Tick();

        var test = sequence.Steps.OfType<If>().Single().Compared!;
        Assert.Equal("Reach * 2", test.Value.Tree?.Written);
        Assert.Equal("Reach * 2", Reloaded(sim).Systems[0].Sequences[0].Steps.OfType<If>().Single().Compared!.Value.Tree?.Written);
        var words = Framework.Text.SequenceText.Step(sim.Runner.Bindings, sequence, sequence.Steps[0], sequence.System.First, true, expression => ExpressionShown.Of(sim.Editor, sequence.System, expression));
        Assert.Contains("Reach × 2", words);
    }

    /// <summary>What a watcher compares with, built as an expression, is saved as the expression.</summary>
    [Fact]
    public void WhatAWatcherComparesWithIsBuiltAsAnExpression()
    {
        var sim = ExpressionEditorTests.Loaded("when all sprocket.position on [ arm ] > 1 then run 1", out var system);
        sim.Editor.Triggers()[0].Starts.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.Checked).Opens!.Execute();
        sim.Tick();
        var giving = Assert.IsType<LogicSystemPage>(sim.Editor.Current).Giving!;
        Expression(sim, giving);

        Build(sim, Times("Reach"));
        giving.Done();
        sim.Tick();

        var when = Assert.IsType<WhenTrigger>(Assert.Single(system.Triggers));
        Assert.Equal("Reach * 2", when.Value.Tree?.Written);
        Assert.Equal("Reach * 2", Assert.IsType<WhenTrigger>(Assert.Single(Reloaded(sim).Systems[0].Triggers)).Value.Tree?.Written);
    }

    /// <summary>What a step sets a state to, built as an expression, is offered last under its part and saved as the expression.</summary>
    [Fact]
    public void WhatAStateIsSetToIsBuiltAsAnExpression()
    {
        var sim = ExpressionEditorTests.Loaded("every 1s run 1", out var system);
        var sequence = system.Sequences[0];
        sequence.Steps.Add(new SetState { State = "lit", Value = Literal.Of(true) });
        sim.Editor.Program.Edited();
        sim.Editor.Invalidate();
        sim.Tick();
        sim.Editor.Push(new SequencePage(sim.Editor, sequence));
        for (var i = 0; i < 5; i++)
            sim.Tick();

        sim.Editor.StepRows()[1].Slots.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.NewValue).Opens!.Execute();
        sim.Tick();
        Assert.Equal(sim.Editor.Texts.ValueExpression, sim.Editor.Screen.Answers.Last().Text);
        sim.Editor.PressAnswer(sim.Editor.Texts.ValueExpression);
        sim.Tick();
        var stopped = new BlockReading(new Framework.Game.Members.MemberKey("sprocket", "stopped"), Combination.None, new List<Literal>(), new List<string> { "arm" });
        Build(sim, draft => draft.Fill((DraftHole)draft.Root, new DraftValue(stopped)));

        var set = Assert.IsType<SetState>(sequence.Steps[1]);
        Assert.Equal("sprocket.stopped on [ arm ]", set.Expression?.Written);
        Assert.Equal(set.Expression?.Written, Assert.IsType<SetState>(Reloaded(sim).Systems[0].Sequences[0].Steps[1]).Expression?.Written);
        Assert.DoesNotContain("sprocket.", sim.Editor.Screen.UndoText);
        Assert.Contains("arm", sim.Editor.Screen.UndoText);
        sim.Editor.Undo(system, sequence);
        Assert.Null(set.Expression);
        Assert.True(set.Value.Flag);
    }

    /// <summary>
    /// What a step sets a number state to, built as an expression from Expression… under the mark of its panel, comes back to
    /// that panel, which waits while the builder is open; the one value it asks given, the builder's Done saves it, with no Done
    /// left to press on the panel.
    /// </summary>
    [Fact]
    public void WhatANumberStateIsSetToIsBuiltFromItsPanel()
    {
        var screen = OnNumberState(out var sequence);
        var giving = Assert.IsType<SequencePage>(screen.Editor.Current).Giving!;
        Expression(screen, giving);
        Fill(screen, true);

        Assert.IsType<ExpressionPage>(screen.Editor.Current).Primary();
        screen.Run(2);
        Assert.False(giving.IsOpen, "the panel still waits for a Done");
        Assert.IsType<SequencePage>(screen.Editor.Current);

        Assert.Equal("'state 1' + 1", Assert.IsType<SetState>(sequence.Steps[0]).Expression?.Written);
    }

    /// <summary>
    /// The state a step sets to a calculation is changed in the menu under it, which keeps the calculation for another state of
    /// the same type; the value, pressed, opens the builder on the calculation at once.
    /// </summary>
    [Fact]
    public void TheStateSetToACalculationIsChangedKeepingIt()
    {
        const string program = "sprocket 3 alpha 7\n\n"
            + "system \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as Airlock\n{\n"
            + "    let 'state 1' = 0\n"
            + "    let 'state 2' = 0\n\n"
            + "    sequence 1 {\n"
            + "        set 'state 1' to 'state 1' + 1\n"
            + "    }\n}\n";
        var screen = StateEditingTests.OnSequence(program, out var sequence);
        var editor = screen.Editor;
        editor.StepRows()[0].Slots.OfType<SystemStateSlot>().First().Opens!.Execute();
        screen.Run(2);
        editor.PressAnswer("state 2");
        screen.Run(2);

        var set = Assert.IsType<SetState>(sequence.Steps[0]);
        Assert.Equal("state 2", set.State);
        Assert.Equal("'state 1' + 1", set.Expression?.Written);

        editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.NewValue).Opens!.Execute();
        screen.Run(2);
        Assert.IsType<ExpressionPage>(editor.Current);
    }

    /// <summary>The value of a step setting an on or off state to a calculation, pressed, opens the builder on the calculation at once.</summary>
    [Fact]
    public void AFlagSetToACalculationOpensItsBuilder()
    {
        const string program = "sprocket 3 alpha 7\n\n"
            + "system \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as Airlock\n{\n"
            + "    let lit = off\n"
            + "    let count = 0\n\n"
            + "    sequence 1 {\n"
            + "        set lit to count > 2\n"
            + "    }\n}\n";
        var screen = StateEditingTests.OnSequence(program, out _);
        var editor = screen.Editor;
        editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.NewValue).Opens!.Execute();
        screen.Run(2);

        Assert.False(editor.Screen.HasQuestion);
        Assert.IsType<ExpressionPage>(editor.Current);
    }

    /// <summary>The value an if compares a state of a type with is offered in a menu ending in Expression…, which builds it on its page.</summary>
    [Fact]
    public void TheValueAnIfComparesWithIsBuiltFromItsMenu()
    {
        const string program = "sprocket 3 alpha 7\n\n"
            + "system \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as Airlock\n{\n"
            + "    type side = inside | outside\n\n"
            + "    let where = inside\n"
            + "    let there = outside\n\n"
            + "    sequence 1 {\n"
            + "        if where == inside then {\n"
            + "        }\n"
            + "    }\n}\n";
        var screen = StateEditingTests.OnSequence(program, out var sequence);
        var editor = screen.Editor;
        editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.Checked).Opens!.Execute();
        screen.Run(1);
        Assert.Equal(editor.Texts.ValueExpression, editor.Screen.Answers.Last().Text);

        editor.PressAnswer(editor.Texts.ValueExpression);
        screen.Run(2);
        var builder = Assert.IsType<ExpressionPage>(editor.Current);
        var draft = builder.Panel.Draft;
        if (!(draft.Root is DraftHole))
            draft.Remove(draft.Root);
        draft.Fill((DraftHole)draft.Root, new DraftValue(new Operand(Literal.Setting("there"))));
        screen.Run(2);
        Assert.True(builder.Panel.Reads, builder.Panel.Why);
        builder.Primary();
        screen.Run(2);

        var test = Assert.IsType<StateTest>(Assert.IsType<If>(sequence.Steps[0]).Test);
        Assert.False(test.Value.IsExpression, "a test of a state holds an expression, which no program can say");
        Assert.Contains("if where == there then {", ProgramWriter.Save(editor.Program, editor.World.Values));
    }

    /// <summary>A sequence setting the number state <c>'state 1'</c> to 0, open on its page as drawn in the game.</summary>
    internal static Screen OnNumberState(out Sequence sequence)
    {
        const string program = "sprocket 3 alpha 7\n\n"
            + "system \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as Airlock\n{\n"
            + "    let 'state 1' = 0\n\n"
            + "    sequence 1 {\n"
            + "        set 'state 1' to 0\n"
            + "    }\n}\n";
        var screen = StateEditingTests.OnSequence(program, out sequence);
        screen.Editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.NewValue).Opens!.Execute();
        screen.Run(1);
        return screen;
    }

    /// <summary>Presses Expression… under the mark of the first value <paramref name="giving" /> asks for, drawing each frame.</summary>
    internal static void Expression(Screen screen, ValuesQuestion giving)
    {
        giving.Form.MarkOf(0)!.Command!.Execute();
        screen.Run(1);
        screen.Editor.PressAnswer(screen.Editor.Texts.ValueExpression);
        screen.Run(2);
    }

    /// <summary>Builds <c>'state 1' + 1</c> on the expression page open, its 1 left out where <paramref name="whole" /> is false.</summary>
    internal static void Fill(Screen screen, bool whole)
    {
        var draft = Assert.IsType<ExpressionPage>(screen.Editor.Current).Panel.Draft;
        if (!(draft.Root is DraftHole))
            draft.Remove(draft.Root);

        draft.Fill((DraftHole)draft.Root, new DraftJoin(JoinKind.Add));
        draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[0], new DraftValue(new Operand(Literal.Setting("state 1"))));
        if (whole)
            draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[1], new DraftValue(new Operand(Literal.Of(1L))));
        screen.Run(2);
    }

    /// <summary>A text calculated for a panel shows on the panel as what it comes to once the step runs.</summary>
    [Fact]
    public void ATextCalculatedForAPanelShowsWhatItComesTo()
    {
        var sim = Simulation.Fresh();
        var board = sim.Machine.TextPanel(60, "Board");
        sim.Tick();
        var program = "sprocket 3 alpha 1\n\n"
            + "let 'Board' = block 'TextPanel/LargeTextPanel' [ 60, [ (60 0 0) ], \"Board\" ]\n\n"
            + "system blueprint \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as Malware.Sign\n{\n"
            + "    required slot board expects sprocket.screen\n"
            + "    optional slot Reach expects real = 5\n\n"
            + "    sequence 1 {\n        call sprocket.show_text(\"Shut\") on [ board ]\n    }\n}\n\n"
            + "instance 1 of \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as 'Installation 1' {\n    board = [ sprocket.get_screen(1) on [ 'Board' ] ]\n}\n";
        Assert.Equal("", ProgramReader.Load(program, sim.Editor.Program, sim.World.Values));
        var system = sim.Editor.Program.Systems[0];
        var sequence = system.Sequences[0];
        system.Enabled = false;
        sim.Editor.Program.Edited();
        sim.Editor.Invalidate();
        sim.Tick();
        sim.Editor.Push(new SequencePage(sim.Editor, sequence));
        for (var i = 0; i < 5; i++)
            sim.Tick();

        sim.Editor.StepRows()[0].Slots.OfType<ActionSlot>().First().Opens!.Execute();
        sim.Tick();
        var form = sim.Editor.Pick().Arguments!.Form;
        form.MarkOf(0)!.Command!.Execute();
        sim.Tick();
        sim.Editor.PressAnswer(sim.Editor.Texts.ValueExpression);
        sim.Tick();
        Build(sim, draft =>
        {
            draft.Fill((DraftHole)draft.Root, new DraftJoin(JoinKind.Add));
            draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[0], new DraftValue(new Operand(Literal.Of("Reach "))));
            draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[1], new DraftValue(new Operand(Literal.Setting("Reach"))));
        });
        sim.Editor.Current.Primary();
        sim.Tick();

        system.Enabled = true;
        sim.Editor.Program.Edited();
        for (var i = 0; i < 3; i++)
            sim.Tick();
        sim.Runner.Call(sequence, system.First);
        for (var i = 0; i < 5; i++)
            sim.Tick();

        Assert.Equal("Reach 5", board.Text);
    }

    /// <summary>
    /// The text a panel shows offers every state under its mark, a number state among them; one chosen is shown on the panel as
    /// its text once the step runs.
    /// </summary>
    [Fact]
    public void ANumberStateIsOfferedForAPanelsTextAndShownAsText()
    {
        var sim = Simulation.Fresh();
        var board = sim.Machine.TextPanel(60, "Board");
        sim.Tick();
        var program = "sprocket 3 alpha 7\n\n"
            + "let 'Board' = block 'TextPanel/LargeTextPanel' [ 60, [ (60 0 0) ], \"Board\" ]\n\n"
            + "system blueprint \"5f1d3b8a-2c6e-4a97-b0d4-8e3c1a9f6b25\" as Malware.Sign\n{\n"
            + "    required slot board expects sprocket.screen\n\n"
            + "    let count = 1250\n"
            + "    let label = \"Idle\"\n\n"
            + "    sequence 1 {\n        call sprocket.show_text(\"Shut\") on [ board ]\n    }\n}\n\n"
            + "instance 1 of \"5f1d3b8a-2c6e-4a97-b0d4-8e3c1a9f6b25\" as 'Installation 1' {\n    board = [ sprocket.get_screen(1) on [ 'Board' ] ]\n}\n";
        Assert.Equal("", ProgramReader.Load(program, sim.Editor.Program, sim.World.Values));
        var system = sim.Editor.Program.Systems[0];
        var sequence = system.Sequences[0];
        system.Enabled = false;
        sim.Editor.Program.Edited();
        sim.Editor.Invalidate();
        sim.Tick();
        sim.Editor.Push(new SequencePage(sim.Editor, sequence));
        for (var i = 0; i < 5; i++)
            sim.Tick();

        sim.Editor.StepRows()[0].Slots.OfType<ActionSlot>().First().Opens!.Execute();
        sim.Tick();
        var form = sim.Editor.Pick().Arguments!.Form;
        form.MarkOf(0)!.Command!.Execute();
        sim.Tick();
        var states = sim.Editor.Screen.Answers.Single(answer => answer.Text == sim.Editor.Texts.ValueState).Within.Where(answer => answer.Mark == Symbols.State).ToList();
        Assert.Equal(new[] { "count", "label" }, states.Select(answer => answer.Text).ToArray());
        states[0].Command!.Execute();
        sim.Tick();
        sim.Editor.Current.Primary();
        sim.Tick();

        system.Enabled = true;
        sim.Editor.Program.Edited();
        for (var i = 0; i < 3; i++)
            sim.Tick();
        sim.Runner.Call(sequence, system.First);
        for (var i = 0; i < 5; i++)
            sim.Tick();

        Assert.Equal("1250", board.Text);
    }

    /// <summary>A text built of words around the average of some pistons' position shows on the panel as what it comes to once the step runs, and is saved as the expression.</summary>
    [Fact]
    public void ATextAroundAReadingShowsWhatItComesTo()
    {
        var sim = Simulation.Fresh();
        var board = sim.Machine.TextPanel(60, "Board");
        sim.Machine.Piston(61, "Arm Piston");
        sim.Tick();
        var program = "sprocket 3 alpha 1\n\n"
            + "let 'Board' = block 'TextPanel/LargeTextPanel' [ 60, [ (60 0 0) ], \"Board\" ]\n"
            + "let 'Arm Piston' = block 'ExtendedPistonBase/LargePistonBase' [ 61, [ (61 0 0) ], \"Arm Piston\" ]\n\n"
            + "system blueprint \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as Malware.Sign\n{\n"
            + "    required slot board expects sprocket.screen\n"
            + "    required slot tanks expects ExtendedPistonBase\n\n"
            + "    sequence 1 {\n        call sprocket.show_text(\"Shut\") on [ board ]\n    }\n}\n\n"
            + "instance 1 of \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as 'Installation 1' {\n    board = [ sprocket.get_screen(1) on [ 'Board' ] ]\n    tanks = [ 'Arm Piston' ]\n}\n";
        Assert.Equal("", ProgramReader.Load(program, sim.Editor.Program, sim.World.Values));
        var system = sim.Editor.Program.Systems[0];
        var sequence = system.Sequences[0];
        system.Enabled = false;
        sim.Editor.Program.Edited();
        sim.Editor.Invalidate();
        sim.Tick();
        sim.Editor.Push(new SequencePage(sim.Editor, sequence));
        for (var i = 0; i < 5; i++)
            sim.Tick();

        sim.Editor.StepRows()[0].Slots.OfType<ActionSlot>().First().Opens!.Execute();
        sim.Tick();
        var form = sim.Editor.Pick().Arguments!.Form;
        form.MarkOf(0)!.Command!.Execute();
        sim.Tick();
        sim.Editor.PressAnswer(sim.Editor.Texts.ValueExpression);
        sim.Tick();
        var level = new BlockReading(new Framework.Game.Members.MemberKey("sprocket", "position"), Combination.Average, new List<Literal>(),
            new List<string> { "tanks" });
        Build(sim, draft =>
        {
            draft.Fill((DraftHole)draft.Root, new DraftJoin(JoinKind.Add));
            var outer = (DraftJoin)draft.Root;
            draft.Fill((DraftHole)outer.Parts[0], new DraftJoin(JoinKind.Add));
            var inner = (DraftJoin)((DraftJoin)draft.Root).Parts[0];
            draft.Fill((DraftHole)inner.Parts[0], new DraftValue(new Operand(Literal.Of("Oxygen: "))));
            draft.Fill((DraftHole)((DraftJoin)((DraftJoin)draft.Root).Parts[0]).Parts[1], new DraftValue(level));
            draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[1], new DraftValue(new Operand(Literal.Of("%"))));
        });
        sim.Editor.Current.Primary();
        sim.Tick();

        var act = Assert.IsType<Act>(Assert.Single(sequence.Steps));
        Assert.True(act.Arguments[0].IsExpression, act.Arguments[0].Said);
        system.Enabled = true;
        sim.Editor.Program.Edited();
        for (var i = 0; i < 3; i++)
            sim.Tick();
        sim.Runner.Call(sequence, system.First);
        for (var i = 0; i < 5; i++)
            sim.Tick();

        var halt = system.First.Halt ?? system.Halt;
        Assert.True(halt == null, halt?.Problem.ToString());
        Assert.Matches(@"^Oxygen: [0-9.]+%$", board.Text);
    }

    /// <summary>
    /// A text built on the expression page for a new step or one given its text already, around a value of blocks picked there, which makes a slot of them, is
    /// saved as the expression, never as its words.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ATextAroundBlocksPickedOnThePageIsSavedAsTheExpression(bool given)
    {
        var rig = Rig.Demo();
        rig.TextPanel(40, "Status Panel");
        var screen = Screen.On(rig);
        var editor = screen.Editor;
        editor.NewButtonSystem("Airlock");
        screen.Run(2);
        editor.PressAdd("task");
        editor.PressBlock("Status Panel");
        screen.Run(2);
        editor.PressChoice("show text");
        screen.Run(2);
        if (given)
        {
            editor.Pick().Arguments!.Form.Fields.First(field => field is Framework.Ui.Fields.LinesField).Text = "Docked";
            editor.PressPrimary();
            screen.Run(2);
            editor.StepRows().Last().Slots.OfType<ActionSlot>().First().Opens!.Execute();
            screen.Run(2);
        }

        var form = editor.Pick().Arguments!.Form;
        form.MarkOf(0)!.Command!.Execute();
        screen.Run(2);
        editor.PressAnswer(editor.Texts.ValueExpression);
        screen.Run(2);

        var panel = Assert.IsType<ExpressionPage>(editor.Current).Panel;
        var draft = panel.Draft;
        if (!(draft.Root is DraftHole))
            draft.Remove(draft.Root);

        draft.Fill((DraftHole)draft.Root, new DraftJoin(JoinKind.Add));
        draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[0], new DraftValue(new Operand(Literal.Of("Oxygen: "))));
        screen.Run(2);
        var grip = ExpressionBuilderTests.Middle(((Lumel.Layout.HStack)panel.Tray.PieceFor(ValueSource.Reading)).Children[0]);
        var place = ExpressionBuilderTests.Middle(panel.ShownFor(((DraftJoin)draft.Root).Parts[1])!);
        screen.Do("drag", ExpressionBuilderTests.Say(grip.X), ExpressionBuilderTests.Say(grip.Y), ExpressionBuilderTests.Say(place.X), ExpressionBuilderTests.Say(place.Y));
        screen.Run(3);
        if (screen.Shows(editor.Texts.PickSourceBlocks))
        {
            editor.PressAnswer(editor.Texts.PickSourceBlocks);
            screen.Run(2);
        }

        editor.TickBlock("Airlock Vent");
        screen.Run(2);
        editor.PressChoice("oxygen level");
        screen.Run(2);
        editor.PressPrimary();
        screen.Run(2);
        var builder = Assert.IsType<ExpressionPage>(editor.Current);
        Assert.True(builder.Panel.Reads, builder.Panel.Why);
        builder.Primary();
        screen.Run(2);
        editor.PressPrimary();
        screen.Run(2);

        var act = Assert.IsType<Act>(editor.Program.Systems[0].Sequences[0].Steps.Last());
        Assert.True(act.Arguments[0].IsExpression, act.Arguments[0].Said);
        var saved = ProgramWriter.Save(editor.Program, editor.World.Values);
        var read = new Automation();
        Assert.Equal("", ProgramReader.Load(saved, read, new Values()));
        var reread = Assert.IsType<Act>(read.Systems[0].Sequences[0].Steps.Last());
        Assert.True(reread.Arguments[0].IsExpression, reread.Arguments[0].Said + " " + saved);
    }

    /// <summary>Presses Expression… under the mark of the first value <paramref name="giving" /> asks for.</summary>
    static void Expression(Simulation sim, ValuesQuestion giving)
    {
        giving.Form.MarkOf(0)!.Command!.Execute();
        sim.Tick();
        sim.Editor.PressAnswer(sim.Editor.Texts.ValueExpression);
        sim.Tick();
    }

    /// <summary>Builds, on the expression page open, the setting <paramref name="setting" /> times 2 in an emptied place.</summary>
    static Action<ExpressionDraft> Times(string setting) => draft =>
    {
        draft.Fill((DraftHole)draft.Root, new DraftJoin(JoinKind.Multiply));
        draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[0], new DraftValue(new Operand(Literal.Setting(setting))));
        draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[1], new DraftValue(new Operand(Literal.Of(2L))));
    };

    /// <summary>Empties the expression page open, has <paramref name="build" /> fill it, and presses Done.</summary>
    static void Build(Simulation sim, Action<ExpressionDraft> build)
    {
        var builder = Assert.IsType<ExpressionPage>(sim.Editor.Current);
        var draft = builder.Panel.Draft;
        if (!(draft.Root is DraftHole))
            draft.Remove(draft.Root);

        build(draft);
        Assert.True(builder.Panel.Reads, builder.Panel.Why);
        builder.Primary();
        sim.Tick();
    }

    /// <summary>The program <paramref name="sim" /> saves, read back into a program of its own.</summary>
    static Automation Reloaded(Simulation sim)
    {
        var read = new Automation();
        Assert.Equal("", ProgramReader.Load(ProgramWriter.Save(sim.Editor.Program, sim.World.Values), read, new Values()));
        return read;
    }
}
