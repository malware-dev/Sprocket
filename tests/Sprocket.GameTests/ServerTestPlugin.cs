using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.Plugins;
using VRageMath;

namespace Sprocket.GameTests
{
    /// <summary>
    /// The dedicated server plugin that runs a game test once the world is ready, then stops the server. It reads the scenarios'
    /// blueprints from the folder SPROCKET_GAMETEST_BLUEPRINTS and writes its report to SPROCKET_GAMETEST_REPORT; without both it does nothing.
    /// With SPROCKET_GAMETEST_PHASE set to reload it runs the tests of a world an earlier run saved; set to joined, it stands in for
    /// the other players while a client joined to it runs its tests (Run-JoinedTests.ps1); set to before and then after, it runs
    /// the two halves of LongDelayGameTest, on the published build and on this one (Run-ConversionTests.ps1); otherwise it runs the tests
    /// SPROCKET_SERVERTEST_ONLY names, comma-separated, or every test where it names none, and saves the world for that run.
    /// </summary>
    public sealed class ServerTestPlugin : IPlugin
    {
        GameTestReport _report;
        IEnumerator<int> _steps;
        int _waiting;
        string[] _only;
        readonly HashSet<string> _played = new HashSet<string>();

        /// <inheritdoc />
        public void Init(object gameInstance)
        {
            var blueprints = Environment.GetEnvironmentVariable("SPROCKET_GAMETEST_BLUEPRINTS");
            var report = Environment.GetEnvironmentVariable("SPROCKET_GAMETEST_REPORT");
            if (string.IsNullOrEmpty(blueprints) || string.IsNullOrEmpty(report))
                return;

            _report = new GameTestReport(report);
            var only = Environment.GetEnvironmentVariable("SPROCKET_SERVERTEST_ONLY");
            _only = string.IsNullOrEmpty(only) ? null : only.Split(',');
            var phase = Environment.GetEnvironmentVariable("SPROCKET_GAMETEST_PHASE");
            _steps = phase == "reload" ? Reloaded()
                : phase == "joined" ? Joined(blueprints)
                : phase == "before" ? Later(2, new LongDelayGameTest(blueprints, report, _report).Before())
                : phase == "after" ? Later(5, new LongDelayGameTest(blueprints, report, _report).After())
                : Steps(blueprints);
        }

        /// <inheritdoc />
        /// <remarks>Called by the game once a frame. It does nothing until the world is ready, and nothing after the test ends.</remarks>
        public void Update()
        {
            if (_steps == null || MySession.Static == null || !MySession.Static.Ready)
                return;

            if (_waiting > 0)
            {
                _waiting--;
                return;
            }

            bool more;
            try
            {
                more = _steps.MoveNext();
            }
            catch (Exception exception)
            {
                _report.Fail("run", exception.ToString());
                more = false;
            }

            if (more)
            {
                _waiting = _steps.Current;
                return;
            }

            _steps = null;
            _report.Finish();

            // Ended at once rather than shut down, so the world is as the tests saved it, never as the server would on its way out.
            Environment.Exit(_report.IsClean ? 0 : 1);
        }

        /// <inheritdoc />
        public void Dispose()
        {
        }

