namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>One piece of how a part of a sentence is said: a block, named and shown by its icon, something named under the mark of its kind, a name a player gave, or the words around them.</summary>
    /// <remarks>Words carry their own spaces, so the pieces are laid side by side as they come.</remarks>
    public sealed class Mention
    {
        /// <summary>Says <paramref name="text" />, as a block drawn by <paramref name="icon" /> where there is one, and as words for null.</summary>
        public Mention(string text, string icon)
        {
            Text = text;
            Icon = icon;
        }

        Mention(string text, bool member, bool name, string mark)
        {
            Text = text;
            IsMember = member;
            IsName = name;
            Mark = mark;
        }

        /// <summary>What is said: a block's name, the words of something marked, or words.</summary>
        public string Text { get; }

        /// <summary>The block's icon, as its kind names it, or null for anything else.</summary>
        public string Icon { get; }

        /// <summary>Whether this is said under the mark of its kind: a member of a block, a moment, a test, or a sequence.</summary>
        public bool IsMember { get; }

        /// <summary>Whether this is a name a player gave, such as a sequence's or a state's, shown as every such name is.</summary>
        public bool IsName { get; }

        /// <summary>The mark of what kind of thing it is, one of the symbols, or null for anything said without one.</summary>
        public string Mark { get; }

        /// <summary>Something named, said as <paramref name="text" />, under the mark of its kind, <paramref name="mark" />.</summary>
        public static Mention Member(string text, string mark)
        {
            return new Mention(text, true, false, mark);
        }

        /// <summary>A name a player gave, <paramref name="text" />, of the kind whose mark is <paramref name="mark" />, one of the symbols.</summary>
        public static Mention Name(string text, string mark)
        {
            return new Mention(text, false, true, mark);
        }
    }
}
