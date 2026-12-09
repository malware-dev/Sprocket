using System.Collections.Generic;
using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Sim.Blueprints;
using Sprocket.Sim.Machine;
using VRageMath;

namespace Sprocket.Sim.Scenarios;

/// <summary>A text panel showing a count built by an expression, which counts to three and then stays.</summary>
public sealed class TextCount : Scenario
{
    /// <summary>The words the panel shows once the count has stopped.</summary>
    public const string Last = "Count: 3";

    /// <summary>The text panel the count is shown on.</summary>
    public TextScreen Panel { get; private set; } = null!;

    Vector3I _cell;

    /// <inheritdoc />
    public override string Name => "Sprocket Text Count";

    /// <inheritdoc />
    public override IReadOnlyList<GameCheck> Checks => new[]
    {
        new GameCheck("A screen shows text built by an expression",
            "Sprocket Text Count pasted, its Count logic system switched on.",
            new[]
            {
                "Watch Count Panel for five seconds.",
                "Type other words on Count Panel in its terminal."
            },
            "Count Panel shows \"Count: 1\", \"Count: 2\" and \"Count: 3\", a second apart, and stays at \"Count: 3\". Within a second of typing, it shows \"Count: 3\" again.",
            "Only the game's own panel says whether the words it reads back are the words written to it, which is what decides whether a screen is written again.")
    };

    /// <inheritdoc />
    protected override void Lay(Rig rig, Deck deck)
    {
        rig.Sprocket.Name = "Count Automation";
        Panel = rig.TextPanel(2, "Count Panel");
        deck.Lay(new List<Fitting> { rig.Sprocket, Panel, rig.Battery(3, "Count Battery") }, Vector3I.Zero, 8);
        _cell = deck[Panel].Position(deck.Defined(Panel));
    }

    /// <inheritdoc />
    protected override void Program(Machine.Simulation sim)
    {
        var program = "sprocket 3 alpha 4\n\n"
            + "let 'Count Panel' = block 'TextPanel/LargeTextPanel' [ 2, [ (" + _cell.X + " " + _cell.Y + " " + _cell.Z + ") ], \"Count Panel\" ]\n\n"
            + "system \"5c1d7a2e-3f48-4b9a-8e06-d2a4c6b81f37\" as Count\n{\n"
            + "    let count = 0\n\n"
            + "    every 1s run 1\n\n"
            + "    sequence 1 {\n"
            + "        if count < 3 then {\n"
            + "            set count to count + 1\n"
            + "        }\n"
            + "        call sprocket.show_text(\"Count: \" + count) on [ 'Count Panel' ]\n"
            + "    }\n}\n";
        var editor = sim.Editor;
        var problems = ProgramReader.Load(program, editor.Program, sim.World.Values);
        if (problems != "")
            throw new System.InvalidOperationException("The Text Count program does not read: " + problems);

        editor.Program.Edited();
        editor.Invalidate();
        sim.Tick();
        editor.SwitchSystem(editor.Program.Systems[0], true);
        sim.Tick();
    }
}
