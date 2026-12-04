using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sandbox.ModAPI;

namespace Sprocket.Host.SpaceEngineers.Framework.Game.Blocks
{
    /// <summary>A food generator: how fast it makes food, and how long until its next batch.</summary>
    /// <remarks>
    /// The generator is the block's component, and the Mod API lists and finds only the values of a block's type, never those of
    /// its components. Each is Sprocket's own, through the component, as a micro emitter's are.
    /// </remarks>
    public sealed class FoodGenerator : Capability
    {
        const string Unheard = "A food generator raises no event as the sun on it comes and goes.";

        static readonly OwnValue Rate = OwnValue.Real<IMyFunctionalBlock>(block => Generator(block)?.ItemsPerMinute ?? 0f);

        // The game has no time until the next batch while no sun reaches the generator.
        static readonly OwnValue NextBatch = OwnValue.RealOrNoAnswer<IMyFunctionalBlock>(block => Seconds(Generator(block)));

        /// <inheritdoc />
        public override bool Claims(IMyTerminalBlock block)
        {
            IMySolarFoodGenerator generator;
            return block is IMyFunctionalBlock && block.Components.TryGet(out generator);
        }

        /// <inheritdoc />
        public override void Describe(EntityKind kind, IMyTerminalBlock block)
        {
            kind.WithValue("items_per_minute", "items per minute", Rate).Looked(Unheard).In(Category.Production)
                .WithValue("time_to_next_batch", "time to next batch", NextBatch).Measured(" s").Looked(Unheard).In(Category.Production);
        }

        static IMySolarFoodGenerator Generator(IMyFunctionalBlock block)
        {
            IMySolarFoodGenerator generator;
            return block.Components.TryGet(out generator) ? generator : null;
        }

        static double? Seconds(IMySolarFoodGenerator generator)
        {
            if (generator == null || float.IsNaN(generator.TimeRemainingUntilNextBatch))
                return null;

            return generator.TimeRemainingUntilNextBatch;
        }
    }
}
