namespace Sprocket.Host.SpaceEngineers.Framework.Model.Expressions
{
    /// <summary>What one join of text last joined on one installation, and the text it made, so joining the same sides again makes no new text.</summary>
    public sealed class JoinedText
    {
        /// <summary>The left side it last joined.</summary>
        public Literal Left;

        /// <summary>The right side it last joined.</summary>
        public Literal Right;

        /// <summary>The text it made of them, or a value of no kind before it has joined any.</summary>
        public Literal Text;
    }
}
