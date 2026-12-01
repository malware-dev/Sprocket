using Sprocket.Host.SpaceEngineers.Framework.Game.Members;

namespace Sprocket.Host.SpaceEngineers.Framework.Model
{
    /// <summary>The language's built-in types, by the words programs write them with, and the kind of value each holds.</summary>
    public static class BuiltInTypes
    {
        /// <summary>The kind of value the built-in type <paramref name="word" /> holds, or null where it names no built-in type.</summary>
        public static ValueKind? KindOf(string word)
        {
            switch (word)
            {
                case "flag": return ValueKind.Flag;
                case "integer": return ValueKind.Integer;
                case "real": return ValueKind.Real;
                case "text": return ValueKind.Text;
                case "duration": return ValueKind.Duration;
                case "color": return ValueKind.Color;
                default: return null;
            }
        }

        /// <summary>Whether <paramref name="word" /> names a built-in type.</summary>
        public static bool Names(string word) => KindOf(word) != null;
    }
}
