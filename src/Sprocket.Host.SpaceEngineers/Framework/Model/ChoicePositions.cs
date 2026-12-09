using System.Collections.Generic;

namespace Sprocket.Host.SpaceEngineers.Framework.Model
{
    /// <summary>A choice written as its position in its type, a whole number counted from 0, as the language allows wherever the type is known.</summary>
    public static class ChoicePositions
    {
        /// <summary>The choice at <paramref name="position" /> among <paramref name="choices" />, in order, or null where none is there.</summary>
        public static string At(IList<string> choices, long position)
        {
            return position >= 0 && position < choices.Count ? choices[(int)position] : null;
        }

        /// <summary>The flag at <paramref name="position" />, <c>off</c> at 0 and <c>on</c> at 1, into <paramref name="on" />; false where none is there.</summary>
        /// <remarks>The order is the language's: the spec lists flag's choices as <c>off</c>, <c>on</c>.</remarks>
        public static bool Flag(long position, out bool on)
        {
            on = position == 1;
            return position == 0 || position == 1;
        }

        /// <summary>What the trouble says where <paramref name="position" /> is no choice's position in the type <paramref name="type" />.</summary>
        public static string Missing(long position, string type)
        {
            return $"no choice at position {position} in {type}.";
        }
    }
}
