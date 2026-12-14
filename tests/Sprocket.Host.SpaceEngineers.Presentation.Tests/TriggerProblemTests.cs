using Sprocket.Host.SpaceEngineers.Features.LogicSystems;
using Sprocket.Host.SpaceEngineers.Features.Triggers;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>A problem with what starts a sequence stands on the trigger that has it, among the triggers that run that sequence.</summary>
public class TriggerProblemTests
{
    /// <summary>
    /// Of two triggers running one sequence, the one missing what its block must do says so, and the button that starts the
    /// same sequence says nothing.
    /// </summary>
    [Fact]
    public void AProblemStandsOnTheTriggerThatHasIt()
    {
        var screen = Screen.Fresh();
        var editor = screen.Editor;
        editor.NewButtonSystem("Airlock");
        screen.Run(2);

        var system = editor.Program.Systems[0];
        var sequence = system.Sequences[0];
        sequence.Steps.Add(new Wait(Duration.OfTicks(1)));
        var button = Assert.IsType<SignalTrigger>(system.Triggers[0]);
        var unfinished = new WhenTrigger("") { Does = new Run(sequence.Number) };
        foreach (var source in button.Sources)
            unfinished.Sources.Add(source);
        system.AddTrigger(unfinished);

        system.Enabled = false;
        editor.Program.Edited();
        editor.GoToRoot();
        editor.Push(new LogicSystemPage(editor, system));
        screen.Run(2);
        editor.PressTab(editor.Texts.SystemTriggers);
        screen.Run(5);

        var rows = ((LogicSystemPage)editor.Current!).TriggerRows.OfType<TriggerRow>().ToArray();
        Assert.Equal(2, rows.Length);
        Assert.Equal("", rows[0].Problem);
        Assert.NotEqual("", rows[1].Problem);
    }
}
