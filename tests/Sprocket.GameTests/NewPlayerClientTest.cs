using System.Collections.Generic;
using System.IO;
using VRage.FileSystem;

namespace Sprocket.GameTests
{
    /// <summary>
    /// A player new to Sprocket in the game client, on Kept Automation, with the test's own user data holding no Sprocket
    /// settings file: the editor opens with no what's-new bubble due or hanging, at home, in a logic system or in the library,
    /// and writes the current release as seen into a new settings file, so the next opening offers none either. The harness
    /// cannot show this: it is the game's own storage, read and written by the real editor.
    /// </summary>
    /// <remarks>Played only when named, alone with the kept part, since every other run writes an existing player's file.</remarks>
    public sealed class NewPlayerClientTest
    {
        const string Block = "Kept Automation";
        const string KeptSystem = "Kept Here";
        const string Library = "Library";

        readonly EditorTour _tour;
        readonly GameTestReport _report;

        /// <summary>The test, pictured by <paramref name="tour" />, answering into <paramref name="report" />.</summary>
        public NewPlayerClientTest(EditorTour tour, GameTestReport report)
        {
            _tour = tour;
            _report = report;
        }

        /// <summary>The settings file the editor keeps for the player, in the game's global storage of the test's user data.</summary>
        static string SettingsFile => Path.Combine(MyFileSystem.UserDataPath, "Storage", "sprocket.ini");

        /// <summary>The test's steps, each yielding the plugin updates to wait before the next.</summary>
        public IEnumerator<int> Run()
        {
            _report.Check("new player has no settings file", !File.Exists(SettingsFile),
                $"before the editor opens, {SettingsFile} {(File.Exists(SettingsFile) ? "is there: " + File.ReadAllText(SettingsFile) : "is not there")}");

            var editor = _tour.Open(EditorTour.Named(Block), Block);
            if (editor == null)
                yield break;

            yield return 2 * PluginUpdates.PerSecond;

            _report.Check("new player meets no callout at home", editor.DueCallouts().Count == 0 && editor.ShownCallout() == null,
                $"due: {string.Join(", ", editor.DueCallouts())}; bubble hanging {editor.ShownCallout() ?? "none"}");
            var seen = editor.SeenRelease();
            _report.Check("new player's release is recorded", seen != null,
                $"the release recorded as seen is {seen ?? "none"}");
            var written = File.Exists(SettingsFile) ? File.ReadAllText(SettingsFile) : null;
            _report.Check("new player's release is written", written != null && written.Contains("[Player]") && written.Contains("seen=" + seen),
                written == null ? $"{SettingsFile} is not there after the editor opened" : $"{SettingsFile} says: {written.Replace("\r", "").Replace("\n", " | ")}");
            var shot = _tour.Tour(editor, new[] { new[] { "new player home", "stay" } }, "");
            while (shot.MoveNext())
                yield return shot.Current;

            editor.Press(KeptSystem);
            yield return 2 * PluginUpdates.PerSecond;
            _report.Check("new player meets no callout in a logic system", editor.ShownCallout() == null,
                $"in {KeptSystem} the bubble hanging is {editor.ShownCallout() ?? "none"}");
            shot = _tour.Tour(editor, new[] { new[] { "new player logic system", "stay" } }, "");
            while (shot.MoveNext())
                yield return shot.Current;

            editor.Home();
            yield return PluginUpdates.PerSecond;
            editor.Press(Library);
            yield return 2 * PluginUpdates.PerSecond;
            _report.Check("new player meets no callout in the library", editor.ShownCallout() == null,
                $"in the library the bubble hanging is {editor.ShownCallout() ?? "none"}");
            shot = _tour.Tour(editor, new[] { new[] { "new player library", "stay" } }, "");
            while (shot.MoveNext())
                yield return shot.Current;

            _tour.Close();
            yield return 2 * PluginUpdates.PerSecond;

            editor = _tour.Open(EditorTour.Named(Block), Block);
            if (editor == null)
                yield break;

            yield return 2 * PluginUpdates.PerSecond;
            _report.Check("new player opening again meets no callout", editor.DueCallouts().Count == 0 && editor.ShownCallout() == null && editor.SeenRelease() == seen,
                $"due: {string.Join(", ", editor.DueCallouts())}; bubble hanging {editor.ShownCallout() ?? "none"}; release seen {editor.SeenRelease() ?? "none"}");

            _tour.Close();
            yield return PluginUpdates.PerSecond;
        }
    }
}
