using Sprocket.Host.SpaceEngineers.Features.Expressions;
using Sprocket.Host.SpaceEngineers.Features.LogicSystems;
using Sprocket.Host.SpaceEngineers.Features.Sequences;
using Sprocket.Host.SpaceEngineers.Features.States;
using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Host.SpaceEngineers.Framework.Language.Writing;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Shell;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>
/// A state an if or a when compares with an expression, from the value's panel or from the selector, is stored as the
/// condition the comparison is, and the program saved reads back to the same condition; no test of a state holds an
/// expression.
/// </summary>
public class StateComparedWithExpressionTests
{
    const string Head = "sprocket 3 alpha 7\n\n"
        + "system \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as Airlock\n{\n"
        + "    let count = 0\n"
        + "    let limit = 3\n\n";

    /// <summary>An if comparing a number state with 5 takes <c>limit + 1</c> from Expression… under its value's panel, and saves it.</summary>
    [Fact]
    public void AnIfsValueBuiltAsAnExpressionIsSavedAsTheCondition()
    {
        var screen = StateEditingTests.OnSequence(Head + "    sequence 1 {\n        if count == 5 then {\n        }\n    }\n}\n", out var sequence);
        var editor = screen.Editor;
        editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.Checked).Opens!.Execute();
        screen.Run(1);
        var giving = Assert.IsType<SequencePage>(editor.Current).Giving!;
        ExpressionEntryTests.Expression(screen, giving);
        Build(screen);
        if (giving.IsOpen)
            giving.Done();
        screen.Run(2);

        Assert.Equal("if count is limit + 1", editor.Reads(0));
        AssertCondition(screen, Assert.IsType<If>(sequence.Steps[0]).Test);
        Assert.Equal("count == limit + 1", Assert.IsType<ExpressionTest>(Assert.IsType<If>(Reloaded(screen).Systems[0].Sequences[0].Steps[0]).Test).Condition.Written);

