using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Game.Wiring;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using Sandbox.Definitions;
using Sandbox.ModAPI;
using VRage.Game.ModAPI;
using MyPlanetElevation = Sandbox.ModAPI.Ingame.MyPlanetElevation;

namespace Sprocket.Host.SpaceEngineers.Framework.Game.Blocks
{
    /// <summary>What every seat and remote control has: each slot of the pilot's hotbar, its target lock gained and lost, and the ship's speed; all but a cryo chamber also read the ship's gravity, mass and altitude, and whether it is near a planet.</summary>
    /// <remarks>The game runs the first slot of every page of the target-lock toolbar as a lock is gained and the second as it is lost.</remarks>
    public sealed class ShipController : Capability
    {
        const string Unheard = "The game raises no event when a ship's speed, altitude, gravity, mass or planet changes.";

        // One g in meters per second squared, as the game's gravity system counts it.
        const double G = 9.81;

        static readonly OwnValue Speed = OwnValue.Real<IMyShipController>(controller => controller.GetShipSpeed());

        static readonly OwnValue Natural = OwnValue.Real<IMyShipController>(controller => controller.GetNaturalGravity().Length() / G);

        static readonly OwnValue Artificial = OwnValue.Real<IMyShipController>(controller => controller.GetArtificialGravity().Length() / G);

        static readonly OwnValue Mass = OwnValue.Real<IMyShipController>(controller => controller.CalculateShipMass().TotalMass);

        /// <summary>An altitude of <paramref name="from" />, which has no answer outside a planet's gravity, taking what a step does then.</summary>
        static OwnValue Altitude(MyPlanetElevation from)
        {
            return OwnValue.RealOrNoAnswer<IMyShipController>(controller => Elevation(controller, from)).Taking(WithNoAnswer());
        }

        /// <summary>The field that asks what a step does where the altitude has no answer, which a step may leave out to stop.</summary>
        static Field WithNoAnswer()
        {
            var field = Field.Among("with no answer", new[] { "stop", "wait for an answer" }, new[] { OwnValue.StopsWithNoAnswer, OwnValue.WaitsForAnswer });
            field.Entry = FieldInput.Name;
            field.Choices = ChoiceTypes.NoAnswer;
            field.Default = "stop";
            field.Quiet = "stop";
            field.Lead = "or";
            field.MayBeLeftOut = true;
            return field;
        }

        static readonly OwnValue NearPlanet = OwnValue.Flag<IMyShipController>(controller => Elevation(controller, MyPlanetElevation.Surface) != null);

        /// <inheritdoc />
        public override bool Claims(IMyTerminalBlock block)
        {
            return block is IMyShipController;
        }

        /// <inheritdoc />
        /// <remarks>
        /// The ship's speed is in meters per second, its gravity in g, its mass in kilograms and its altitude in meters; the altitudes have no answer outside a planet's gravity, where near a planet is off. Each flight setting is offered where the game's terminal shows it, by tests
        /// transcribed from the game's ship controller.
        /// </remarks>
        public override void Describe(EntityKind kind, IMyTerminalBlock block)
        {
            kind.WithValue("speed", "speed", Speed).Measured(" m/s").Looked(Unheard).In(Category.Flight);

            if (!(block is IMyCryoChamber))
            {
                kind.WithValue("natural_gravity", "natural gravity", Natural).Measured(" g").Looked(Unheard).In(Category.Detection)
                    .WithValue("artificial_gravity", "artificial gravity", Artificial).Measured(" g").Looked(Unheard).In(Category.Detection)
                    .WithValue("ship_mass", "ship mass", Mass).Measured(" kg").Looked(Unheard).In(Category.State)
                    .WithValue("altitude", "altitude", Altitude(MyPlanetElevation.Surface)).Measured(" m").Looked(Unheard).In(Category.Flight)
                    .WithValue("sea_level_altitude", "altitude above sea level", Altitude(MyPlanetElevation.Sealevel)).Measured(" m").Looked(Unheard).In(Category.Flight)
                    .WithValue("near_planet", "near a planet", NearPlanet).Looked(Unheard).In(Category.Detection);
            }

            var flies = ((IMyShipController)block).CanControlShip;
            if (!flies)
                kind.Lacking("HandBrake", "Park", "DampenersOverride", "ControlThrusters", "ControlWheels", "ControlGyros");

            if (!flies || !(block is IMyCockpit))
                kind.Lacking("MainCockpit");

            if (!flies || block is IMyCryoChamber)
                kind.Lacking("HorizonIndicator");

            if (!(block is IMyCockpit) || !Locks(block))
                kind.Lacking("TargetLocking");

            IMyToolbar hotbar = Toolbars.Of(block, 1);
            if (hotbar != null && hotbar.PageCount > 0 && hotbar.SlotCount > 0)
                kind.WithPressed(1, "toolbar slot is pressed", hotbar.PageCount, hotbar.SlotCount,
                    at => $"toolbar page {at.Page}, slot {at.Slot} is pressed");

            if (Toolbars.Of(block, 3) == null)
                return;

            kind.WithSignal(new ToolbarSlot(3, 0, 1), "gets a target lock")
                .WithSignal(new ToolbarSlot(3, 0, 2), "loses its target lock");
        }

        /// <summary>How high <paramref name="controller" /> is above the ground or the sea level of the planet it is near, as <paramref name="from" /> says, in meters; null where it is near no planet.</summary>
        static double? Elevation(IMyShipController controller, MyPlanetElevation from)
        {
            double height;
            return controller.TryGetPlanetElevation(from, out height) ? height : (double?)null;
        }

        /// <summary>Whether the definition of <paramref name="block" /> allows target locking, or nothing has been loaded to say.</summary>
        static bool Locks(IMyTerminalBlock block)
        {
            var definitions = MyDefinitionManager.Static;
            var definition = definitions?.GetCubeBlockDefinition(block.BlockDefinition) as MyShipControllerDefinition;

            return definition == null || definition.TargetLockingEnabled;
        }
    }
}
