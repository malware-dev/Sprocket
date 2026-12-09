using System.Collections.Generic;
using System.Text;
using Sandbox.ModAPI;
using VRageMath;

namespace Sprocket.GameTests
{
    /// <summary>
    /// Testing row "A screen shows text built by an expression", run in the real game on the Sprocket Text Count blueprint, on a
    /// dedicated server and in the game client: the panel shows each count as it changes, reads back exactly the words written to
    /// it, and words typed over it are written over. The harness's panel is a stand-in: only the game's own panel says whether
    /// the words it reads back are the words written, which is what decides whether Sprocket writes a screen again.
    /// </summary>
    public sealed class TextCountGameTest
    {
        const string Last = "Count: 3";

        static readonly Vector3D At = new Vector3D(0, 0, 640);

        readonly string _blueprint;
        readonly GameTestReport _report;

        /// <summary>The test on the scenario's blueprint in <paramref name="blueprints" />, answering into <paramref name="report" />.</summary>
        public TextCountGameTest(string blueprints, GameTestReport report)
        {
            _blueprint = System.IO.Path.Combine(blueprints ?? "", "Sprocket Text Count", "bp.sbc");
            _report = report;
        }

        /// <summary>The test's steps, each yielding the plugin updates to wait before the next.</summary>
        public IEnumerator<int> Run()
        {
            var pasted = new PastedBlueprint(_blueprint, At);
            var panel = pasted.Find("Count Panel") as IMyTextPanel;
            if (panel == null)
            {
                _report.Fail("text count", "Count Panel is missing after the paste");
                yield break;
            }

            // The count goes up once a second from the first run, which comes once Sprocket has taken up the pasted block: a
            // fifth of a second between looks sees every count, and twenty seconds is many times what the three take.
            var shown = new List<string>();
            for (var look = 0; look < 100 && panel.GetText() != Last; look++)
            {
                var text = panel.GetText();
                if (shown.Count == 0 || shown[shown.Count - 1] != text)
                    shown.Add(text);
                yield return PluginUpdates.PerSecond / 5;
            }

            shown.Add(panel.GetText());
            var counted = string.Join(" | ", shown);
            _report.Check("a screen shows each count", counted.Contains("Count: 1 | Count: 2 | Count: 3"),
                $"the panel showed {counted}");

            // Three runs with the count unchanged: the panel says exactly the words written, read as Sprocket reads it.
            yield return 3 * PluginUpdates.PerSecond;
            var read = new StringBuilder();
            panel.ReadText(read, false);
            _report.Check("a screen reads back the words written to it", read.ToString() == Last && panel.GetText() == Last,
                $"three seconds on, the panel reads \"{read}\" and its text is \"{panel.GetText()}\"");

            panel.WriteText("Typed by a player");
            yield return 2 * PluginUpdates.PerSecond;
            _report.Check("words typed over a screen are written over", panel.GetText() == Last,
                $"two seconds after other words were written on it, the panel shows \"{panel.GetText()}\"");
        }
    }
}