        IEnumerator<int> Steps(string blueprints)
        {
            // Two seconds of a running world before anything is pasted into it.
            yield return 2 * PluginUpdates.PerSecond;
            SprocketClock.Check(_report, "a new world", SprocketClock.Tick(), 2);

            // Side by side, each construct at its own place, so the suite takes as long as its longest test, and Sprocket runs
            // every one of their logic systems at once.
            var together = Together(Wanted(new Dictionary<string, IEnumerator<int>>
            {
                ["stock watch"] = new StockWatchGameTest(blueprints, _report).Run(),
                ["move items"] = new MoveItemsGameTest(blueprints, _report).Run(),
                ["move amounts"] = new MoveAmountsGameTest(blueprints, _report).Run(),
                ["inventory readings"] = new InventoryReadingsGameTest(blueprints, _report).Run(),
                ["refinery moves"] = new RefineryMovesGameTest(blueprints, _report).Run(),
                ["projector"] = new ProjectorGameTest(_report).Run(),
                ["piston status"] = new PistonStatusGameTest(blueprints, _report).Run(),
                ["door"] = new DoorGameTest(_report).Run(),
                ["railgun"] = new RailgunGameTest(_report).Run(),
                ["button wiring"] = new ButtonWiringGameTest(blueprints, _report).Run(),
                ["rotor braking"] = new RotorBrakingGameTest(_report).Run(),
                ["forced door"] = new ForcedDoorGameTest(blueprints, _report).Run(),
                ["laser antenna"] = new LaserAntennaGameTest(_report).Run(),
                ["old airlock"] = new OldAirlockGameTest(blueprints, _report).Run(),
                ["head offset"] = new HeadOffsetGameTest(_report).Run(),
                ["sensor"] = new SensorGameTest(_report).Run(),
                ["dock unlocks"] = new DockUnlocksGameTest(blueprints, _report).Run(),
                ["text count"] = new TextCountGameTest(blueprints, _report).Run(),
                ["altitude"] = new AltitudeGameTest(blueprints, _report).Run(),
                ["farm"] = new FarmGameTest(blueprints, _report).Run(),
                ["trigger values"] = new TriggerValuesGameTest(blueprints, _report).Run()
            }));
            while (together.MoveNext())
                yield return together.Current;

            // Each alone, after the rest: a script run into the game's instruction limit holds up the whole server, a turret
            // aims at whatever is in its range, and the wheel test's gravity field reaches 75 m round it and it switches the
            // world's gravity drives on while it runs.
            var alone = Wanted(new Dictionary<string, IEnumerator<int>>
            {
                ["script limit"] = new ScriptLimitGameTest(blueprints, _report).Run(),
                ["turret controller"] = new TurretControllerGameTest(_report).Run(),
                ["wheel height"] = new WheelHeightGameTest(_report).Run()
            });
            foreach (var test in alone.Values)
            {
                while (test.MoveNext())
                    yield return test.Current;
            }

            // A name that matches no test is a test not played, which would otherwise read as passed.
            foreach (var name in _only ?? new string[0])
            {
                if (!_played.Contains(name))
                    _report.Fail("run", $"no test is called \"{name}\"");
            }

            // The world as the tests left it, for the run that loads it (OldAirlockReloadGameTest). The save is written in the
            // background, so it is given time to finish before the server ends.
            if (_only != null && !_played.Contains("old airlock"))
                yield break;

            MyAPIGateway.Session.Save();
            yield return 20 * PluginUpdates.PerSecond;
        }

        /// <summary>The tests of <paramref name="tests" /> that SPROCKET_SERVERTEST_ONLY names, or all of them where it names none.</summary>
        Dictionary<string, IEnumerator<int>> Wanted(Dictionary<string, IEnumerator<int>> tests)
        {
            var wanted = _only == null ? tests : tests.Where(test => Array.IndexOf(_only, test.Key) >= 0).ToDictionary(test => test.Key, test => test.Value);
            _played.UnionWith(wanted.Keys);
            return wanted;
        }

        /// <summary>
        /// Steps every one of <paramref name="tests" /> once a plugin update, each waiting out the updates it yields; a test that
        /// throws fails under its name and the rest go on.
        /// </summary>
        IEnumerator<int> Together(Dictionary<string, IEnumerator<int>> tests)
        {
            var running = tests.ToList();
            var waits = new int[running.Count];
            var left = running.Count;
            while (left > 0)
            {
                for (var i = 0; i < running.Count; i++)
                {
                    var test = running[i].Value;
                    if (test == null)
                        continue;

                    if (waits[i] > 0)
                    {
                        waits[i]--;
                        continue;
                    }

                    bool more;
                    try
                    {
                        more = test.MoveNext();
                    }
                    catch (Exception exception)
                    {
                        _report.Fail(running[i].Key, exception.ToString());
                        more = false;
                    }

                    if (more)
                        waits[i] = test.Current;
                    else
                    {
                        running[i] = new KeyValuePair<string, IEnumerator<int>>(running[i].Key, null);
                        left--;
                    }
                }

                yield return 0;
            }
        }

