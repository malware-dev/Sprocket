using Sprocket.Host.SpaceEngineers.Framework.Model;

namespace Sprocket.Host.SpaceEngineers.Framework.Game.Members
{
    /// <summary>One of a block's own values made ready to be read, found once and read as often as a test asks.</summary>
    /// <remarks>Made when a program is bound, so a look reads the block and looks nothing up by name.</remarks>
    public abstract class Gauge
    {
        /// <summary>The kind of value the block holds.</summary>
        public abstract ValueKind Kind { get; }

        /// <summary>What the block holds now.</summary>
        public abstract Literal Read();

        /// <summary>Whether the block had no answer when a test or a sum last read it.</summary>
        public bool Unanswered { get; private set; }

        /// <summary>Whether what the block holds now stands in <paramref name="relation" /> to <paramref name="operand" />, a value of <see cref="Kind" />.</summary>
        public virtual bool Holds(Relation relation, Literal operand)
        {
            var read = Read();
            Unanswered = read.Kind == ValueKind.NoAnswer;
            return Relations.Holds(read, relation, operand);
        }

        /// <summary>What the block holds now as a person reads it, a value that is one of a list by its name.</summary>
        public virtual string Said()
        {
            return Read().Said;
        }

        /// <summary>What the block holds now as a number, for a sum; 0 for a value that is no number, and NaN where the block has no answer.</summary>
        public double Number()
        {
            var reading = Read();
            Unanswered = reading.Kind == ValueKind.NoAnswer;
            if (Unanswered)
                return double.NaN;

            return reading.Kind == ValueKind.Integer || reading.Kind == ValueKind.Real ? reading.Number : 0d;
        }
    }
}
