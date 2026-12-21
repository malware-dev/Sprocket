using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Sandbox.ModAPI;
using SpaceEngineers.Game.Entities.Blocks;
using VRageMath;

namespace Sprocket.GameTests
{
    /// <summary>
    /// #128 on a dedicated server, in two runs on one world: the published build starts the Sprocket Long Delay blueprint's
    /// thirty-second delay and saves the world part way through it, and this build loads that world. Where
    /// <see cref="Wrapped" />, the published build's 32-bit clock is first set just short of its limit, so it wraps and goes
    /// negative before the delay starts, as the reporter's did.
    /// </summary>
    public sealed class LongDelayGameTest
    {
        /// <summary>A delay's thirty seconds in the game's ticks.</summary>
        const long Duration = 30 * 60;

        /// <summary>How far from its tick a delay may end and still be on time: a second.</summary>
        const long Leeway = 60;

        static readonly Vector3D At = new Vector3D(0, 0, 720);

        readonly string _blueprint;
        readonly string _notes;
        readonly GameTestReport _report;

        /// <summary>The test on the blueprint in <paramref name="blueprints" />, keeping what the second run needs beside <paramref name="report" />'s file.</summary>
        public LongDelayGameTest(string blueprints, string reportFile, GameTestReport report)
        {
            _blueprint = Path.Combine(blueprints ?? "", "Sprocket Long Delay", "bp.sbc");
            _notes = Path.Combine(Path.GetDirectoryName(reportFile) ?? "", "long-delay.txt");
            _report = report;
        }

        /// <summary>Whether the published build's clock is made to wrap before the delay starts.</summary>
        public static bool Wrapped => Environment.GetEnvironmentVariable("SPROCKET_GAMETEST_WRAP") == "1";

        /// <summary>The first run, on the published build: the delay started, and the world saved part way through it.</summary>
        public IEnumerator<int> Before()
        {
            if (Wrapped)
            {
                // Five seconds short of the 32-bit limit, then ten seconds on, so the clock has wrapped to a negative tick.
                var set = SetOldClock(int.MaxValue - 300);
                _report.Check("the published build's clock set short of its 32-bit limit", set == null, set ?? "");
                yield return 10 * PluginUpdates.PerSecond;
            }

            _report.Note($"the published build's clock stands at {OldClock()}");
            var pasted = new PastedBlueprint(_blueprint, At);
            var button = pasted.Find("Delay Button") as MyButtonPanel;
            var started = pasted.Find("Started") as IMyFunctionalBlock;
            var waited = pasted.Find("Waited") as IMyFunctionalBlock;
            if (button == null || started == null || waited == null)
            {
                _report.Fail("long delay", "a block of Sprocket Long Delay is missing after the paste");
                yield break;
            }

            started.Enabled = false;
            waited.Enabled = false;
            yield return 3 * PluginUpdates.PerSecond;
            button.ActivateButton(0);
            var pressed = SprocketClock.GameTime();
            File.WriteAllText(_notes, pressed.ToString());
            for (var look = 0; look < 30 && !started.Enabled; look++)
                yield return PluginUpdates.PerSecond / 6;

            _report.Check("the published build starts the delay", started.Enabled, $"Started is {(started.Enabled ? "on" : "off")}");

            if (Wrapped)
            {
                // Five seconds past the delay's whole length, by the game's time: the published build on a negative clock never ends it.
                while (SprocketClock.GameTime() < pressed + Duration + 5 * 60)
                    yield return PluginUpdates.PerSecond / 6;
                _report.Check("the published build leaves a delay on a negative clock unended (#128 reproduced)", !waited.Enabled,
                    $"{(SprocketClock.GameTime() - pressed) / 60.0:0.0} s of game time after the press Waited is {(waited.Enabled ? "on" : "off")}, the clock at {OldClock()}");
            }
            else
            {
                while (SprocketClock.GameTime() < pressed + Duration / 3)
                    yield return PluginUpdates.PerSecond / 6;
                _report.Check("the delay is still running when the world is saved", !waited.Enabled,
                    $"{(SprocketClock.GameTime() - pressed) / 60.0:0.0} s of game time after the press Waited is {(waited.Enabled ? "on" : "off")}");
            }

            File.AppendAllText(_notes, " " + SprocketClock.GameTime());
            MyAPIGateway.Session.Save();
            yield return 20 * PluginUpdates.PerSecond;
        }

