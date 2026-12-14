using Lumel.Text;
using Sprocket.Host.SpaceEngineers.Features.LogicSystems;
using Sprocket.Host.SpaceEngineers.Features.Sequences;
using Sprocket.Host.SpaceEngineers.Features.States;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>
/// Another state as a source of a state's value, offered as A state under the value's mark and held in its field as that
/// state's name, and the names in an expression said in a sentence's chips under their marks.
/// </summary>
public class StateSourceTests
{
    const string Head = "sprocket 3\n\n"
        + "system \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as Airlock\n{\n"
        + "    let count = 0\n"
        + "    let limit = 3\n"
        + "    let pause = 2s\n"
        + "    let note = \"jammed\"\n\n";

    /// <summary>
    /// A number state's value takes another state's from A state under the mark of its panel's field, each other state holding a
    /// number under the state mark; the field then holds that state, and Done stores its name in the step.
    /// </summary>
    [Fact]
    public void ANumberStateIsSetToAnotherFromItsPanel()
    {
        var screen = StateEditingTests.OnSequence(Head + "    sequence 1 {\n        set count to 0\n    }\n}\n", out var sequence);
        var editor = screen.Editor;
        editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.NewValue).Opens!.Execute();
        screen.Run(1);
        var giving = Assert.IsType<SequencePage>(editor.Current).Giving!;

        giving.Form.MarkOf(0)!.Command!.Execute();
        screen.Run(1);
        var states = editor.Screen.Answers.Single(answer => answer.Text == editor.Texts.ValueState).Within.Where(answer => answer.Mark == Symbols.State).ToList();
        Assert.Equal(new[] { "limit" }, states.Select(answer => answer.Text).ToArray());
        Assert.Equal(Symbols.State, states[0].Mark);
        states[0].Command!.Execute();
        screen.Run(1);
        StateEditingTests.HoldsState(giving, "limit");

