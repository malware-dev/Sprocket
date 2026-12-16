using Sprocket.Host.SpaceEngineers.Features.Expressions;
using Sprocket.Host.SpaceEngineers.Features.Sequences;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Lumel.Controls;
using Lumel.Text;
using Sprocket.Sim.Machine;
using VRage.Input;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>
/// An abort is added from the step menu at once, and what it says is given in a panel hanging from the part of its line
/// that says it.
/// </summary>
/// <remarks>Done or Enter keeps what the panel says, as one change; Escape or a press anywhere else leaves the abort as it was.</remarks>
public class AbortEditorTests
{
    /// <summary>The step menu adds a bare abort, which reads as ending silently, with no panel to answer.</summary>
    [Fact]
    public void AnAbortIsAddedAtOnce()
    {
        var screen = Added();

        var abort = Assert.IsType<Abort>(Assert.Single(screen.Editor.Program.Sequences[0].Steps));
        Assert.Equal("", abort.Message);
        Assert.Equal(AbortLevel.Note, abort.Level);
        Assert.Null(Page(screen).Aborting);
        Assert.True(screen.Shows("silently"));
    }

    /// <summary>Pressing the abort's part opens its panel on what it says, and Enter keeps a message and level given there, as one change.</summary>
    [Fact]
    public void WhatAnAbortSaysIsGivenInItsPanel()
    {
        var screen = Added();
        PressPart(screen);

        Type(screen, "Door jammed");
        screen.Do("press", "warning");
        screen.Scene.Key(MyKeys.Enter, false, false);
        screen.Run(2);

        Assert.Null(Page(screen).Aborting);
        var abort = Assert.IsType<Abort>(Assert.Single(screen.Editor.Program.Sequences[0].Steps));
        Assert.Equal("Door jammed", abort.Message);
        Assert.Equal(AbortLevel.Warning, abort.Level);
        Assert.EndsWith("saying \"Door jammed\" as a warning", screen.Editor.Says(Page(screen).View!.Within().OfType<StepRow>().Single()));

        screen.Editor.Undo(screen.Editor.Program.Systems[0], screen.Editor.Program.Sequences[0]);
        Assert.Equal("", abort.Message);
        Assert.Equal(AbortLevel.Note, abort.Level);
    }

    /// <summary>The panel opens on what the abort already says.</summary>
    [Fact]
    public void ThePanelOpensOnWhatTheAbortSays()
    {
        var screen = Added();
        PressPart(screen);
        Type(screen, "Hangar blocked");
        screen.Do("press", "problem");
        Done(screen).Command!.Execute();
        screen.Run(2);

        PressPart(screen);

        var form = Form(screen);
        Assert.Equal("Hangar blocked", form.Fields[0].Text);
        Assert.Equal("problem", form.Fields[1].Text);
    }

    /// <summary>Escape, or a press anywhere else, closes the panel and leaves the abort as it was.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BackingOutLeavesTheAbortAsItWas(bool byEscape)
    {
        var screen = Added();
        PressPart(screen);
        Type(screen, "Door jammed");
        if (byEscape)
            screen.Scene.Key(MyKeys.Escape, false, false);
        else
            screen.Do("800", "900");

        screen.Run(2);

        Assert.Null(Page(screen).Aborting);
        var abort = Assert.IsType<Abort>(Assert.Single(screen.Editor.Program.Sequences[0].Steps));
        Assert.Equal("", abort.Message);
    }

