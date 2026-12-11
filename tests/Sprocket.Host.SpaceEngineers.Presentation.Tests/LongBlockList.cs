using Lumel.Layout;
using Sprocket.Host.SpaceEngineers.Features.Selector;
using Sprocket.Sim.Machine;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>A selector open on a construct of thousands of lights, and how its block list is read.</summary>
static class LongBlockList
{
    /// <summary>
    /// The editor on the demo construct with <paramref name="count" /> lights more, named so they list in order, its selector
    /// open on a new task; every third light on a rotor's head where <paramref name="mixed" />, its row taller for the grid it names.
    /// </summary>
    public static Screen Open(int count, bool mixed = false)
    {
        var rig = Rig.Demo();
        var rotor = mixed ? rig.Rotor(899996, "Forward Cargo Crane Arm Rotor Over The Loading Bay") : null;
        for (var i = 0; i < count; i++)
        {
            var away = mixed && i % 3 == 0;
            if (away)
                rig.OnHeadOf(rotor!);

            rig.Light(900000 + i * 4, Light(i));
            if (away)
                rig.OnBase();
        }

        var screen = Screen.On(rig);
        screen.Editor.NewButtonSystem("Airlock");
        screen.Run(2);
        screen.Editor.PressAdd("task");
        screen.Run(5);
        return screen;
    }

    /// <summary>The name of the light numbered <paramref name="i" />.</summary>
    public static string Light(int i) => "Light " + i.ToString("D5");

    /// <summary>The block list of the selector on <paramref name="screen" />.</summary>
    public static VirtualList<long, PickRow> List(Screen screen) => InView.Lists(screen.Editor.Pick().Stages[0]).Single();

    /// <summary>The name of every block on the construct, by its id.</summary>
    public static Dictionary<long, string> Names(Screen screen) =>
        screen.Editor.World.Entities.GroupBy(entity => entity.Id).ToDictionary(group => group.Key, group => group.First().Name);

    /// <summary>The names of the blocks taken, in the order they are listed.</summary>
    public static List<string> Chosen(Screen screen) =>
        screen.Editor.Pick().Stages[0].Entries().Where(row => row.IsChosen).Select(row => row.Text).ToList();
}
