using System;
using System.Collections.Generic;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;

namespace Sprocket.Host.SpaceEngineers.Framework.Storage.Memory
{
    /// <summary>What the world remembers of Sprocket while it runs: Sprocket's clock, each player's settings, and each construct's state until it is claimed.</summary>
    /// <remarks>
    /// Every tick stored is on Sprocket's clock, which counts the game's frames and carries on from where the world was saved,
    /// since the game's frame counter starts from nought each session. It is 64 bits and only goes up, so it never wraps and
    /// never goes negative. A world with no clock stored starts it from the game's time, which has counted every tick of the
    /// world, so it starts no earlier than the clock Sprocket had in that world before, unless an admin has set the game's date
    /// back.
    /// Read whole as the world loads and written whole as it saves.
    /// </remarks>
    public sealed class Memories
    {
        /// <summary>The name of the world's file the memory is stored in.</summary>
        public const string File = "state";

        readonly IBinary _binary;
        readonly Dictionary<long, ConstructMemory> _unclaimed = new Dictionary<long, ConstructMemory>();

        readonly Dictionary<long, PlayerMemory> _players = new Dictionary<long, PlayerMemory>();


        long _now;
        int _frame;

        /// <summary>The codec the world's memory is packed with, which a construct's block and a copy's memory are packed with too.</summary>
        public IBinary Binary => _binary;

        /// <summary>Memories turned to and from text by <paramref name="binary" />.</summary>
        public Memories(IBinary binary)
        {
            _binary = binary;
        }

        /// <summary>Why what the world held would not read, or empty where it read or there was nothing.</summary>
        public string Trouble { get; private set; } = "";

        /// <summary>Sprocket's clock on the game's <paramref name="frame" />, moved on by the frames passed since it was last asked.</summary>
        /// <remarks>
        /// The difference is taken in 32 bits, so the game's counter wrapping does not show. A frame before the last one asked
        /// leaves the clock where it is: it never goes back.
        /// </remarks>
        public long Now(int frame)
        {
            var passed = unchecked(frame - _frame);
            if (passed > 0)
                _now += passed;

            _frame = frame;
            return _now;
        }

        /// <summary>The blueprints shared in this world.</summary>
        public List<SharedBlueprint> Shares { get; } = new List<SharedBlueprint>();

        /// <summary>The identities of the players an admin has stopped sharing.</summary>
        public List<long> Barred { get; } = new List<long>();

        /// <summary>
        /// Takes up what the world stored, <paramref name="packed" />, on the game's <paramref name="frame" />; nothing stored is a
        /// world new to Sprocket. A world with no clock stored starts it at <paramref name="seed" />, the game's time in ticks.
        /// </summary>
        public void Read(string packed, int frame, long seed)
        {
            _unclaimed.Clear();
            _players.Clear();
            Shares.Clear();
            Barred.Clear();
            _now = Math.Max(seed, 0);
            _frame = frame;
            Trouble = "";
            if (string.IsNullOrEmpty(packed))
                return;

            WorldMemory memory;
            try
            {
                memory = _binary.Unpack<WorldMemory>(packed);
            }
            catch (Exception e)
            {
                Trouble = $"What the world remembers of Sprocket would not read, and starts afresh: {e.Message}";
                return;
            }

            if (memory.Clock < 0)
                Widen(memory, Math.Max(seed, Least));

            _now = memory.Clock;
            foreach (var construct in memory.Constructs)
                _unclaimed[construct.Storage] = construct;

            foreach (var player in memory.Players)
                _players[player.Player] = player;

            Shares.AddRange(memory.Shares);
            Barred.AddRange(memory.Barred);
        }

        /// <summary>The earliest the clock of a world saved while the clock was 32 bits stands after the load.</summary>
        /// <remarks>
        /// 2^31, so every tick up to 2^31 behind it is still at nought or above, clear of the marks of never. The game's time is
        /// far past it in any world; it holds where the clock is started from nought, as the simulator's is.
        /// </remarks>
        const long Least = 1L << 31;

