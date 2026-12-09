using System.Collections.Generic;
using Sandbox.ModAPI.Ingame;
using VRageMath;

namespace Sprocket.GameTests
{
    /// <summary>
    /// Testing row "A seat out in space has no altitude", run in the real game on the Sprocket Altitude blueprint, on a
    /// dedicated server and in the game client: near a planet reads as the game says, and where the game gives no altitude a
    /// step reading it shows nothing and a when on it never fires. Only the game says where a ship has an altitude.
    /// </summary>
    public sealed class AltitudeGameTest
    {
        const string InSpace = "in space";
        const string NearPlanet = "near a planet";
        const string Fired = "fired";
        const string Waiting = "waiting";

        static readonly Vector3D At = new Vector3D(0, 0, 720);

        readonly string _blueprint;
        readonly GameTestReport _report;

        /// <summary>The test on the scenario's blueprint in <paramref name="blueprints" />, answering into <paramref name="report" />.</summary>
        public AltitudeGameTest(string blueprints, GameTestReport report)
        {
            _blueprint = System.IO.Path.Combine(blueprints ?? "", "Sprocket Altitude", "bp.sbc");
            _report = report;
        }

        /// <summary>The test's steps, each yielding the plugin updates to wait before the next.</summary>
        public IEnumerator<int> Run()
        {
            var pasted = new PastedBlueprint(_blueprint, At);
            var seat = pasted.Find("Pilot Seat") as Sandbox.ModAPI.Ingame.IMyShipController;
            var planet = pasted.Find("Planet Panel") as Sandbox.ModAPI.IMyTextPanel;
            var altitude = pasted.Find("Altitude Panel") as Sandbox.ModAPI.IMyTextPanel;
            var trigger = pasted.Find("Trigger Panel") as Sandbox.ModAPI.IMyTextPanel;
            var wait = pasted.Find("Wait Panel") as Sandbox.ModAPI.IMyTextPanel;
            if (seat == null || planet == null || altitude == null || trigger == null || wait == null)
            {
                _report.Fail("altitude", "a block of Sprocket Altitude is missing after the paste");
                yield break;
            }

            // The sequence runs once a second from when Sprocket has taken up the pasted blocks; ten seconds is many runs.
            for (var look = 0; look < 50 && planet.GetText() == ""; look++)
                yield return PluginUpdates.PerSecond / 5;

            yield return 3 * PluginUpdates.PerSecond;

            double elevation;
            var near = seat.TryGetPlanetElevation(MyPlanetElevation.Surface, out elevation);
            var said = $"the game {(near ? "gives an altitude of " + elevation.ToString("0") + " m" : "gives no altitude")}; Planet Panel shows \"{planet.GetText()}\", Altitude Panel \"{altitude.GetText()}\", Trigger Panel \"{trigger.GetText()}\", Wait Panel \"{wait.GetText()}\"";
            _report.Check("near a planet reads as the game says", planet.GetText() == (near ? NearPlanet : InSpace), said);
            if (near)
            {
                _report.Check("a step shows the altitude the game gives", altitude.GetText().StartsWith("Altitude: "), said);
                _report.Check("a when on the altitude fires", trigger.GetText() == Fired, said);
                _report.Check("a step waiting for an altitude the game gives shows it", wait.GetText().StartsWith("Waited: "), said);
            }
            else
            {
                _report.Check("a step reading an altitude the game does not give shows nothing", altitude.GetText() == "", said);
                _report.Check("a when on an altitude the game does not give never fires", trigger.GetText() == "", said);
                _report.Check("a step waiting for an altitude the game does not give holds", wait.GetText() == Waiting, said);
            }
        }
    }
}