        /// <summary>The second run, on this build: the saved delay ends when it should, and a new one takes its thirty seconds.</summary>
        public IEnumerator<int> After()
        {
            var loaded = SprocketClock.GameTime();
            var blocks = WorldBlocks.Named();
            var button = WorldBlocks.Block<MyButtonPanel>(blocks, "Delay Button");
            var waited = WorldBlocks.Block<IMyFunctionalBlock>(blocks, "Waited");
            var notes = File.Exists(_notes) ? File.ReadAllText(_notes).Split(' ') : new string[0];
            long pressed;
            long saved;
            if (button == null || waited == null || notes.Length != 2 || !long.TryParse(notes[0], out pressed) || !long.TryParse(notes[1], out saved))
            {
                _report.Fail("long delay", "the saved world has no Sprocket Long Delay, or the first run left no note of its press");
                yield break;
            }

            SprocketClock.Check(_report, "a world the published build saved", SprocketClock.Tick(), 2);

            long ended = -1;
            for (var until = loaded + Duration + 10 * 60; ended < 0 && SprocketClock.GameTime() < until;)
            {
                if (waited.Enabled)
                    ended = SprocketClock.GameTime();
                else
                    yield return PluginUpdates.PerSecond / 6;
            }

            if (Wrapped)
            {
                // The published build pinned the delay's end again every tick, a whole delay on, so it ends a whole delay after
                // the save, the game's time carrying on from the save to the load.
                _report.Check("a delay frozen on a negative clock ends a whole delay after the save", ended >= 0 && Math.Abs(ended - (saved + Duration)) <= Leeway,
                    ended < 0 ? "Waited never came on" : $"Waited came on {(ended - saved) / 60.0:0.00} s of game time after the save");
            }
            else
            {
                _report.Check("a delay saved part way through ends on time after the load", ended >= 0 && Math.Abs(ended - (pressed + Duration)) <= Leeway,
                    ended < 0 ? "Waited never came on" : $"Waited came on {(ended - pressed) / 60.0:0.00} s of game time after the press, the load {(loaded - pressed) / 60.0:0.0} s after it");
            }

            // A delay started on this build takes its thirty seconds.
            waited.Enabled = false;
            yield return PluginUpdates.PerSecond;
            button.ActivateButton(0);
            var again = SprocketClock.GameTime();
            ended = -1;
            for (var until = again + Duration + 10 * 60; ended < 0 && SprocketClock.GameTime() < until;)
            {
                if (waited.Enabled)
                    ended = SprocketClock.GameTime();
                else
                    yield return PluginUpdates.PerSecond / 6;
            }

            _report.Check("a delay started after the load takes its thirty seconds", ended >= 0 && Math.Abs(ended - (again + Duration)) <= Leeway,
                ended < 0 ? "Waited never came on" : $"Waited came on {(ended - again) / 60.0:0.00} s after the press");
        }

        /// <summary>The published build's session, which keeps its 32-bit clock as the game's frame plus an offset in its memory.</summary>
        static object OldMemories()
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var session = assembly.GetType("Sprocket.Host.SpaceEngineers.SprocketSession", false);
                var current = session?.GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
                if (current != null)
                    return current.GetType().GetField("_memories", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(current);
            }

            return null;
        }

        /// <summary>Sets the published build's clock to <paramref name="tick" />, answering why it could not, or null.</summary>
        static string SetOldClock(int tick)
        {
            var memories = OldMemories();
            var offset = memories?.GetType().GetField("_offset", BindingFlags.Instance | BindingFlags.NonPublic);
            if (offset == null || offset.FieldType != typeof(int))
                return "the published build's clock offset was not found";

            offset.SetValue(memories, unchecked(tick - MyAPIGateway.Session.GameplayFrameCounter));
            return null;
        }

        /// <summary>The published build's clock, or "?" where it is not found.</summary>
        static string OldClock()
        {
            var tick = SprocketClock.Tick();
            return tick.HasValue ? tick.Value.ToString() : "?";
        }
    }
}
