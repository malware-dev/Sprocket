namespace Sprocket.Host.SpaceEngineers.Framework.Language.Reading
{
    /// <summary>
    /// The words a sequence's body may end with, the words its head may carry after its name, and the words a group is declared
    /// with, read as words where they stand rather than as keywords, so a program naming something <c>exclusive</c> or <c>catch</c> elsewhere reads as it always did.
    /// </summary>
    /// <remarks>Persisted: every save spells a sequence's head, the end of its body and a group with these words.</remarks>
    public static class SequenceWords
    {
        /// <summary>The word that declares a group whose sequences reject a start while one of them runs, and, before version 3 alpha 7, put a sequence in such a group.</summary>
        public const string Exclusive = "exclusive";

        /// <summary>The word that declares a group whose sequences stop the one running when another starts.</summary>
        public const string Preemptive = "preemptive";

        /// <summary>The word after <see cref="Exclusive" /> or <see cref="Preemptive" /> that declares a group.</summary>
        public const string Group = "group";

        /// <summary>The word before the name of the group a sequence is in.</summary>
        public const string In = "in";

        /// <summary>The word the part of a sequence run where it fails starts with.</summary>
        public const string Catch = "catch";

        /// <summary>The word the part of a sequence run however it ends starts with.</summary>
        public const string Finally = "finally";

        /// <summary>Whether <paramref name="statement" /> starts a <c>catch</c> or a <c>finally</c>.</summary>
        public static bool Handles(Statement statement)
        {
            return statement.Key == Keyword.None && (statement.Head == Catch || statement.Head == Finally);
        }

        /// <summary>Whether <paramref name="statement" /> declares a group: <c>exclusive group Drilling</c> or <c>preemptive group Drilling</c>.</summary>
        public static bool Declares(Statement statement)
        {
            return statement.Key == Keyword.None && (statement.Head == Exclusive || statement.Head == Preemptive)
                && statement.ValueAt(0).Form == ValueForm.Identifier && statement.Word(0) == Group;
        }
    }
}
