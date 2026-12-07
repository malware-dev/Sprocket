using Sprocket.Sim.Fakes;
using Sandbox.ModAPI;
using VRage.ObjectBuilders;

namespace Sprocket.Sim.Machine;

/// <summary>A farm plot, whose plant a test plants, grows, kills or harvests by setting what its component says.</summary>
public sealed class FarmPlot : Fitting
{
    /// <summary>A farm plot known by <paramref name="id" /> and called <paramref name="name" />, of the game's <paramref name="type" />, empty.</summary>
    public FarmPlot(long id, string name, MyObjectBuilderType type)
        : base(id, name, type, "LargeBlockFarmPlot", "Farm Plot")
    {
        Fit(Pretend.To<IMyFunctionalBlock>());
        Holding(Pretend.To<IMyFarmPlotLogic>()
            .Gives("IsPlantPlanted", () => Planted)
            .Gives("IsAlive", () => Alive)
            .Gives("IsPlantFullyGrown", () => Grown)
            .Gives("OutputItemAmount", () => Planted ? Crop : 0)
            .Done());
    }

    /// <summary>Whether a plant is planted.</summary>
    public bool Planted { get; set; }

    /// <summary>Whether the plant is alive.</summary>
    public bool Alive { get; set; } = true;

    /// <summary>Whether the plant is fully grown.</summary>
    public bool Grown { get; set; }

    /// <summary>How many items a harvest of the planted plant gives.</summary>
    public int Crop { get; set; }
}
