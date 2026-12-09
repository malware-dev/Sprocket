using System.Collections.Generic;
using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Sim.Blueprints;
using Sprocket.Sim.Machine;
using VRageMath;

namespace Sprocket.Sim.Scenarios;

/// <summary>
/// A farm plot and an algae farm whose readings are shown on panels: the plot's growth and crop amount, the farm's items per
/// minute, and the time to its next batch, read with a wait for an answer so that no sun holds the step rather than ending it.
/// </summary>
public sealed class Farm : Scenario
{
    /// <summary>The words the batch panel shows before its step reads the time to the next batch.</summary>
    public const string Waiting = "waiting";

    /// <summary>The farm plot whose plant is read.</summary>
    public FarmPlot Plot { get; private set; } = null!;

    /// <summary>The algae farm whose food is read.</summary>
    public AlgaeFarm Algae { get; private set; } = null!;

    /// <summary>The panel that shows the plot's growth.</summary>
    public TextScreen GrowthPanel { get; private set; } = null!;

    /// <summary>The panel that shows the plot's crop amount.</summary>
    public TextScreen CropPanel { get; private set; } = null!;

    /// <summary>The panel that shows the algae farm's items per minute.</summary>
    public TextScreen RatePanel { get; private set; } = null!;

    /// <summary>The panel that shows the time to the algae farm's next batch.</summary>
    public TextScreen BatchPanel { get; private set; } = null!;

    readonly Dictionary<string, Vector3I> _cells = new();

    /// <inheritdoc />
    public override string Name => "Sprocket Farm";

    /// <inheritdoc />
    public override IReadOnlyList<GameCheck> Checks => new[]
    {
        new GameCheck("A farm plot and an algae farm show their readings",
            "Sprocket Farm pasted out in space, its Farm logic system switched on.",
            new[] { "Watch the four panels for five seconds." },
            "Growth Panel shows \"Growth: empty\" and Crop Panel \"Crop: 0\". Rate Panel shows the farm's items per minute. Batch Panel shows the time to the next batch, or \"waiting\" while no sun reaches the farm.",
            "Only the game has the farm plot's and the algae farm's components; the harness stands in for them.")
    };

    /// <inheritdoc />
    protected override void Lay(Rig rig, Deck deck)
    {
        rig.Sprocket.Name = "Farm Automation";
        var plot = Plot = rig.FarmPlot(2, "Farm Plot");
        var algae = Algae = rig.AlgaeFarm(3, "Algae Farm");
        var growth = GrowthPanel = rig.TextPanel(4, "Growth Panel");
        var crop = CropPanel = rig.TextPanel(5, "Crop Panel");
        var rate = RatePanel = rig.TextPanel(6, "Rate Panel");
        var batch = BatchPanel = rig.TextPanel(7, "Batch Panel");
        deck.Lay(new List<Fitting> { rig.Sprocket, plot, algae, growth, crop, rate, batch, rig.Battery(8, "Farm Battery") }, Vector3I.Zero, 8);
        foreach (var fitting in new Fitting[] { plot, algae, growth, crop, rate, batch })
            _cells[fitting.Name] = deck[fitting].Position(deck.Defined(fitting));
    }

    string Let(string name, string type, long id)
    {
        var cell = _cells[name];
        return "let '" + name + "' = block '" + type + "' [ " + id + ", [ (" + cell.X + " " + cell.Y + " " + cell.Z + ") ], \"" + name + "\" ]\n";
    }

    /// <inheritdoc />
    protected override void Program(Machine.Simulation sim)
    {
        var program = "sprocket 3 alpha 7\n\n"
            + Let("Farm Plot", "FunctionalBlock/LargeBlockFarmPlot", 2)
            + Let("Algae Farm", "FunctionalBlock/LargeBlockAlgaeFarm", 3)
            + Let("Growth Panel", "TextPanel/LargeTextPanel", 4)
            + Let("Crop Panel", "TextPanel/LargeTextPanel", 5)
            + Let("Rate Panel", "TextPanel/LargeTextPanel", 6)
            + Let("Batch Panel", "TextPanel/LargeTextPanel", 7) + "\n"
            + "system \"3f7c2e91-5b8a-4d06-a1e4-9c2b7d5f8e13\" as Farm\n{\n"
            + "    every 1s run 1\n"
            + "    every 1s run 2\n\n"
            + "    sequence 1 {\n"
            + "        call sprocket.show_text(\"Growth: \" + growth on [ 'Farm Plot' ]) on [ 'Growth Panel' ]\n"
            + "        call sprocket.show_text(\"Crop: \" + crop_amount on [ 'Farm Plot' ]) on [ 'Crop Panel' ]\n"
            + "        call sprocket.show_text(\"Rate: \" + items_per_minute on [ 'Algae Farm' ]) on [ 'Rate Panel' ]\n"
            + "    }\n\n"
            + "    sequence 2 {\n"
            + "        call sprocket.show_text(\"" + Waiting + "\") on [ 'Batch Panel' ]\n"
            + "        call sprocket.show_text(\"Batch: \" + time_to_next_batch(wait) on [ 'Algae Farm' ]) on [ 'Batch Panel' ]\n"
            + "    }\n}\n";
        var editor = sim.Editor;
        var problems = ProgramReader.Load(program, editor.Program, sim.World.Values);
        if (problems != "")
            throw new System.InvalidOperationException("The Farm program does not read: " + problems);

        editor.Program.Edited();
        editor.Invalidate();
        sim.Tick();
        editor.SwitchSystem(editor.Program.Systems[0], true);
        sim.Tick();
    }
}
