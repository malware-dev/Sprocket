using Sprocket.Host.SpaceEngineers.Framework.Model;
using System.Globalization;
using Lumel.Text;

namespace Sprocket.Host.SpaceEngineers.Framework.Text
{
    /// <summary>
    /// How long, and how long ago, in the units a person would say them in.
    /// </summary>
    public static class TimeText
    {
        /// <summary>How many seconds are shown of a duration, at most.</summary>
        const string SecondsFormat = "0.##";

        /// <summary><paramref name="duration" /> in the unit it is not written in, as <paramref name="texts" /> word it: "= 80 ticks" for a duration written in seconds.</summary>
        public static string Other(Texts texts, Duration duration)
        {
            if (duration.InSeconds)
                return duration.Ticks == 1 ? texts.WaitAsTick : Template.Fill(texts.WaitAsTicks, "count", duration.Ticks.ToString(CultureInfo.InvariantCulture));

            var seconds = (double)duration.Ticks / Model.Duration.PerSecond;
            return seconds == 1 ? texts.WaitAsSecond : Template.Fill(texts.WaitAsSeconds, "count", seconds.ToString(SecondsFormat, CultureInfo.InvariantCulture));
        }

        /// <summary>A duration in ticks.</summary>
        public static string Duration(int ticks)
        {
            return ticks == 1 ? "1 tick" : $"{ticks} ticks";
        }

        /// <summary>A duration in the unit the program writes it in: seconds, or ticks.</summary>
        public static string Duration(Duration duration)
        {
            if (!duration.InSeconds)
                return Duration(duration.Ticks);

            var seconds = duration.Seconds;
            return seconds == 1 ? "1 second" : $"{seconds.ToString("R", CultureInfo.InvariantCulture)} seconds";
        }

        /// <summary>How often, after "every", in ticks.</summary>
        public static string Rate(int ticks)
        {
            return ticks == 1 ? "tick" : $"{ticks} ticks";
        }

        /// <summary>How often, after "every", in the unit the program writes it in: seconds, or ticks.</summary>
        public static string Rate(Duration interval)
        {
            if (!interval.InSeconds)
                return Rate(interval.Ticks);

            var seconds = interval.Seconds;
            return seconds == 1 ? "second" : $"{seconds.ToString("R", CultureInfo.InvariantCulture)} seconds";
        }
    }
}
