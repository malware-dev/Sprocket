using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;

namespace Sprocket.Host.SpaceEngineers.Framework.Language.Reading
{
    /// <summary>How the operators, functions and combining words of an expression are spelled in a script, and in its terms as read.</summary>
    /// <remarks>Persisted: every program holding an expression spells these words this way.</remarks>
    public static class ExpressionWords
    {
        /// <summary>The operator that adds.</summary>
        public const string Add = "+";

        /// <summary>The operator that subtracts.</summary>
        public const string Subtract = "-";

        /// <summary>The operator that multiplies.</summary>
        public const string Multiply = "*";

        /// <summary>The operator that divides.</summary>
        public const string Divide = "/";

        /// <summary>The term negating the one before it, written as a <c>-</c> ahead of its operand.</summary>
        public const string Negate = "neg";

        // The term spelling each function, in the order of FunctionKind: its name and empty brackets, such as "min()". An
        // immutable table made once, read as scripts are read.
        static readonly string[] FunctionTerms = Terms();

        /// <summary>The word that combines readings by adding them.</summary>
        public const string Sum = "sum";

        /// <summary>The word that combines readings by averaging them.</summary>
        public const string Average = "average";

        /// <summary>The word that combines readings by taking the smallest.</summary>
        public const string Min = "min";

        /// <summary>The word that combines readings by taking the largest.</summary>
        public const string Max = "max";

        /// <summary>The word joining two flags, on where both are.</summary>
        public const string And = "and";

        /// <summary>The word joining two flags, on where either is.</summary>
        public const string Or = "or";

        /// <summary>The term turning over the flag before it, written as a <c>not</c> ahead of its operand.</summary>
        public const string Not = "not";

        /// <summary>
        /// The term checking a comparison on the blocks of the reading two terms before it, against the value just before it:
        /// <paramref name="word" />, <c>any</c> or <c>all</c>, then the comparison <paramref name="relation" />.
        /// </summary>
        public static string Checking(string word, string relation)
        {
            return word + " " + relation;
        }

        /// <summary>The term spelling the function <paramref name="kind" />, written <c>min(</c> and read as <c>min()</c>.</summary>
        public static string FunctionTerm(FunctionKind kind) => FunctionTerms[(int)kind];

        /// <summary>Whether <paramref name="term" /> spells a function, into <paramref name="kind" />.</summary>
        public static bool IsFunctionTerm(string term, out FunctionKind kind)
        {
            for (var i = 0; i < FunctionTerms.Length; i++)
            {
                if (FunctionTerms[i] != term)
                    continue;

                kind = (FunctionKind)i;
                return true;
            }

            kind = FunctionKind.Min;
            return false;
        }

        static string[] Terms()
        {
            var terms = new string[Function.Count];
            for (var i = 0; i < terms.Length; i++)
                terms[i] = Function.Spelling((FunctionKind)i) + "()";

            return terms;
        }
    }
}
