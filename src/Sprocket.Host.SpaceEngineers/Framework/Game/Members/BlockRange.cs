using System;
using System.Collections.Generic;
using System.Globalization;
using Sandbox.ModAPI;

namespace Sprocket.Host.SpaceEngineers.Framework.Game.Members
{
    /// <summary>The bounds a block gives one of its numbers, asked of each block when they are needed.</summary>
    /// <remarks>Each bound is written as a number, or empty where the block sets none.</remarks>
    public sealed class BlockRange
    {
        readonly Func<IMyTerminalBlock, string> _least;
        readonly Func<IMyTerminalBlock, string> _most;

        /// <summary>A range whose bounds <paramref name="least" /> and <paramref name="most" /> read off a block.</summary>
        public BlockRange(Func<IMyTerminalBlock, string> least, Func<IMyTerminalBlock, string> most)
        {
            _least = least;
            _most = most;
        }

        /// <summary>
        /// Narrows <paramref name="least" /> and <paramref name="most" /> to what every one of <paramref name="blocks" /> accepts,
        /// returning false where nothing is left between them.
        /// </summary>
        public bool Narrow(IList<IMyTerminalBlock> blocks, ref string least, ref string most)
        {
            for (var i = 0; i < blocks.Count; i++)
            {
                least = Higher(least, _least == null ? "" : _least(blocks[i]));
                most = Lower(most, _most == null ? "" : _most(blocks[i]));
            }

            double bottom, top;
            return !Number(least, out bottom) || !Number(most, out top) || bottom <= top;
        }

        static string Higher(string held, string given)
        {
            double was, now;
            if (!Number(given, out now))
                return held ?? "";

            return Number(held, out was) && was >= now ? held : given;
        }

        static string Lower(string held, string given)
        {
            double was, now;
            if (!Number(given, out now))
                return held ?? "";

            return Number(held, out was) && was <= now ? held : given;
        }

        static bool Number(string said, out double value)
        {
            value = 0;
            return !string.IsNullOrEmpty(said) && double.TryParse(said, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }
    }
}