        editor.Screen.Undo!.Execute();
        screen.Run(1);
        var test = Assert.IsType<StateTest>(Assert.IsType<If>(sequence.Steps[0]).Test);
        Assert.Equal(5L, test.Value.Integer);
    }

    /// <summary>A when comparing a number state with 5 takes <c>limit + 1</c> from Expression… under its value's panel, and saves it.</summary>
    [Fact]
    public void AWhensValueBuiltAsAnExpressionIsSavedAsTheCondition()
    {
        var screen = StateEditingTests.OnSystem(Head + "    when count == 5 then run 1\n\n    sequence 1 {\n    }\n}\n", out var system);
        var editor = screen.Editor;
        editor.Triggers()[0].Starts.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.Checked).Opens!.Execute();
        screen.Run(1);
        var giving = Assert.IsType<LogicSystemPage>(editor.Current).Giving!;
        ExpressionEntryTests.Expression(screen, giving);
        Build(screen);
        if (giving.IsOpen)
            giving.Done();
        screen.Run(2);

        Assert.Equal("When count is limit + 1", editor.Says(0));
        var when = AssertWhen(screen, system);
        Assert.Equal(1, when.Runs);

        editor.Screen.Undo!.Execute();
        screen.Run(1);
        var watch = Assert.IsType<StateTrigger>(Assert.Single(system.Triggers));
        Assert.Equal(5L, watch.Test.Value.Integer);
        Assert.Equal(1, watch.Runs);
    }

    /// <summary>An if added from the states in the selector, its value built as <c>limit + 1</c>, is saved as the condition.</summary>
    [Fact]
    public void AnIfOnAStateWithAnExpressionIsSavedAsTheCondition()
    {
        var screen = StateEditingTests.OnSequence(Head + "    sequence 1 {\n    }\n}\n", out var sequence);
        var editor = screen.Editor;
        editor.PressAdd(SentenceText.IfWord, editor.Texts.PickSourceStates);
        screen.Run(1);
        editor.Pick().Stages[0].Entries().First(entry => entry.Text == "count").Pick(HeldModifier.Alone, 1);
        screen.Run(1);
        ExpressionFromSelector(screen, "If count is limit + 1");
        editor.PressPrimary();
        screen.Run(1);

        Assert.Equal("if count is limit + 1", editor.Reads(0));
        AssertCondition(screen, Assert.IsType<If>(Assert.Single(sequence.Steps.OfType<If>())).Test);
    }

    /// <summary>A when added from the states in the selector on a number state made there, its value built as <c>limit + 1</c>, is saved as the condition, and made with the state as one step.</summary>
    [Fact]
    public void AWhenOnANewStateWithAnExpressionIsSavedAsTheCondition()
    {
        var screen = StateEditingTests.OnSystem(Head + "    sequence 1 {\n    }\n}\n", out var system);
        var editor = screen.Editor;
        editor.PressAdd(SentenceText.WhenWord, editor.Texts.PickSourceStates);
        screen.Run(1);
        editor.Pick().Stages[0].Entries().First(entry => entry.Text == editor.Texts.PickNewState).Pick(HeldModifier.Alone, 1);
        screen.Run(1);
        var page = Assert.IsType<StatePage>(editor.Current);
        page.Head.Fields[0].Text = "alarm";
        StateEditingTests.Press(screen, page.Head.Fields[1], StateValueQuestion.Holding(editor.Texts, "integer"));
        ExpressionFromSelector(screen, "When alarm is limit + 1");
        editor.Pick().Stages[editor.Pick().Stages.Count - 1].Entries().First(entry => entry.Text == editor.Texts.PickNewSequence).Pick(HeldModifier.Alone, 1);
        screen.Run(1);
        editor.PressPrimary();
        screen.Run(1);

        Assert.Equal("integer", system.FindState("alarm")!.Type);
        var when = Assert.IsType<ExpressionTrigger>(Assert.Single(system.Triggers));
        Assert.Equal("alarm == limit + 1", when.Condition.Written);
        Assert.Equal("alarm == limit + 1", Assert.IsType<ExpressionTrigger>(Assert.Single(Reloaded(screen).Systems[0].Triggers)).Condition.Written);
        AssertNoStateTestHoldsAnExpression(editor.Program);

        editor.Screen.Undo!.Execute();
        screen.Run(1);
        Assert.Empty(system.Triggers);
        Assert.Null(system.FindState("alarm"));
    }

    /// <summary>Builds <c>limit + 1</c> on the expression page open, in place of what it holds, and presses Done.</summary>
    static void Build(Screen screen)
    {
        var builder = Assert.IsType<ExpressionPage>(screen.Editor.Current);
        var draft = builder.Panel.Draft;
        if (!(draft.Root is DraftHole))
            draft.Remove(draft.Root);

        draft.Fill((DraftHole)draft.Root, new DraftJoin(JoinKind.Add));
        draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[0], new DraftValue(new StateOperand("limit")));
        draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[1], new DraftValue(new Operand(Literal.Of(1L))));
        screen.Run(2);
        Assert.True(builder.Panel.Reads, builder.Panel.Why);
        builder.Primary();
        screen.Run(2);
    }

    /// <summary>Builds <c>limit + 1</c> from Expression… under the mark of the selector's value, which then titles the selector <paramref name="title" />.</summary>
    static void ExpressionFromSelector(Screen screen, string title)
    {
        var editor = screen.Editor;
        var form = Assert.IsType<StatePage>(editor.Current).Form;
        form.MarkOf(form.Count - 1)!.Command!.Execute();
        screen.Run(1);
        editor.PressAnswer(editor.Texts.ValueExpression);
        screen.Run(2);
        Build(screen);
        Assert.Equal(title, editor.Screen.Title());
    }

    /// <summary>Asserts <paramref name="test" /> is <c>count == limit + 1</c>, in the program and in the program saved and read back.</summary>
    static void AssertCondition(Screen screen, BranchTest? test)
    {
        Assert.Equal("count == limit + 1", Assert.IsType<ExpressionTest>(test).Condition.Written);
        Assert.Contains("if count == limit + 1 then {", ProgramWriter.Save(screen.Editor.Program, screen.Editor.World.Values));
        Assert.Equal("count == limit + 1", Assert.IsType<ExpressionTest>(Reloaded(screen).Systems[0].Sequences[0].Steps.OfType<If>().Single().Test).Condition.Written);
        AssertNoStateTestHoldsAnExpression(screen.Editor.Program);
    }

    /// <summary>The one trigger of <paramref name="system" />, asserted to start on <c>count == limit + 1</c>, in the program and in the program saved and read back.</summary>
    static ExpressionTrigger AssertWhen(Screen screen, AutomationSystem system)
    {
        var when = Assert.IsType<ExpressionTrigger>(Assert.Single(system.Triggers));
        Assert.Equal("count == limit + 1", when.Condition.Written);
        Assert.Contains("when count == limit + 1 then run 1", ProgramWriter.Save(screen.Editor.Program, screen.Editor.World.Values));
        Assert.Equal("count == limit + 1", Assert.IsType<ExpressionTrigger>(Assert.Single(Reloaded(screen).Systems[0].Triggers)).Condition.Written);
        AssertNoStateTestHoldsAnExpression(screen.Editor.Program);
        return when;
    }

    /// <summary>Asserts no if, otherwise if or when of <paramref name="program" /> tests a state against an expression, which no program can say.</summary>
    internal static void AssertNoStateTestHoldsAnExpression(Automation program)
    {
        foreach (var system in program.Systems)
        {
            foreach (var sequence in system.Sequences)
                foreach (var branch in sequence.Steps.OfType<Branch>())
                    Assert.False((branch.Test as StateTest)?.Value.IsExpression ?? false, "an if tests a state against an expression");

            foreach (var trigger in system.Triggers.OfType<StateTrigger>())
                Assert.False(trigger.Test.Value.IsExpression, "a when watches a state for an expression");
        }
    }

    /// <summary>The program <paramref name="screen" /> saves, read back into a program of its own.</summary>
    static Automation Reloaded(Screen screen)
    {
        var read = new Automation();
        Assert.Equal("", ProgramReader.Load(ProgramWriter.Save(screen.Editor.Program, screen.Editor.World.Values), read, new Values()));
        return read;
    }
}