        /// <summary>
        /// Waits for a client to join, then pastes Sprocket Kept Count, gives it to a new NPC the client is not shared with and its
        /// programmable block to the client, so the client reaches the block's terminal and Sprocket refuses it the construct's
        /// automation (TerminalNoticeClientTest); ends once the client has left.
        /// </summary>
        IEnumerator<int> Joined(string blueprints)
        {
            // The client starts once this server is up and takes a few minutes to load: ten minutes is many times that.
            var players = new List<IMyPlayer>();
            for (var waited = 0; waited < 600 && players.Count == 0; waited++)
            {
                players.Clear();
                MyAPIGateway.Players.GetPlayers(players);
                yield return PluginUpdates.PerSecond;
            }

            _report.Check("joined client", players.Count > 0, players.Count > 0 ? $"{players[0].DisplayName} joined" : "no client joined within ten minutes");
            if (players.Count == 0)
                yield break;

            // Ten seconds for the client to spawn, then the construct thirty metres from it: in sight, and clear of it.
            yield return 10 * PluginUpdates.PerSecond;
            var near = players[0].GetPosition() + new Vector3D(0, 0, -30);
            var pasted = new PastedBlueprint(Path.Combine(blueprints, "Sprocket Kept Count", "bp.sbc"), near);
            var automation = pasted.Find("Kept Automation");
            _report.Check("joined paste", automation != null, automation != null ? "Sprocket Kept Count stands for the client" : "Kept Automation is missing after the paste");
            if (automation == null)
                yield break;

            yield return 5 * PluginUpdates.PerSecond;
            var stranger = MySession.Static.Players.CreateNewNpcIdentity("Sprocket Test Stranger");
            automation.CubeGrid.ChangeGridOwnership(stranger.IdentityId, MyOwnershipShareModeEnum.None);
            yield return 3 * PluginUpdates.PerSecond;

            // The player's own programmable block on the stranger's construct, as one placed on a grid that is not theirs: its
            // terminal opens for them, and the construct's automation is the stranger's. The player is brought to stand before it,
            // as a script moves a player, since a client does not move its own character on a server.
            // The game hands over only a block nobody owns, so it is first given up, then given.
            ((MyCubeBlock)automation).ChangeBlockOwnerRequest(0, MyOwnershipShareModeEnum.None);
            yield return 2 * PluginUpdates.PerSecond;
            ((MyCubeBlock)automation).ChangeBlockOwnerRequest(players[0].IdentityId, MyOwnershipShareModeEnum.None);
            yield return 3 * PluginUpdates.PerSecond;
            MyVisualScriptLogicProvider.SetPlayersPosition(players[0].IdentityId, automation.GetPosition() + automation.WorldMatrix.Forward * 2);
            _report.Pass("joined owner", $"Sprocket Kept Count belongs to {stranger.IdentityId}, shared with nobody, but Kept Automation to {players[0].DisplayName}");

            // Sprocket Status Pages, the player's own, beside it: the construct JoinedEditsClientTest edits and the server switches.
            var pages = new PastedBlueprint(Path.Combine(blueprints, "Sprocket Status Pages", "bp.sbc"), near + new Vector3D(40, 0, 0));
            var paged = pages.Find("Pages Automation");
            _report.Check("joined pages paste", paged != null, paged != null ? "Sprocket Status Pages stands for the client" : "Pages Automation is missing after the paste");
            if (paged != null)
            {
                yield return 3 * PluginUpdates.PerSecond;
                paged.CubeGrid.ChangeGridOwnership(players[0].IdentityId, MyOwnershipShareModeEnum.None);
            }

            // Sprocket Cockpit Press, the player's own, whose cockpit CockpitPressClientTest presses (#102).
            var pressing = new PastedBlueprint(Path.Combine(blueprints, "Sprocket Cockpit Press", "bp.sbc"), near + new Vector3D(0, 0, -40));
            var cockpit = pressing.Find("Press Cockpit");
            _report.Check("joined cockpit paste", cockpit != null, cockpit != null ? "Sprocket Cockpit Press stands for the client" : "Press Cockpit is missing after the paste");
            if (cockpit != null)
            {
                yield return 3 * PluginUpdates.PerSecond;
                cockpit.CubeGrid.ChangeGridOwnership(players[0].IdentityId, MyOwnershipShareModeEnum.None);
            }

            // The client tests run until it leaves: fifteen minutes at most. Meanwhile a logic system is switched where the client
            // asks, as a second client would switch it (#36).
            var signals = Environment.GetEnvironmentVariable("SPROCKET_GAMETEST_SIGNALS");
            var hands = string.IsNullOrEmpty(signals) ? null : new ChangingHandsServer(_report, signals, blueprints);
            for (var waited = 0; waited < 900 && players.Count > 0; waited++)
            {
                yield return PluginUpdates.PerSecond;

                // #2 once the client asks for it, played through to its end.
                if (hands != null && hands.Asked)
                {
                    var played = hands.Run(players[0], near + new Vector3D(-40, 0, 0));
                    hands = null;
                    while (played.MoveNext())
                        yield return played.Current;
                }

                if (cockpit != null && !string.IsNullOrEmpty(signals))
                    Seat((IMyCockpit)cockpit, players[0], signals);

                if (paged != null && !string.IsNullOrEmpty(signals))
                {
                    foreach (var on in new[] { false, true })
                    {
                        var switched = Switched(paged, signals, on);
                        while (switched.MoveNext())
                            yield return switched.Current;
                    }
                }

                players.Clear();
                MyAPIGateway.Players.GetPlayers(players);
            }

            _report.Check("joined client left", players.Count == 0, players.Count == 0 ? "the client left" : "the client stayed past fifteen minutes");
        }

