using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using System.Collections.Generic;
using System.Text;

namespace Sprocket.Host.SpaceEngineers.Features.Expressions
{
    /// <summary>
    /// An expression as a player reads it wherever it is shown as one value: its calculations written as mathematics writes
    /// them, its comparisons in the words a test of a state says them in, and each setting, state and block value by its name,
    /// never in the script's own words.
    /// </summary>
    public static class ExpressionShown
    {
        /// <summary><paramref name="expression" />, of <paramref name="system" />, as <paramref name="editor" /> shows it.</summary>
        public static string Of(SprocketEditor editor, AutomationSystem system, Expression expression)
        {
            var said = new StringBuilder();
            Write(editor, system, expression, 0, said, null);
            return said.ToString();
        }

        /// <summary>
        /// <paramref name="expression" /> of <paramref name="system" /> as the pieces of a part of a sentence: each state and
        /// setting it names under its mark, as its own part shows it, and the words around them.
        /// </summary>
        public static List<Mention> Pieces(SprocketEditor editor, AutomationSystem system, Expression expression)
        {
            var pieces = new List<Mention>();
            var said = new StringBuilder();
            Write(editor, system, expression, 0, said, pieces);
            Flush(said, pieces);
            return pieces;
        }

        // Adds the words said holds to pieces as one piece, and empties it.
        static void Flush(StringBuilder said, List<Mention> pieces)
        {
            if (said.Length == 0)
                return;

            pieces.Add(new Mention(said.ToString(), null));
            said.Clear();
        }

        /// <summary>The mark <paramref name="expression" /> is said under where it names a state or a setting, one of the symbols, or null.</summary>
        public static string MarkOf(Expression expression)
        {
            if (expression is StateOperand)
                return Symbols.State;

            var operand = expression as Operand;
            return operand != null && operand.Value.IsSetting ? Symbols.Setting : null;
        }

        // Writes expression into said, in brackets where it binds more loosely than needed; where pieces is given, each state and
        // setting goes into it under its mark, after the words before it.
        static void Write(SprocketEditor editor, AutomationSystem system, Expression expression, int needed, StringBuilder said, List<Mention> pieces)
        {
            if (expression.Precedence < needed)
            {
                said.Append('(');
                Write(editor, system, expression, 0, said, pieces);
                said.Append(')');
                return;
            }

            var arithmetic = expression as Arithmetic;
            if (arithmetic != null)
            {
                Write(editor, system, arithmetic.Left, arithmetic.Precedence, said, pieces);
                said.Append(' ').Append(ExpressionWords.Symbol(editor.Texts, JoinKinds.Of(arithmetic.Op))).Append(' ');
                Write(editor, system, arithmetic.Right, arithmetic.Precedence + 1, said, pieces);
                return;
            }

            // A comparison says its relation in the words a test of a state says it in; comparisons do not chain, so one on
            // either side is in brackets.
            var comparing = expression as Comparing;
            if (comparing != null)
            {
                Write(editor, system, comparing.Left, Comparing.ComparisonPrecedence + 1, said, pieces);
                said.Append(' ').Append(ComparisonQuestion.Said(comparing.Relation)).Append(' ');
                Write(editor, system, comparing.Right, Comparing.ComparisonPrecedence + 1, said, pieces);
                return;
            }

            var logical = expression as Logical;
            if (logical != null)
            {
                Write(editor, system, logical.Left, logical.Precedence, said, pieces);
                said.Append(' ').Append(ExpressionWords.Symbol(editor.Texts, logical.Joins == Connective.And ? JoinKind.And : JoinKind.Or)).Append(' ');
                Write(editor, system, logical.Right, logical.Precedence + 1, said, pieces);
                return;
            }

            var inversion = expression as Inversion;
            if (inversion != null)
            {
                said.Append(ExpressionWords.Symbol(editor.Texts, JoinKind.Not)).Append(' ');
                Write(editor, system, inversion.Operand, Negation.UnaryPrecedence, said, pieces);
                return;
            }

            var negation = expression as Negation;
            if (negation != null)
            {
                said.Append('-');
                Write(editor, system, negation.Operand, Negation.UnaryPrecedence, said, pieces);
                return;
            }

            var function = expression as Function;
            if (function != null)
            {
                said.Append(ExpressionWords.Symbol(editor.Texts, JoinKinds.Of(function.Kind))).Append('(');
                for (var i = 0; i < function.Arguments.Count; i++)
                {
                    if (i > 0)
                        said.Append(", ");

                    Write(editor, system, function.Arguments[i], 0, said, pieces);
                }

                said.Append(')');
                return;
            }

            // A text is quoted, so where it ends among the rest can be seen.
            var operand = expression as Operand;
            if (operand != null && !operand.Value.IsSetting && operand.Value.Kind == ValueKind.Text)
            {
                said.Append('"').Append(operand.Value.Text).Append('"');
                return;
            }

            string kindWord;
            var name = ExpressionNames.Of(editor, system, expression, out kindWord);
            var mark = pieces == null ? null : MarkOf(expression);
            if (mark == null)
            {
                said.Append(name);
                return;
            }

            Flush(said, pieces);
            pieces.Add(Mention.Name(name, mark));
        }
    }
}
