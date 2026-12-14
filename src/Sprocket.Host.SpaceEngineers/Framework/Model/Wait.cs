using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using System.Collections.Generic;

namespace Sprocket.Host.SpaceEngineers.Framework.Model
{
    /// <summary>
    /// A step that spends time and does nothing else.
    /// </summary>
    public sealed class Wait : Step
    {
        /// <summary>A wait of <paramref name="ticks" /> ticks, or none for fewer than none.</summary>
        public Wait(int ticks) : this(Duration.OfTicks(ticks < 0 ? 0 : ticks))
        {
        }

        /// <summary>A wait as long as <paramref name="duration" />.</summary>
        public Wait(Duration duration)
        {
            Duration = duration;
        }

        /// <summary>How long to wait, as the script writes it, where <see cref="Setting" /> is empty.</summary>
        public Duration Duration { get; set; }

        /// <summary>The setting whose duration it waits, each installation's own, or empty where it waits <see cref="Duration" />.</summary>
        public string Setting { get; set; } = "";

        /// <summary>The expression whose duration it waits, worked out as the step is reached, or null where it waits <see cref="Duration" /> or a setting.</summary>
        public Expression Expression { get; set; }

        /// <inheritdoc />
        public override void Worked(List<Expression> into)
        {
            if (Expression != null)
                into.Add(Expression);
        }

        /// <summary>How long to wait, in the game's own ticks, where it waits <see cref="Duration" />.</summary>
        public int Ticks => Duration.Ticks;

        /// <summary>How long to wait in <paramref name="through" />, in ticks: <see cref="Duration" />, or the duration its setting has there; none where that setting has no duration.</summary>
        /// <remarks>Asked as the step is reached, never on a tick.</remarks>
        public int TicksIn(SystemInstance through)
        {
            if (Setting.Length == 0)
                return Ticks;

            Literal value;
            return through != null && through.Gives(Setting, out value) && value.Kind == ValueKind.Duration
                ? value.Duration.Ticks
                : 0;
        }
    }
}
