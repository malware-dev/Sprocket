using Sprocket.Host.SpaceEngineers.Features.Sequences;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using System.Collections.Generic;
using Sprocket.Sim.Blueprints;
using Sprocket.Sim.Driving;
using Sprocket.Sim.Machine;
using VRageMath;

namespace Sprocket.Sim.Scenarios;

/// <summary>
/// A button whose sequence lights Started, waits thirty seconds and lights Waited: a delay to save part way through and load
/// in a later build, for a test of Sprocket's clock (#128).
/// </summary>
public sealed class LongDelay : Scenario
{
    /// <summary>How long the sequence waits, in seconds.</summary>
    public const int Seconds = 30;

    /// <inheritdoc />
    public override string Name => "Sprocket Long Delay";

    /// <inheritdoc />
    public override IReadOnlyList<GameCheck> Checks => new[]
    {
        new GameCheck("A delay saved part way through ends on time after a load",
            "Sprocket Long Delay pasted, Started and Waited off.",
            new[] { "Press Delay Button.", "Save and load the world before Waited comes on." },
            "Waited comes on thirty seconds after the press, the load between taking none of it.",
            "Only the game saves and loads a world.")
    };

    /// <inheritdoc />
    protected override void Lay(Rig rig, Deck deck)
    {
        rig.Sprocket.Name = "Delay Automation";
        deck.Lay(new List<Fitting>
        {
            rig.Sprocket, rig.Panel(2, "Delay Button"), rig.Light(3, "Started"), rig.Light(4, "Waited"), rig.Battery(5, "Delay Battery")
        }, Vector3I.Zero, 40);
    }

    /// <inheritdoc />
    protected override void Program(Machine.Simulation sim)
    {
        var editor = sim.Editor;
        editor.NewSystem("Delay");
        editor.PressStart(SentenceText.WhenWord);
        editor.PressBlock("Delay Button");
        editor.PressChoice("button 1 is pressed");
        editor.PressPrimary();
        sim.Tick();

        Power(sim, "Started", "on");
        editor.PressAdd("delay");
        for (var i = 0; i < 3; i++)
            sim.Tick();
        var duration = ((SequencePage)editor.Current).Lengths!.Box;
        duration.Text = Seconds.ToString();
        duration.Submit!.Execute();
        sim.Tick();
        Power(sim, "Waited", "on");

        editor.GoToRoot();
        editor.SwitchSystem(editor.Program.Systems[0], true);
        sim.Tick();
    }
}
