using System;
using System.Reflection;
using Sandbox.ModAPI;
using VRage.Game;

namespace Sprocket.GameTests
{
    /// <summary>
    /// Sprocket's clock beside the game's time, which it starts from in a world with none stored and counts with, one tick a
    /// frame (#128).
    /// </summary>
    public static class SprocketClock
    {
        /// <summary>The game's time in its update steps, as Sprocket reads it.</summary>
        public static long GameTime()
        {
            return MyAPIGateway.Session.GameDateTime.Ticks / (TimeSpan.TicksPerMillisecond * MyEngineConstants.UPDATE_STEP_SIZE_IN_MILLISECONDS);
        }

        /// <summary>Sprocket's clock, <c>SprocketSession.Tick</c>, or null where the mod is not loaded.</summary>
        public static long? Tick()
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var property = assembly.GetType("Sprocket.Host.SpaceEngineers.SprocketSession", false)?.GetProperty("Tick", BindingFlags.Static | BindingFlags.Public);
                if (property != null)
                    return Convert.ToInt64(property.GetValue(null));
            }

            return null;
        }

        /// <summary>Checks that Sprocket's clock stands with the game's time, within <paramref name="ticks" />, in <paramref name="world" />.</summary>
        public static void Check(GameTestReport report, string world, long? clock, long ticks)
        {
            var game = GameTime();
            report.Check($"Sprocket's clock follows the game's time in {world}", clock.HasValue && Math.Abs(clock.Value - game) <= ticks,
                $"Sprocket's clock {(clock.HasValue ? clock.Value.ToString() : "not found")}, the game's time {game} ticks");
        }
    }
}
