using System.Collections.Generic;
using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Sim.Blueprints;
using Sprocket.Sim.Machine;
using VRageMath;

namespace Sprocket.Sim.Scenarios;

/// <summary>
/// A pilot seat whose altitude and whether it is near a planet are shown on panels, and a when on its altitude that shows
/// when it fires: out in space the planet panel says so, the altitude panel stays empty and the when never fires.
/// </summary>
public sealed class Altitude : Scenario
{
    /// <summary>The words the planet panel shows out in space.</summary>
    public const string InSpace = "in space";

    /// <summary>The words the planet panel shows near a planet.</summary>
    public const string NearPlanet = "near a planet";

    /// <summary>The words the trigger panel shows once the when has fired.</summary>
    public const string Fired = "fired";

    /// <summary>The words the wait panel shows before its step reads an altitude, waiting for an answer.</summary>
    public const string Waiting = "waiting";

    /// <summary>The seat whose altitude is read.</summary>
    public Seat Seat { get; private set; } = null!;

    /// <summary>The panel that says whether the seat is near a planet.</summary>
    public TextScreen PlanetPanel { get; private set; } = null!;

    /// <summary>The panel that shows the seat's altitude.</summary>
    public TextScreen AltitudePanel { get; private set; } = null!;

    /// <summary>The panel that shows when the when on the altitude has fired.</summary>
    public TextScreen TriggerPanel { get; private set; } = null!;

    /// <summary>The panel that shows an altitude read with a wait for an answer.</summary>
    public TextScreen WaitPanel { get; private set; } = null!;

    Vector3I _seat;
    Vector3I _planet;
    Vector3I _altitude;
    Vector3I _trigger;
    Vector3I _wait;

    /// <inheritdoc />
    public override string Name => "Sprocket Altitude";

    /// <inheritdoc />
    public override IReadOnlyList<GameCheck> Checks => new[]
    {
        new GameCheck("A seat out in space has no altitude",
            "Sprocket Altitude pasted out in space, its Altitude logic system switched on.",
            new[] { "Watch the three panels for five seconds.", "Open the logic system in the editor." },
            "Planet Panel shows \"in space\". Altitude Panel and Trigger Panel stay empty, and Wait Panel shows \"waiting\". The when on the altitude warns that it waits until there is one.",
            "Only the game says where a ship has an altitude; the harness's seat has one only where a test gives it.")
    };

    /// <inheritdoc />
    protected override void Lay(Rig rig, Deck deck)
    {
        rig.Sprocket.Name = "Altitude Automation";
        var seat = Seat = rig.Cockpit(2, "Pilot Seat");
        var planet = PlanetPanel = rig.TextPanel(3, "Planet Panel");
        var altitude = AltitudePanel = rig.TextPanel(4, "Altitude Panel");
        var trigger = TriggerPanel = rig.TextPanel(5, "Trigger Panel");
        var wait = WaitPanel = rig.TextPanel(7, "Wait Panel");
        deck.Lay(new List<Fitting> { rig.Sprocket, seat, planet, altitude, trigger, rig.Battery(6, "Altitude Battery"), wait }, Vector3I.Zero, 8);
        _seat = deck[seat].Position(deck.Defined(seat));
        _planet = deck[planet].Position(deck.Defined(planet));
        _altitude = deck[altitude].Position(deck.Defined(altitude));
        _trigger = deck[trigger].Position(deck.Defined(trigger));
        _wait = deck[wait].Position(deck.Defined(wait));
    }

    static string Cell(Vector3I cell)
    {
        return "(" + cell.X + " " + cell.Y + " " + cell.Z + ")";
    }

    /// <inheritdoc />
    protected override void Program(Machine.Simulation sim)
    {
        var program = "sprocket 3 alpha 7\n\n"
            + "let 'Pilot Seat' = block 'Cockpit/LargeBlockCockpitSeat' [ 2, [ " + Cell(_seat) + " ], \"Pilot Seat\" ]\n"
            + "let 'Planet Panel' = block 'TextPanel/LargeTextPanel' [ 3, [ " + Cell(_planet) + " ], \"Planet Panel\" ]\n"
            + "let 'Altitude Panel' = block 'TextPanel/LargeTextPanel' [ 4, [ " + Cell(_altitude) + " ], \"Altitude Panel\" ]\n"
            + "let 'Trigger Panel' = block 'TextPanel/LargeTextPanel' [ 5, [ " + Cell(_trigger) + " ], \"Trigger Panel\" ]\n"
            + "let 'Wait Panel' = block 'TextPanel/LargeTextPanel' [ 7, [ " + Cell(_wait) + " ], \"Wait Panel\" ]\n\n"
            + "system \"8e3b5f2a-6c41-4d97-b0a8-1f5e7c9d2a64\" as Altitude\n{\n"
            + "    every 1s run 1\n"
            + "    when altitude on [ 'Pilot Seat' ] < 100000000 then run 2\n"
            + "    every 1s run 3\n\n"
            + "    sequence 1 {\n"
            + "        if near_planet on [ 'Pilot Seat' ] then {\n"
            + "            call sprocket.show_text(\"" + NearPlanet + "\") on [ 'Planet Panel' ]\n"
            + "            call sprocket.show_text(\"Altitude: \" + altitude on [ 'Pilot Seat' ]) on [ 'Altitude Panel' ]\n"
            + "        }\n"
            + "        else {\n"
            + "            call sprocket.show_text(\"" + InSpace + "\") on [ 'Planet Panel' ]\n"
            + "        }\n"
            + "    }\n\n"
            + "    sequence 2 {\n"
            + "        call sprocket.show_text(\"" + Fired + "\") on [ 'Trigger Panel' ]\n"
            + "    }\n\n"
            + "    sequence 3 {\n"
            + "        call sprocket.show_text(\"" + Waiting + "\") on [ 'Wait Panel' ]\n"
            + "        call sprocket.show_text(\"Waited: \" + altitude(wait) on [ 'Pilot Seat' ]) on [ 'Wait Panel' ]\n"
            + "    }\n}\n";
        var editor = sim.Editor;
        var problems = ProgramReader.Load(program, editor.Program, sim.World.Values);
        if (problems != "")
            throw new System.InvalidOperationException("The Altitude program does not read: " + problems);

        editor.Program.Edited();
        editor.Invalidate();
        sim.Tick();
        editor.SwitchSystem(editor.Program.Systems[0], true);
        sim.Tick();
    }
}
