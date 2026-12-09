using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sandbox.ModAPI;

namespace Sprocket.Host.SpaceEngineers.Framework.Game.Blocks
{
    /// <summary>A farm plot's plant: how far it has grown, and how much a harvest gives.</summary>
    /// <remarks>
    /// The plant is the farm plot's component, and the Mod API lists and finds only the values of a block's type, never those of
    /// its components. Each is Sprocket's own, through the component, as a micro emitter's are.
    /// </remarks>
    public sealed class Planting : Capability
    {
        const string Unheard = "A farm plot raises no event that says its plant has grown, been planted, harvested or died.";

        static readonly OwnValue Growth = OwnValue.OneOf<IMyFunctionalBlock>(ChoiceTypes.PlantGrowth, block => Stage(Plant(block)));

        static readonly OwnValue Crop = OwnValue.Integer<IMyFunctionalBlock>(block => Plant(block)?.OutputItemAmount ?? 0);

        /// <inheritdoc />
        public override bool Claims(IMyTerminalBlock block)
        {
            IMyFarmPlotLogic plant;
            return block is IMyFunctionalBlock && block.Components.TryGet(out plant);
        }

        /// <inheritdoc />
        public override void Describe(EntityKind kind, IMyTerminalBlock block)
        {
            kind.WithValue("growth", "growth", Growth).Looked(Unheard).In(Category.Production)
                .WithValue("crop_amount", "crop amount", Crop).Looked(Unheard).In(Category.Production);
        }

        static IMyFarmPlotLogic Plant(IMyFunctionalBlock block)
        {
            IMyFarmPlotLogic plant;
            return block.Components.TryGet(out plant) ? plant : null;
        }

        // The position of the plant's growth among ChoiceTypes.PlantGrowth's choices: empty, growing, ready, dead.
        static int Stage(IMyFarmPlotLogic plant)
        {
            if (plant == null || !plant.IsPlantPlanted)
                return 0;

            if (!plant.IsAlive)
                return 3;

            return plant.IsPlantFullyGrown ? 2 : 1;
        }
    }
}