    /// <summary>A blueprint's abort offers its settings under the message's mark, any of them converted to text; one chosen says the message, as one change.</summary>
    [Fact]
    public void AnAbortsMarkChoosesASettingToSayItsMessage()
    {
        var sim = Simulation.Fresh();
        const string program = "sprocket 3\n\n"
            + "system blueprint \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as Malware.Hatch\n{\n"
            + "    optional slot Why expects text = \"Door jammed\"\n"
            + "    optional slot Glow expects real = 1.5\n\n"
            + "    sequence 1 {\n        abort saying \"Stuck\" as warning\n    }\n}\n";
        Assert.Equal("", Framework.Language.Reading.ProgramReader.Load(program, sim.Editor.Program, sim.World.Values));
        var system = sim.Editor.Program.Systems[0];
        var sequence = system.Sequences[0];
        system.Enabled = false;
        sim.Editor.Program.Edited();
        sim.Editor.Invalidate();
        sim.Tick();
        sim.Editor.Push(new SequencePage(sim.Editor, sequence));
        for (var i = 0; i < 5; i++)
            sim.Tick();

        sim.Editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().First().Opens!.Execute();
        sim.Tick();
        var form = Assert.IsType<SequencePage>(sim.Editor.Current).Aborting!;
        form.MarkOf(0)!.Command!.Execute();
        sim.Tick();
        var texts = sim.Editor.Texts;
        var answers = sim.Editor.Screen.Answers;
        Assert.Equal(new[] { texts.ValueFixed, texts.ValueSetting, texts.ValueState, texts.ValueExpression }, answers.Select(answer => answer.Text).ToArray());
        Assert.Equal(new[] { "Why", "Glow", "", texts.ValueNewSetting }, answers[1].Within.Select(answer => answer.Text).ToArray());

        sim.Editor.PressAnswer("Why");
        sim.Tick();
        Assert.Equal("Why", form.SettingAt(0));
        form.Parent!.Within().OfType<Button>().Single(button => button.Text == sim.Editor.Texts.ChromeDone).Command!.Execute();
        sim.Tick();

        var abort = Assert.IsType<Abort>(Assert.Single(sequence.Steps));
        Assert.Equal("Why", abort.Setting);
        Assert.Equal(AbortLevel.Warning, abort.Level);
        sim.Editor.Undo(system, sequence);
        Assert.Equal("", abort.Setting);
        Assert.Equal("Stuck", abort.Message);
    }

    /// <summary>
    /// A message calculated on the expression page comes back to the abort's panel, which waits while the page is open, as it
    /// reads; Done saves it as the expression, never as its words.
    /// </summary>
    [Fact]
    public void AMessageCalculatedIsSavedAsTheExpression()
    {
        const string program = "sprocket 3 alpha 1\n\n"
            + "system blueprint \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as Malware.Hatch\n{\n"
            + "    optional slot Glow expects real = 1.5\n\n"
            + "    sequence 1 {\n        abort saying \"Stuck\" as warning\n    }\n}\n";
        var screen = StateEditingTests.OnSequence(program, out var sequence);
        var editor = screen.Editor;
        screen.Run(2);

        editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().First().Opens!.Execute();
        screen.Run(2);
        var form = Assert.IsType<SequencePage>(editor.Current).Aborting!;
        form.MarkOf(0)!.Command!.Execute();
        screen.Run(1);
        editor.PressAnswer(editor.Texts.ValueExpression);
        screen.Run(2);

        var builder = Assert.IsType<ExpressionPage>(editor.Current);
        var draft = builder.Panel.Draft;
        draft.Remove(draft.Root);
        draft.Fill((DraftHole)draft.Root, new DraftJoin(JoinKind.Add));
        var join = (DraftJoin)draft.Root;
        draft.Fill((DraftHole)join.Parts[0], new DraftValue(new Operand(Literal.Of("Glow "))));
        draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[1], new DraftValue(new Operand(Literal.Setting("Glow"))));
        screen.Run(2);
        Assert.True(builder.Panel.Reads, builder.Panel.Why);
        builder.Primary();
        screen.Run(2);

        form = Assert.IsType<SequencePage>(editor.Current).Aborting!;
        Assert.Equal("\"Glow \" + Glow", form.ExpressionAt(0)!.Text);
        form.Parent!.Within().OfType<Button>().Single(button => button.Text == editor.Texts.ChromeDone).Command!.Execute();
        screen.Run(2);

