using System.Collections.Generic;
using Sandbox.ModAPI;
using VRage.Game;

namespace Sprocket.GameTests
{
    /// <summary>
    /// Testing row "A trigger starts on a farm plot's growth and on its custom data", run on a dedicated server on the Sprocket
    /// Trigger Values blueprint: a seed planted and the plant removed start the growth triggers, which look at the plant since
    /// the game announces nothing of it, and custom data written starts the trigger the game's own event wakes.
    /// </summary>
    public sealed class TriggerValuesGameTest
    {
        const string Planted = "planted";
        const string Emptied = "emptied";
        const string Go = "go";

        static readonly VRageMath.Vector3D At = new VRageMath.Vector3D(0, 0, 1100);

        readonly string _blueprint;
        readonly GameTestReport _report;

        /// <summary>The test on the scenario's blueprint in <paramref name="blueprints" />, answering into <paramref name="report" />.</summary>
        public TriggerValuesGameTest(string blueprints, GameTestReport report)
        {
            _blueprint = System.IO.Path.Combine(blueprints ?? "", "Sprocket Trigger Values", "bp.sbc");
            _report = report;
        }

        /// <summary>The test's steps, each yielding the plugin updates to wait before the next.</summary>
        public IEnumerator<int> Run()
        {
            var pasted = new PastedBlueprint(_blueprint, At);
            var plotBlock = pasted.Find("Value Plot") as IMyFunctionalBlock;
            var growth = pasted.Find("Growth Panel") as IMyTextPanel;
            var data = pasted.Find("Data Panel") as IMyTextPanel;
            if (plotBlock == null || growth == null || data == null)
            {
                _report.Fail("trigger values", "a block of Sprocket Trigger Values is missing after the paste");
                yield break;
            }

            IMyFarmPlotLogic plot;
            if (!plotBlock.Components.TryGet(out plot))
            {
                _report.Fail("trigger values", "the game gives the farm plot no plant");
                yield break;
            }

            // Sprocket takes up the pasted blocks and switches the logic system on within a few seconds.
            yield return 5 * PluginUpdates.PerSecond;
            var before = $"before anything: growth panel \"{growth.GetText()}\", data panel \"{data.GetText()}\"";
            _report.Check("no trigger starts while nothing changes", growth.GetText() == "" && data.GetText() == "", before);

            var seeded = plot.PlantSeed(MyDefinitionId.Parse("MyObjectBuilder_SeedItem/Grain"));
            if (!seeded || !plot.IsPlantPlanted)
            {
                _report.Fail("trigger values", "the game planted no seed in the farm plot");
                yield break;
            }

            for (var look = 0; look < 50 && growth.GetText() != Planted; look++)
                yield return PluginUpdates.PerSecond / 5;

            var planted = $"seed planted: {seeded}, the game says planted {plot.IsPlantPlanted}; growth panel \"{growth.GetText()}\"";
            _report.Check("a trigger on growth starts as a plant is planted", growth.GetText() == Planted, planted);

            var removed = plot.RemovePlant(false);
            if (!removed || plot.IsPlantPlanted)
            {
                _report.Fail("trigger values", "the game removed no plant from the farm plot");
                yield break;
            }

            for (var look = 0; look < 50 && growth.GetText() != Emptied; look++)
                yield return PluginUpdates.PerSecond / 5;

            var emptied = $"plant removed: {removed}, the game says planted {plot.IsPlantPlanted}; growth panel \"{growth.GetText()}\"";
            _report.Check("a trigger on growth starts as the plot is emptied", growth.GetText() == Emptied, emptied);

            plotBlock.CustomData = Go;
            for (var look = 0; look < 50 && data.GetText() != Go; look++)
                yield return PluginUpdates.PerSecond / 5;

            _report.Check("a trigger on custom data starts as it is written", data.GetText() == Go, $"data panel \"{data.GetText()}\"");
        }
    }
}