        /// <summary>
        /// Takes up <paramref name="memory" />, saved while the clock was 32 bits, onto the 64-bit clock at <paramref name="now" />:
        /// each tick as far from the clock as the 32-bit difference says, which holds across the 32-bit clock wrapping, and each
        /// mark of never or not yet kept as a mark. The 32-bit values are cleared, so no later save writes them again.
        /// </summary>
        /// <remarks>
        /// A mark is the one value written for it, minus one or the least integer. A pinned wait ends no later than its whole
        /// length from now, and whatever was due once is due on the first tick after the load, where it is placed again from
        /// what it holds.
        /// </remarks>
        static void Widen(WorldMemory memory, long now)
        {
            var old = memory.ClockInt32;
            memory.Clock = now;
            memory.ClockInt32 = 0;
            foreach (var construct in memory.Constructs)
            {
                foreach (var run in construct.Runs)
                {
                    run.WaitUntil = run.WaitUntilInt32 == -1 ? -1 : Math.Min(Moved(run.WaitUntilInt32, old, now), now + run.WaitTicks);
                    run.HoldSince = Moved(run.HoldSinceInt32, old, now);
                    run.LastFired = run.LastFiredInt32 == -1 ? -1 : Moved(run.LastFiredInt32, old, now);
                    run.LastSkipped = run.LastSkippedInt32 == -1 ? -1 : Moved(run.LastSkippedInt32, old, now);
                    run.ConflictsAt = Moved(run.ConflictsAtInt32, old, now);
                    run.Looked = Moved(run.LookedInt32, old, now);
                    run.WaitUntilInt32 = run.HoldSinceInt32 = run.LastFiredInt32 = run.LastSkippedInt32 = run.ConflictsAtInt32 = run.LookedInt32 = 0;
                    Widen(run.Busy, now);
                    foreach (var act in run.Acts)
                        Widen(act.Seen, old, now);
                }

                foreach (var watch in construct.Watches)
                {
                    watch.Due = watch.DueInt32 == -1 ? -1 : Moved(watch.DueInt32, old, now);
                    watch.DueInt32 = 0;
                    Widen(watch.Shift, now);
                    foreach (var reading in watch.Readings)
                    {
                        Widen(reading.Ruling, old, now);
                        Widen(reading.Seen, old, now);
                        Widen(reading.Gauge, old, now);
                    }
                }
            }

            foreach (var player in memory.Players)
            {
                player.SawShares = Moved(player.SawSharesInt32, old, now);
                player.SawSharesInt32 = 0;
            }

            foreach (var share in memory.Shares)
            {
                share.Changed = Moved(share.ChangedInt32, old, now);
                share.ChangedInt32 = 0;
            }
        }

        /// <summary>The 32-bit <paramref name="tick" /> of a clock that stood at <paramref name="clock" />, on the 64-bit clock at <paramref name="now" />.</summary>
        static long Moved(int tick, int clock, long now)
        {
            return now + unchecked(tick - clock);
        }

        /// <summary>Makes <paramref name="shift" />, if it was due once, due on the first tick after the load.</summary>
        static void Widen(ShiftMemory shift, long now)
        {
            if (shift == null)
                return;

            shift.At = now + 1;
        }

        static void Widen(ReaderMemory reader, int clock, long now)
        {
            if (reader == null)
                return;

            reader.Frame = reader.FrameInt32 == int.MinValue ? ReaderMemory.Unseen : Moved(reader.FrameInt32, clock, now);
            reader.FrameInt32 = 0;
        }

        /// <summary>The settings of the player with <paramref name="identity" />, made the first time they are asked for.</summary>
        public PlayerMemory Player(long identity)
        {
            PlayerMemory player;
            if (!_players.TryGetValue(identity, out player))
            {
                player = new PlayerMemory { Player = identity };
                _players.Add(identity, player);
            }

            return player;
        }

        /// <summary>The state filed under <paramref name="storage" />, given up to whoever claims it; a fresh one where nothing is.</summary>
        public ConstructMemory Claim(long storage)
        {
            ConstructMemory memory;
            if (!_unclaimed.TryGetValue(storage, out memory))
                return new ConstructMemory { Storage = storage };

            _unclaimed.Remove(storage);
            return memory;
        }

        /// <summary>
        /// What the world stores now, on the game's <paramref name="frame" />: every live construct's state, and what nothing has
        /// claimed yet.
        /// </summary>
        /// <remarks>Called once a save.</remarks>
        public string Write(int frame, IList<ConstructMemory> constructs)
        {
            var memory = new WorldMemory { Clock = Now(frame) };
            memory.Constructs.AddRange(constructs);
            foreach (var unclaimed in _unclaimed.Values)
                memory.Constructs.Add(unclaimed);

            memory.Players.AddRange(_players.Values);
            memory.Shares.AddRange(Shares);
            memory.Barred.AddRange(Barred);

            return _binary.Pack(memory);
        }
    }
}
