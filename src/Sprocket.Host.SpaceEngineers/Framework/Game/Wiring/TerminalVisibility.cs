using Sprocket.Host.SpaceEngineers.Framework.Game.Grids;
using System;
using Sandbox.ModAPI;

namespace Sprocket.Host.SpaceEngineers.Framework.Game.Wiring
{
    /// <summary>Whether the game shows one of its values or actions on a block, asked as its terminal asks it.</summary>
    public static class TerminalVisibility
    {
        /// <summary>
        /// Returns true if <paramref name="shownOn" /> shows its value or action on <paramref name="block" />, or is null; false where it
        /// hides it there, or throws.
        /// </summary>
        /// <remarks>The test may be another mod's code, so a throw is caught and logged rather than let through.</remarks>
        public static bool Shows(Func<IMyTerminalBlock, bool> shownOn, IMyTerminalBlock block)
        {
            if (shownOn == null)
                return true;

            try
            {
                return shownOn(block);
            }
            catch (Exception trouble)
            {
                GameLog.Say($"Whether a value or action is shown on {block?.CustomName} could not be told, so it is not offered there: {trouble.Message}");
                return false;
            }
        }
    }
}