        giving.Done();
        screen.Run(1);
        var set = Assert.IsType<SetState>(Assert.Single(sequence.Steps));
        Assert.Equal("limit", set.From);
        Assert.Null(set.Expression);
    }

    /// <summary>In a test, the value an if compares a number state with takes another state's, which the test stores by name.</summary>
    [Fact]
    public void AnIfComparesANumberStateWithAnotherFromItsPanel()
    {
        var screen = StateEditingTests.OnSequence(Head + "    sequence 1 {\n        if count == 2 then {\n        }\n    }\n}\n", out var sequence);
        var editor = screen.Editor;
        editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.Checked).Opens!.Execute();
        screen.Run(1);
        var giving = Assert.IsType<SequencePage>(editor.Current).Giving!;

        giving.Form.MarkOf(0)!.Command!.Execute();
        screen.Run(1);
        editor.Screen.Answers.Single(answer => answer.Text == editor.Texts.ValueState).Within.Where(answer => answer.Mark == Symbols.State).ToList().Single(answer => answer.Text == "limit").Command!.Execute();
        screen.Run(1);
        giving.Done();
        screen.Run(1);

        var test = Assert.IsType<StateTest>(Assert.IsType<If>(sequence.Steps[0]).Test);
        Assert.Equal("limit", test.Other);
    }

    /// <summary>In a when, the value a when compares a number state with takes another state's, which the trigger stores by name.</summary>
    [Fact]
    public void AWhenComparesANumberStateWithAnotherFromItsPanel()
    {
        var screen = StateEditingTests.OnSystem(Head + "    when count == 2 then run 1\n\n    sequence 1 {\n    }\n}\n", out var system);
        var editor = screen.Editor;
        editor.Triggers()[0].Starts.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.Checked).Opens!.Execute();
        screen.Run(1);
        var giving = Assert.IsType<LogicSystemPage>(editor.Current).Giving!;

        giving.Form.MarkOf(0)!.Command!.Execute();
        screen.Run(1);
        editor.Screen.Answers.Single(answer => answer.Text == editor.Texts.ValueState).Within.Where(answer => answer.Mark == Symbols.State).ToList().Single(answer => answer.Text == "limit").Command!.Execute();
        screen.Run(1);
        giving.Done();
        screen.Run(1);

        Assert.Equal("limit", Assert.IsType<StateTrigger>(system.Triggers[0]).Test.Other);
    }

    /// <summary>
    /// The selector a set step is made in offers another state under the mark of the value's field, as A state; the field holds it
    /// as that state's name, and Done adds the step taking that state's value.
    /// </summary>
    [Fact]
    public void TheSelectorTakesAnotherStateFromTheValuesMark()
    {
        var screen = StateEditingTests.OnSequence(Head + "    sequence 1 {\n    }\n}\n", out var sequence);
        var editor = screen.Editor;
        editor.PressAdd(SentenceText.SetStateWords);
        screen.Run(1);
        editor.Pick().Stages[0].Entries().First(entry => entry.Text == "count").Pick(Framework.Ui.Shell.HeldModifier.Alone, 1);
        screen.Run(1);
        var form = Assert.IsType<StatePage>(editor.Current).Form;

        form.MarkOf(form.Count - 1)!.Command!.Execute();
        screen.Run(1);
        var state = editor.Screen.Answers.Single(answer => answer.Text == editor.Texts.ValueState).Within.Where(answer => answer.Mark == Symbols.State).ToList().Single();
        Assert.Equal("limit", state.Text);
        state.Command!.Execute();
        screen.Run(1);

        var marked = Assert.Single(form.ExpressionAt(form.Count - 1)!.Pieces.Children.OfType<MarkedName>());
        Assert.Equal("limit", marked.Name);
        Assert.Equal(Symbols.State, marked.Mark);
        Assert.Equal("Set count to limit", editor.Screen.Title());
        editor.PressPrimary();
        screen.Run(1);

        var set = Assert.IsType<SetState>(Assert.Single(sequence.Steps));
        Assert.Equal("limit", set.From);
    }

    /// <summary>An expression built for a state's value, from its panel or the selector, says under its title the state it is for.</summary>
    [Fact]
    public void TheExpressionPageNamesTheStateItIsFor()
    {
        var screen = StateEditingTests.OnSequence(Head + "    sequence 1 {\n        set count to 0\n    }\n}\n", out _);
        var editor = screen.Editor;
        editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.NewValue).Opens!.Execute();
        screen.Run(1);
        Assert.IsType<SequencePage>(editor.Current).Giving!.Form.MarkOf(0)!.Command!.Execute();
        screen.Run(1);
        editor.PressAnswer(editor.Texts.ValueExpression);
        screen.Run(1);
        Assert.Equal("for count", Assert.IsType<Features.Expressions.ExpressionPage>(editor.Current).Subtitle);

        screen = StateEditingTests.OnSequence(Head + "    sequence 1 {\n    }\n}\n", out _);
        editor = screen.Editor;
        editor.PressAdd(SentenceText.SetStateWords);
        screen.Run(1);
        editor.Pick().Stages[0].Entries().First(entry => entry.Text == "limit").Pick(Framework.Ui.Shell.HeldModifier.Alone, 1);
        screen.Run(1);
        var form = Assert.IsType<StatePage>(editor.Current).Form;
        form.MarkOf(form.Count - 1)!.Command!.Execute();
        screen.Run(1);
        editor.PressAnswer(editor.Texts.ValueExpression);
        screen.Run(1);
        Assert.Equal("for limit", Assert.IsType<Features.Expressions.ExpressionPage>(editor.Current).Subtitle);
    }

    /// <summary>A state taken as the value is let go when that same state is chosen as the one set, so no state is set to itself.</summary>
    [Fact]
    public void AStateChosenToBeSetLetsGoOfItselfAsTheValue()
    {
        var screen = StateEditingTests.OnSequence(Head + "    sequence 1 {\n    }\n}\n", out _);
        var editor = screen.Editor;
        editor.PressAdd(SentenceText.SetStateWords);
        screen.Run(1);
        editor.Pick().Stages[0].Entries().First(entry => entry.Text == "count").Pick(Framework.Ui.Shell.HeldModifier.Alone, 1);
        screen.Run(1);
        var form = Assert.IsType<StatePage>(editor.Current).Form;
        form.MarkOf(form.Count - 1)!.Command!.Execute();
        screen.Run(1);
        editor.Screen.Answers.Single(answer => answer.Text == editor.Texts.ValueState).Within.Where(answer => answer.Mark == Symbols.State).ToList().Single().Command!.Execute();
        screen.Run(1);

        editor.Pick().Stages[0].Entries().First(entry => entry.Text == "limit").Pick(Framework.Ui.Shell.HeldModifier.Alone, 1);
        screen.Run(1);

        form = Assert.IsType<StatePage>(editor.Current).Form;
        var held = form.ExpressionAt(form.Count - 1);
        Assert.True(held == null || !held.Pieces.Children.OfType<MarkedName>().Any(marked => marked.Name == "limit"));
        Assert.NotEqual("Set limit to limit", editor.Screen.Title());
    }

    /// <summary>The selector opened from the link of a step taking another state's value holds that state in the value's field.</summary>
    [Fact]
    public void TheSelectorOpensHoldingTheStateTaken()
    {
        var screen = StateEditingTests.OnSequence(Head + "    sequence 1 {\n        if count == limit then {\n        }\n    }\n}\n", out _);
        var editor = screen.Editor;
        editor.StepRows()[0].Slots.OfType<SystemStateSlot>().Single(part => part.Name == "count").Sources!.Execute();
        screen.Run(2);
        editor.ChooseSource(editor.Texts.PickSourceStates);
        screen.Run(2);
        var form = Assert.IsType<StatePage>(editor.Current).Form;

        var marked = Assert.Single(form.ExpressionAt(form.Count - 1)!.Pieces.Children.OfType<MarkedName>());
        Assert.Equal("limit", marked.Name);
        Assert.Equal(Symbols.State, marked.Mark);
    }

    /// <summary>A value taken from another state says what pressing it does to the value, not which state the step sets.</summary>
    [Fact]
    public void AValueTakenFromAnotherStateSaysWhatPressingItDoes()
    {
        var screen = StateEditingTests.OnSequence(Head + "    sequence 1 {\n        set count to limit\n    }\n}\n", out _);
        screen.Run(2);
        var row = screen.Editor.StepRows()[0];

        var value = row.Slots.OfType<SystemStateSlot>().Single(part => part.Name == "limit");
        var tip = row.ChipOf(value)!.Tip!.Text;
        Assert.Contains(screen.Editor.Texts.Codex.SequenceNewValueAbout, tip);
        Assert.DoesNotContain(screen.Editor.Texts.Codex.PartSetsAbout, tip);
    }

    /// <summary>A set step's value calculated from a state says the state under its mark, as a name among the words.</summary>
    [Fact]
    public void ACalculatedValueSaysItsStateAsAName()
    {
        var screen = StateEditingTests.OnSequence(Head + "    sequence 1 {\n        set count to count + 1\n    }\n}\n", out _);
        screen.Run(2);
        var row = screen.Editor.StepRows()[0];

        AssertSays(row.ChipOf(row.Slots.Single(part => part.Says(ArgumentRole.NewValue)))!, "count", "+ 1");
    }

    /// <summary>A delay calculated from a state says the state under its mark, as a name among the words.</summary>
    [Fact]
    public void ACalculatedDelaySaysItsStateAsAName()
    {
        var screen = StateEditingTests.OnSequence(Head + "    sequence 1 {\n        wait pause * 2\n    }\n}\n", out _);
        screen.Run(2);
        var row = screen.Editor.StepRows()[0];

        AssertSays(row.ChipOf(row.Slots.OfType<DurationSlot>().Single())!, "pause", "2");
    }

    /// <summary>An abort's calculated message says the state under its mark, as a name among the words, and still says its level.</summary>
    [Fact]
    public void ACalculatedAbortMessageSaysItsStateAsAName()
    {
        var screen = StateEditingTests.OnSequence(Head + "    sequence 1 {\n        abort saying \"Door \" + note as warning\n    }\n}\n", out _);
        screen.Run(2);
        var row = screen.Editor.StepRows()[0];

        var parts = row.Slots.OfType<ArgumentsSlot>().ToList();
        Assert.Equal(2, parts.Count);
        AssertSays(row.ChipOf(parts[0])!, "note", "Door");
        Assert.Contains(SentenceText.AbortLevels[(int)AbortLevel.Warning], ((Chip)row.ChipOf(parts[1])!).Text);
    }

    /// <summary>A clock's calculated rate says the state under its mark, as a name among the words.</summary>
    [Fact]
    public void ACalculatedRateSaysItsStateAsAName()
    {
        var screen = StateEditingTests.OnSystem(Head + "    every pause * 2 run 1\n\n    sequence 1 {\n    }\n}\n", out _);
        var row = screen.Editor.Triggers()[0];
        screen.Run(2);

        AssertSays(row.ChipOf(row.Starts.OfType<DurationSlot>().Single())!, "pause", "2");
    }

    /// <summary>Asserts <paramref name="chip" /> says the state <paramref name="name" /> once, as a name under the state mark, among words holding <paramref name="words" />.</summary>
    static void AssertSays(Lumel.Element chip, string name, string words)
    {
        var pieces = Assert.IsType<Chip>(chip).Pieces.Children;
        var marked = Assert.Single(pieces.OfType<MarkedName>());
        Assert.Equal(name, marked.Name);
        Assert.Equal(Symbols.State, marked.Mark);
        Assert.True(marked.Pill);
        Assert.Contains(pieces.OfType<Label>(), said => said.Text.Contains(words));
    }
}