        var abort = Assert.IsType<Abort>(Assert.Single(sequence.Steps));
        Assert.Equal("\"Glow \" + Glow", abort.Expression?.Written);
    }

    /// <summary>
    /// A calculated message, pressed, opens the page its expression is changed on, and what it is changed to there is saved at
    /// once; its level, pressed, opens the abort's panel, and only the message has a link.
    /// </summary>
    [Fact]
    public void ACalculatedMessageOpensItsExpressionPage()
    {
        const string program = "sprocket 3 alpha 1\n\n"
            + "system blueprint \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as Malware.Hatch\n{\n"
            + "    optional slot Glow expects real = 1.5\n\n"
            + "    sequence 1 {\n        abort saying \"Glow \" + Glow as warning\n    }\n}\n";
        var screen = StateEditingTests.OnSequence(program, out var sequence);
        var editor = screen.Editor;
        screen.Run(2);

        var parts = editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().ToList();
        Assert.NotNull(parts[0].Sources);
        Assert.Null(parts[parts.Count - 1].Sources);
        parts[0].Opens!.Execute();
        screen.Run(2);
        var builder = Assert.IsType<ExpressionPage>(editor.Current);
        var draft = builder.Panel.Draft;
        draft.Remove(draft.Root);
        draft.Fill((DraftHole)draft.Root, new DraftJoin(JoinKind.Add));
        var join = (DraftJoin)draft.Root;
        draft.Fill((DraftHole)join.Parts[0], new DraftValue(new Operand(Literal.Of("Hot "))));
        draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[1], new DraftValue(new Operand(Literal.Setting("Glow"))));
        screen.Run(2);
        Assert.True(builder.Panel.Reads, builder.Panel.Why);
        builder.Primary();
        screen.Run(2);

        Assert.Null(Assert.IsType<SequencePage>(editor.Current).Aborting);
        Assert.Equal("\"Hot \" + Glow", Assert.IsType<Abort>(Assert.Single(sequence.Steps)).Expression?.Written);

        editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().Last().Opens!.Execute();
        screen.Run(2);
        Assert.Null(Assert.IsType<SequencePage>(editor.Current).Aborting);
        Assert.True(editor.HasAnswer("problem"), "the levels are not offered");
    }

    /// <summary>Shift+Escape on an abort's open panel stores what it says, as Done would.</summary>
    [Fact]
    public void ShiftEscapeStoresWhatTheAbortSays()
    {
        var screen = Added();
        PressPart(screen);
        Type(screen, "Door jammed");

        screen.Scene.Key(MyKeys.Escape, true, false);
        screen.Run(2);

        Assert.Equal(1, screen.Editor.Depth);
        var abort = Assert.IsType<Abort>(Assert.Single(screen.Editor.Program.Sequences[0].Steps));
        Assert.Equal("Door jammed", abort.Message);
    }

    /// <summary>A message calculated from a state, among other words, shows the state's name in the panel's field as names show among words: under its mark, on its pill.</summary>
    [Fact]
    public void AHeldMessageShowsTheStatesNameAsAName()
    {
        const string program = "sprocket 3\n\n"
            + "system blueprint \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as Malware.Hatch\n{\n"
            + "    let note = \"jammed\"\n\n"
            + "    sequence 1 {\n        abort saying \"Door \" + note as warning\n    }\n}\n";
        var screen = StateEditingTests.OnSequence(program, out _);
        var editor = screen.Editor;
        screen.Run(2);

        // The message's link opens the panel; the message itself, calculated, opens its expression page.
        editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().First().Sources!.Execute();
        screen.Run(2);

        var chip = Assert.IsType<SequencePage>(editor.Current).Aborting!.ExpressionAt(0)!;
        Assert.True(chip.IsVisible);
        var name = Assert.Single(chip.Pieces.Children.OfType<MarkedName>());
        Assert.Equal("note", name.Name);
        Assert.Equal(Symbols.State, name.Mark);
        Assert.True(name.Pill);
        Assert.Contains(chip.Pieces.Children.OfType<Label>(), words => words.Text.Contains("Door"));
    }

    static Screen Added()
    {
        var screen = Screen.Fresh();
        screen.Editor.NewButtonSystem("Airlock");
        screen.Run(2);
        screen.Editor.PressAdd("abort");
        return screen.Run(3);
    }

    static SequencePage Page(Screen screen) => Assert.IsType<SequencePage>(screen.Editor.Current);

    static FieldSet Form(Screen screen) => Page(screen).Aborting ?? throw new Xunit.Sdk.XunitException("no panel is open");

    static Button Done(Screen screen) => Form(screen).Parent!.Within().OfType<Button>().Single(button => button.Text == "Done");

    /// <summary>Types <paramref name="words" /> over the message, which holds the keyboard as the panel opens.</summary>
    static void Type(Screen screen, string words)
    {
        var box = Assert.IsType<TextBox>(Form(screen).Fields[0].Keyboard);
        Assert.True(box.IsFocused);
        box.SelectAll();
        box.Insert(words);
    }

    /// <summary>Presses the part of the abort's line saying its message, which opens its panel.</summary>
    static void PressPart(Screen screen)
    {
        var row = Page(screen).View!.Within().OfType<StepRow>().Single();
        row.Slots.OfType<ArgumentsSlot>().First().Opens!.Execute();
        screen.Run(2);
    }
}
