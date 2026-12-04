using Sprocket.Sim.Fakes;
using Sandbox.ModAPI.Ingame;
using VRage.ObjectBuilders;
using VRageMath;
using IMyRemoteControl = Sandbox.ModAPI.IMyRemoteControl;

namespace Sprocket.Sim.Machine;

/// <summary>A remote control on the rig, which can fly the ship and reads its speed, gravity and mass as they are set.</summary>
/// <remarks>Nothing flies: the rig models no flight.</remarks>
public sealed class Remote : Fitting
{
    /// <summary>A remote control, <paramref name="id" />, called <paramref name="name" />, of the block type <paramref name="type" /> and <paramref name="subtype" />, shown as <paramref name="display" />.</summary>
    public Remote(long id, string name, MyObjectBuilderType type, string subtype, string display)
        : base(id, name, type, subtype, display)
    {
        Fit(Pretend.To<IMyRemoteControl>()
            .Gives("CanControlShip", () => true)
            .Does("GetShipSpeed", () => Speed)
            .Does("GetNaturalGravity", () => Natural)
            .Does("GetArtificialGravity", () => Artificial)
            .Does("CalculateShipMass", () => new MyShipMass(Mass, Mass, Mass))
            .Does("TryGetPlanetElevation", arguments => Elevation((MyPlanetElevation)arguments[0], arguments)));
    }

    /// <summary>How fast the ship moves, in meters a second.</summary>
    public double Speed { get; set; }

    /// <summary>The pull of a planet on the ship, in meters a second squared.</summary>
    public Vector3D Natural { get; set; }

    /// <summary>The pull of gravity generators on the ship, in meters a second squared.</summary>
    public Vector3D Artificial { get; set; }

    /// <summary>What the ship weighs, cargo included, in kilograms.</summary>
    public float Mass { get; set; }

    /// <summary>How high the ship is above the ground below it, in meters, or null where it is near no planet.</summary>
    public double? Altitude { get; set; }

    /// <summary>How high the ship is above the sea level of the planet it is near, in meters, or null where it is near no planet.</summary>
    public double? SeaLevel { get; set; }

    /// <summary>The height <paramref name="from" /> says into the second of <paramref name="arguments" />, as the game gives it; false where the ship is near no planet.</summary>
    object Elevation(MyPlanetElevation from, object[] arguments)
    {
        var height = from == MyPlanetElevation.Surface ? Altitude : SeaLevel;
        arguments[1] = height ?? double.PositiveInfinity;
        return height.HasValue;
    }
}