        /// <summary>Seats <paramref name="player" /> in <paramref name="cockpit" /> where the client asks in the file seat in <paramref name="signals" />, and lets them out where it asks in unseat, answering each in seated and unseated.</summary>
        static void Seat(IMyCockpit cockpit, IMyPlayer player, string signals)
        {
            if (File.Exists(Path.Combine(signals, "seat")) && !File.Exists(Path.Combine(signals, "seated")) && player.Character != null)
            {
                cockpit.AttachPilot(player.Character);
                File.WriteAllText(Path.Combine(signals, "seated"), cockpit.CustomName);
            }

            if (File.Exists(Path.Combine(signals, "unseat")) && !File.Exists(Path.Combine(signals, "unseated")))
            {
                cockpit.RemovePilot();
                File.WriteAllText(Path.Combine(signals, "unseated"), cockpit.CustomName);
            }
        }

        /// <summary>
        /// Switches the logic system the client names in the file switch-on or switch-off in <paramref name="signals" />, of the
        /// construct <paramref name="block" /> keeps, <paramref name="on" /> through the server's own editor of it, and answers with
        /// the file switched-on or switched-off; where the client has asked and not been answered.
        /// </summary>
        IEnumerator<int> Switched(IMyTerminalBlock block, string signals, bool on)
        {
            var word = on ? "on" : "off";
            var asked = Path.Combine(signals, "switch-" + word);
            var done = Path.Combine(signals, "switched-" + word);
            if (!File.Exists(asked) || File.Exists(done))
                yield break;

            var before = Switches(block);

            var name = File.ReadAllText(asked).Trim();
            var editor = InGameEditor.Of(block);
            var found = editor != null && editor.SwitchSystem(name, on);

            _report.Check("joined server switched " + word, found, found ? $"{name} switched {word} on the server" : $"no logic system {name} on {block.CustomName} here");
            yield return 3 * PluginUpdates.PerSecond;
            var now = editor?.IsOn(name);
            _report.Note($"three seconds after, the switches the server's {block.CustomName} carries {(Switches(block) == before ? "are as they were" : "changed")}; the unit's own logic system is {(now == null ? "missing" : now.Value ? "on" : "off")}");
            File.WriteAllText(done, word);
        }

        /// <summary>Everything but the program that <paramref name="block" /> carries in its storage, the switches among it.</summary>
        static string Switches(IMyTerminalBlock block)
        {
            return string.Join(" | ", block.Storage?.Values.Where(value => !value.StartsWith("sprocket ")) ?? Enumerable.Empty<string>());
        }

        /// <summary><paramref name="test" />'s steps, after <paramref name="seconds" /> of a running world for Sprocket to take up what it loaded.</summary>
        static IEnumerator<int> Later(int seconds, IEnumerator<int> test)
        {
            yield return seconds * PluginUpdates.PerSecond;
            while (test.MoveNext())
                yield return test.Current;
        }

        IEnumerator<int> Reloaded()
        {
            // Five seconds of a running world, for Sprocket to take up the constructs it loaded.
            yield return 5 * PluginUpdates.PerSecond;
            SprocketClock.Check(_report, "a reloaded world", SprocketClock.Tick(), 2);

            var test = new OldAirlockReloadGameTest(_report).Run();
            while (test.MoveNext())
                yield return test.Current;
        }
    }
}
