namespace Sprocket.Host.SpaceEngineers.Framework.Model.Expressions
{
    /// <summary>What one join of text, one <c>format</c> or one set of a text state last made text of on one installation, and the text it made, so the same values make no new text.</summary>
    public sealed class JoinedText
    {
        /// <summary>The left side it last joined, the number it last formatted, or the value it last converted.</summary>
        public Literal Left;

        /// <summary>The right side it last joined; nothing for the others.</summary>
        public Literal Right;

        /// <summary>The text it made of them, or a value of no kind before it has joined any.</summary>
        public Literal Text;
    }
}
