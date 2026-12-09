using System.Collections.Generic;
using System.Globalization;
using Sandbox.ModAPI;

namespace Sprocket.GameTests
{
    /// <summary>
    /// Testing row "A farm plot and an algae farm show their readings", run in the real game on the Sprocket Farm blueprint,
    /// on a dedicated server and in the game client: each panel shows what the block's own component says, and the time to
    /// the next batch waits while the game gives none. Only the game has the components the readings come from.
    /// </summary>
    public sealed class FarmGameTest
    {
        const string Waiting = "waiting";

        static readonly VRageMath.Vector3D At = new VRageMath.Vector3D(0, 0, 800);

        readonly string _blueprint;
        readonly GameTestReport _report;

        /// <summary>The test on the scenario's blueprint in <paramref name="blueprints" />, answering into <paramref name="report" />.</summary>
        public FarmGameTest(string blueprints, GameTestReport report)
        {
            _blueprint = System.IO.Path.Combine(blueprints ?? "", "Sprocket Farm", "bp.sbc");
            _report = report;
        }

        /// <summary>The test's steps, each yielding the plugin updates to wait before the next.</summary>
        public IEnumerator<int> Run()
        {
            var pasted = new PastedBlueprint(_blueprint, At);
            var plotBlock = pasted.Find("Farm Plot") as IMyFunctionalBlock;
            var algaeBlock = pasted.Find("Algae Farm") as IMyFunctionalBlock;
            var growth = pasted.Find("Growth Panel") as IMyTextPanel;
            var crop = pasted.Find("Crop Panel") as IMyTextPanel;
            var rate = pasted.Find("Rate Panel") as IMyTextPanel;
            var batch = pasted.Find("Batch Panel") as IMyTextPanel;
            if (plotBlock == null || algaeBlock == null || growth == null || crop == null || rate == null || batch == null)
            {
                _report.Fail("farm", "a block of Sprocket Farm is missing after the paste");
                yield break;
            }

            IMyFarmPlotLogic plot;
            IMySolarFoodGenerator algae;
            if (!plotBlock.Components.TryGet(out plot) || !algaeBlock.Components.TryGet(out algae))
            {
                _report.Fail("farm", "the game gives the farm plot no plant or the algae farm no food generator");
                yield break;
            }

            // The sequences run once a second from when Sprocket has taken up the pasted blocks; ten seconds is many runs.
            for (var look = 0; look < 50 && growth.GetText() == ""; look++)
                yield return PluginUpdates.PerSecond / 5;

            yield return 3 * PluginUpdates.PerSecond;

            // The farm works out its sun once in a hundred ticks after the paste, and has no time to its next batch until then; a
            // step waiting for an answer looks again twice a second, so an answer that has only just come is given a few looks to
            // reach the panel. A farm with no sun gives no answer in all ten seconds.
            for (var look = 0; look < 50 && batch.GetText() == Waiting; look++)
                yield return PluginUpdates.PerSecond / 5;

            // The farm's rate changes with the same working-out, and the panels are written once a second.
            yield return 2 * PluginUpdates.PerSecond;

            var stage = !plot.IsPlantPlanted ? "empty" : !plot.IsAlive ? "dead" : plot.IsPlantFullyGrown ? "ready" : "growing";
            var next = algae.TimeRemainingUntilNextBatch;
            var said = $"the game says {stage}, crop {plot.OutputItemAmount}, {algae.ItemsPerMinute} items a minute, next batch {next}; "
                + $"the panels show \"{growth.GetText()}\", \"{crop.GetText()}\", \"{rate.GetText()}\", \"{batch.GetText()}\"";
            _report.Check("a farm plot's growth reads as the game says", growth.GetText() == "Growth: " + stage, said);
            _report.Check("a farm plot's crop amount reads as the game says", crop.GetText() == "Crop: " + plot.OutputItemAmount, said);
            _report.Check("an algae farm's items per minute read as the game says", Near(rate.GetText(), "Rate: ", algae.ItemsPerMinute, 0.01), said);
            if (float.IsNaN(next))
                _report.Check("a step waiting for a next batch the game does not give holds", batch.GetText() == Waiting, said);
            else
                _report.Check("a step shows the time to the next batch the game gives", Near(batch.GetText(), "Batch: ", next, 2), said);
        }

        // Whether text is lead followed by a number within margin of expected.
        static bool Near(string text, string lead, double expected, double margin)
        {
            double shown;
            return text.StartsWith(lead)
                && double.TryParse(text.Substring(lead.Length), NumberStyles.Float, CultureInfo.InvariantCulture, out shown)
                && System.Math.Abs(shown - expected) <= margin;
        }
    }
}
