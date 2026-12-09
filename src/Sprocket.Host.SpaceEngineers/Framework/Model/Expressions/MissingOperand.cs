using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using System;
using System.Collections.Generic;

namespace Sprocket.Host.SpaceEngineers.Framework.Model.Expressions
{
    /// <summary>An operand not given yet, <c>missing</c>, which only unfinished work holds and which never has a value.</summary>
    public sealed class MissingOperand : Expression
    {
        /// <summary>An operand not given yet, of the type <paramref name="type" /> where it is written with one, as in <c>integer(missing)</c>.</summary>
        public MissingOperand(string type = null)
        {
            Type = type ?? "";
        }

        /// <summary>The type it is written with, a built-in one such as <c>integer</c> or a declared one; empty where it takes the type its place needs.</summary>
        public string Type { get; }

        /// <inheritdoc />
        public override int Precedence => AtomPrecedence;

        /// <inheritdoc />
        public override ExpressionFailure Evaluate(IExpressionScope scope, out Literal value)
        {
            value = default(Literal);
            return ExpressionFailure.Missing;
        }

        /// <inheritdoc />
        public override bool TypeOf(ITypeScope scope, out ValueKind? kind)
        {
            kind = Kind(Type);
            return true;
        }

        /// <summary>The kind of value a missing operand written with <paramref name="type" /> stands for, null where it is written with none.</summary>
        static ValueKind? Kind(string type)
        {
            if (type.Length == 0)
                return null;

            return BuiltInTypes.KindOf(type) ?? ValueKind.Name;
        }

        /// <inheritdoc />
        public override void NameLists(List<IList<string>> into)
        {
        }

        /// <inheritdoc />
        public override void Settings(List<string> into)
        {
        }

        /// <inheritdoc />
        public override Expression Renamed(string was, string now, bool state)
        {
            return this;
        }

        /// <inheritdoc />
        public override Expression Copied()
        {
            return this;
        }

        /// <inheritdoc />
        public override void Walk(Action<Expression> visit)
        {
            visit(this);
        }
    }
}
