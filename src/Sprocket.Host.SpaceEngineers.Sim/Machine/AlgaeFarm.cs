using Sprocket.Sim.Fakes;
using Sandbox.ModAPI;
using VRage.ObjectBuilders;

namespace Sprocket.Sim.Machine;

/// <summary>An algae farm, the game's solar food generator, whose rate and next batch a test sets as the sun would.</summary>
public sealed class AlgaeFarm : Fitting
{
    /// <summary>An algae farm known by <paramref name="id" /> and called <paramref name="name" />, of the game's <paramref name="type" />, in the dark.</summary>
    public AlgaeFarm(long id, string name, MyObjectBuilderType type)
        : base(id, name, type, "LargeBlockAlgaeFarm", "Algae Farm")
    {
        Fit(Pretend.To<IMyFunctionalBlock>());
        Holding(Pretend.To<IMySolarFoodGenerator>()
            .Gives("ItemsPerMinute", () => ItemsPerMinute)
            .Gives("TimeRemainingUntilNextBatch", () => NextBatch)
            .Done());
    }

    /// <summary>How many items the farm makes a minute.</summary>
    public float ItemsPerMinute { get; set; }

    /// <summary>The seconds until the next batch, which the game gives as not a number while no sun reaches the farm.</summary>
    public float NextBatch { get; set; } = float.NaN;
}
