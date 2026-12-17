using System.Collections.Generic;
using Sprocket.Host.SpaceEngineers.Framework.Language.Format;
using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Sim.Blueprints;
using Sprocket.Sim.Machine;
using VRageMath;

namespace Sprocket.Sim.Scenarios;

/// <summary>
/// A farm plot whose triggers start on values that come as no moments: its growth, which the game announces nothing of and is
/// looked at, and its custom data, which the game announces. Each trigger writes on a panel what started it.
/// </summary>
public sealed class TriggerValues : Scenario
{
    /// <summary>The words the growth panel shows once a plant is planted.</summary>
    public const string Planted = "planted";

    /// <summary>The words the growth panel shows once the plot is empty again.</summary>
    public const string Emptied = "emptied";

    /// <summary>The custom data that starts the data trigger, and the words it shows.</summary>
    public const string Go = "go";

    /// <summary>The farm plot the triggers watch.</summary>
    public FarmPlot Plot { get; private set; } = null!;

    /// <summary>The panel the growth triggers write on.</summary>
    public TextScreen GrowthPanel { get; private set; } = null!;

    /// <summary>The panel the custom data trigger writes on.</summary>
    public TextScreen DataPanel { get; private set; } = null!;

    readonly Dictionary<string, Vector3I> _cells = new();

    /// <inheritdoc />
    public override string Name => "Sprocket Trigger Values";

    /// <inheritdoc />
    public override IReadOnlyList<GameCheck> Checks => new[]
    {
        new GameCheck("A trigger starts on a farm plot's growth and on its custom data",
            "Sprocket Trigger Values pasted out in space, its Trigger Values logic system switched on.",
            new[] { "Plant a seed in Value Plot.", "Remove the plant.", "Write go in Value Plot's custom data." },
            "Growth Panel shows \"planted\", then \"emptied\". Data Panel shows \"go\".",
            "Only the game has the farm plot's plant, and says when custom data changes.")
    };

    /// <inheritdoc />
    protected override void Lay(Rig rig, Deck deck)
    {
        rig.Sprocket.Name = "Trigger Values Automation";
        var plot = Plot = rig.FarmPlot(2, "Value Plot");
        var growth = GrowthPanel = rig.TextPanel(3, "Growth Panel");
        var data = DataPanel = rig.TextPanel(4, "Data Panel");
        deck.Lay(new List<Fitting> { rig.Sprocket, plot, growth, data, rig.Battery(5, "Value Battery") }, Vector3I.Zero, 8);
        foreach (var fitting in new Fitting[] { plot, growth, data })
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
        var program = ScriptFormat.Line + "\n\n"
            + Let("Value Plot", "FunctionalBlock/LargeBlockFarmPlot", 2)
            + Let("Growth Panel", "TextPanel/LargeTextPanel", 3)
            + Let("Data Panel", "TextPanel/LargeTextPanel", 4) + "\n"
            + "system \"5e8b2c47-0d9a-4f13-b6e2-7a1c3d9f0e85\" as 'Trigger Values'\n{\n"
            + "    when any sprocket.growth on [ 'Value Plot' ] != empty then run 1\n"
            + "    when any sprocket.growth on [ 'Value Plot' ] == empty then run 2\n"
            + "    when any sprocket.custom_data on [ 'Value Plot' ] == \"" + Go + "\" then run 3\n\n"
            + "    sequence 1 {\n        call sprocket.show_text(\"" + Planted + "\") on [ 'Growth Panel' ]\n    }\n\n"
            + "    sequence 2 {\n        call sprocket.show_text(\"" + Emptied + "\") on [ 'Growth Panel' ]\n    }\n\n"
            + "    sequence 3 {\n        call sprocket.show_text(\"" + Go + "\") on [ 'Data Panel' ]\n    }\n}\n";
        var editor = sim.Editor;
        var problems = ProgramReader.Load(program, editor.Program, sim.World.Values);
        if (problems != "")
            throw new System.InvalidOperationException("The Trigger Values program does not read: " + problems);

        editor.Program.Edited();
        editor.Invalidate();
        sim.Tick();
        editor.SwitchSystem(editor.Program.Systems[0], true);
        sim.Tick();
    }
}
