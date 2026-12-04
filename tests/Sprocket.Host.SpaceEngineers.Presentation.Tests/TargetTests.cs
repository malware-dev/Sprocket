using Sprocket.Host.SpaceEngineers.Features.States;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Shell;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>
/// What a trigger is for, chosen beside what starts it.
/// </summary>
/// <remarks>
/// A trigger does one thing, and the list of what that can be opens with the way to have several
/// things happen - so nobody has to be told the rule. Running or stopping a sequence the system has
/// appears only once there is one to point at, which is also the first moment either means anything.
/// </remarks>
public class TargetTests
{
    /// <summary>A system with one named sequence, made the ordinary way.</summary>
    static Screen WithOne()
    {
        var screen = Screen.Fresh();
        screen.Editor.NewButtonSystem("Airlock");
        screen.Editor.Name("Cycle");
        screen.Editor.BackSaving();
        return screen.Run(2);
    }

    /// <summary>Starts a second trigger, up to choosing what it does.</summary>
    static void Another(Screen screen)
    {
        screen.Editor.PressStart("when");
        screen.Editor.PressBlock("Airlock Inner Door");
        screen.Editor.PressChoice("finishes closing");
    }

    /// <summary>With no sequence to point at, a new trigger is offered a new sequence and nothing else.</summary>
    [Fact]
    public void NothingToPointAtOffersOnlyANewSequence()
    {
        var screen = Screen.Fresh();
        screen.Editor.NewSystem("Airlock");
        screen.Editor.PressStart("when");
        screen.Editor.PressBlock("Airlock Button");
        screen.Editor.PressChoice("button 1 is pressed");
        screen.Run(2);

        var does = screen.Editor.Pick().Stages[2];
        Assert.Equal(new[] { "A new sequence" }, does.Entries().Select(e => e.Text));
        Assert.Empty(does.Options);
    }

    [Fact]
    public void ASecondTriggerCanRunTheSameSequence()
    {
        var screen = WithOne();
        Another(screen);

        screen.Editor.PressChoice("Cycle");
        screen.Editor.PressPrimary();
        screen.Run(2);

        // One sequence, two ways in, and the list of triggers says so.
        Assert.Single(screen.Editor.Program.Sequences);

        Assert.Equal(2, screen.Editor.Triggers().Count);
        Assert.Equal("then run Cycle", screen.Editor.Doing(0));
        Assert.Equal("then run Cycle", screen.Editor.Doing(1));
    }

    [Fact]
    public void ATriggerCanStopASequence()
    {
        var screen = WithOne();
        Another(screen);

        screen.Editor.PressChoice("stop");
        screen.Editor.PressChoice("Cycle");
        screen.Editor.PressPrimary();
        screen.Run(2);

        Assert.Equal(2, screen.Editor.Triggers().Count);
        Assert.Equal("then stop Cycle", screen.Editor.Doing(1));
    }

    /// <summary>What it does comes once what happens is chosen, and not before.</summary>
    [Fact]
    public void WhatItDoesWaitsForWhatHappens()
    {
        var screen = Screen.Fresh();
        screen.Editor.NewSystem("Airlock");
        screen.Editor.PressStart("when");
        screen.Editor.PressBlock("Airlock Button");

        Assert.Equal(2, screen.Editor.Pick().Stages.Count);

        screen.Editor.PressChoice("button 1 is pressed");
        Assert.Equal(3, screen.Editor.Pick().Stages.Count);
    }

    /// <summary>Stopping lists only what there is to stop, and nothing is finished until one is chosen.</summary>
    [Fact]
    public void StoppingListsOnlyTheSequences()
    {
        var screen = WithOne();
        Another(screen);

        screen.Editor.PressChoice("stop");
        screen.Run(2);

        var does = screen.Editor.Pick().Stages[2];
        Assert.Equal(new[] { "Cycle" }, does.Entries().Select(e => e.Text));
        Assert.Null(screen.Editor.Screen.Primary);

        // And back to running offers the two that make something again, a new sequence already chosen,
        // with the sequences under their own heading after them.
        screen.Editor.PressChoice("run");
        Assert.Equal(new[] { "A new sequence", "Sequences", "Cycle" }, does.Entries().Select(e => e.Text));
        Assert.Contains(does.Entries(), e => e.Text == "A new sequence" && e.IsChosen);
        Assert.True(does.Entries()[1].IsHeading, "the sequences are not set apart");
    }

    /// <summary>An airlock with a state and one sequence, open on its page.</summary>
    const string WithState = "sprocket 3 alpha 7\n\n"
        + "system \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as Airlock\n{\n"
        + "    let cycling = off\n\n"
        + "    sequence 1 as Cycle {\n    }\n}\n";

    /// <summary>A when on a state made in the selector is not finished while it stops no sequence, and leaving makes nothing.</summary>
    [Fact]
    public void AWhenOnANewStateWaitsForWhatItStops()
    {
        var screen = StateEditingTests.OnSystem(WithState, out var system);
        var editor = screen.Editor;
        editor.PressAdd(SentenceText.WhenWord, editor.Texts.PickSourceStates);
        screen.Run(1);
        editor.Pick().Stages[0].Entries().First(entry => entry.Text == editor.Texts.PickNewState).Pick(HeldModifier.Alone, 1);
        screen.Run(1);
        Assert.IsType<StatePage>(editor.Current).Head.Fields[0].Text = "alarm";
        editor.PressChoice("stop");
        screen.Run(1);

        Assert.Null(editor.Screen.Primary);

        editor.PressChoice("Cycle");
        screen.Run(1);
        Assert.NotNull(editor.Screen.Primary);

        editor.PressChoice("run");
        editor.PressChoice("stop");
        screen.Run(1);
        editor.Screen.Back!.Execute();
        screen.Run(2);
        Assert.Empty(system.Triggers);
        Assert.Null(system.FindState("alarm"));
    }

    /// <summary>An every is not finished while it stops no sequence.</summary>
    [Fact]
    public void AnEveryWaitsForWhatItStops()
    {
        var screen = StateEditingTests.OnSystem(WithState, out _);
        var editor = screen.Editor;
        editor.PressStart("every");
        screen.Run(1);
        editor.PressChoice("stop");
        screen.Run(1);

        Assert.Null(editor.Screen.Primary);

        editor.PressChoice("Cycle");
        screen.Run(1);
        Assert.NotNull(editor.Screen.Primary);
    }

    /// <summary>Deleting a trigger leaves a sequence that stands on its own alone.</summary>
    [Fact]
    public void DeletingATriggerLeavesTheSequenceItRan()
    {
        var screen = WithOne();

        screen.Editor.Triggers()[0].Deletes!.Execute();
        screen.Run(2);

        Assert.Empty(screen.Editor.Triggers());
        Assert.Single(screen.Editor.Program.Sequences);
        Assert.Single(screen.Editor.Rows());
    }
}
