using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using System;
using System.Collections.Generic;

namespace Sprocket.Host.SpaceEngineers.Framework.Model.Expressions
{
    /// <summary>A function of the expression language applied to its arguments, such as <c>min</c>, <c>round</c> or <c>sin</c>.</summary>
    public sealed class Function : Expression
    {
        // How each function is written, in the order of FunctionKind; an immutable table read as scripts are read and written.
        static readonly string[] Spellings =
        {
            "min", "max", "round", "abs", "clamp", "sign", "floor", "ceil", "sqrt", "pow", "exp", "log", "log10",
            "sin", "cos", "tan", "asin", "acos", "atan", "atan2", "format"
        };

        /// <summary>The function <paramref name="kind" /> of <paramref name="arguments" />.</summary>
        public Function(FunctionKind kind, IList<Expression> arguments)
        {
            Kind = kind;
            Arguments = arguments;
        }

        /// <summary>Which function.</summary>
        public FunctionKind Kind { get; }

        /// <summary>What it is applied to.</summary>
        public IList<Expression> Arguments { get; }

        /// <inheritdoc />
        public override int Precedence => AtomPrecedence;

        /// <summary>How many arguments <paramref name="kind" /> takes at least, and whether it takes more.</summary>
        public static int Least(FunctionKind kind, out bool more)
        {
            more = kind == FunctionKind.Min || kind == FunctionKind.Max;
            if (kind == FunctionKind.Clamp)
                return 3;

            return more || kind == FunctionKind.Round || kind == FunctionKind.Format || kind == FunctionKind.Power || kind == FunctionKind.ArcTangentOfPoint ? 2 : 1;
        }

        /// <summary>The most decimals a <c>round</c> or a <c>format</c> rounds to; more are rounded to this many, which a real cannot tell apart.</summary>
        public const int MostDecimals = 15;

        /// <summary>
        /// How many decimals this rounds to, where it is a <c>round</c> or a <c>format</c>: its second argument, an integer literal of 0 or more;
        /// -1 where it is anything else.
        /// </summary>
        public int Decimals
        {
            get
            {
                var given = (Kind == FunctionKind.Round || Kind == FunctionKind.Format) && Arguments.Count == 2 ? Arguments[1] as Operand : null;
                if (given == null || given.Value.Kind != ValueKind.Integer || given.Value.Integer < 0)
                    return -1;

                // Math.Round rounds a real to at most 15 decimals.
                return given.Value.Integer > MostDecimals ? MostDecimals : (int)given.Value.Integer;
            }
        }

        /// <summary>How the function <paramref name="kind" /> is written.</summary>
        /// <remarks>Persisted: every program holding the function spells it this way.</remarks>
        public static string Spelling(FunctionKind kind) => Spellings[(int)kind];

        /// <summary>How many functions there are: every <see cref="FunctionKind" /> from 0 to one below it.</summary>
        public static int Count => Spellings.Length;

        /// <summary>Whether <paramref name="name" /> is how a function is written, into <paramref name="kind" />.</summary>
        public static bool Named(string name, out FunctionKind kind)
        {
            for (var i = 0; i < Spellings.Length; i++)
            {
                if (Spellings[i] != name)
                    continue;

                kind = (FunctionKind)i;
                return true;
            }

            kind = FunctionKind.Min;
            return false;
        }

        /// <inheritdoc />
        public override ExpressionFailure Evaluate(IExpressionScope scope, out Literal value)
        {
            // Folding works out a function of fixed values once, with no scope, so it takes a list of its own.
            var given = scope != null ? scope.Borrow() : new List<Literal>(Arguments.Count);
            var failure = ExpressionFailure.None;
            value = default(Literal);
            for (var i = 0; i < Arguments.Count && failure == ExpressionFailure.None; i++)
            {
                Literal one;
                failure = Arguments[i].Evaluate(scope, out one);
                given.Add(one);
            }

            if (failure == ExpressionFailure.None)
                failure = Kind == FunctionKind.Round ? Reckoning.Round(given[0], Decimals, out value)
                    : Kind == FunctionKind.Format ? Formatted(scope, given[0], out value)
                    : Reckoning.Apply(Kind, given, out value);

            scope?.Return(given);
            return failure;
        }

        // Worked out each time a step is reached: a format of a number that has not changed on this installation gives the text it
        // gave, and makes no new one.
        ExpressionFailure Formatted(IExpressionScope scope, Literal number, out Literal value)
        {
            value = default(Literal);
            var decimals = Decimals;
            if (!IsNumber(number.Kind) || decimals < 0)
                return ExpressionFailure.Mistyped;

            var last = scope?.Joining(this);
            if (last != null && last.Text.Kind == ValueKind.Text && StateMentions.Same(number, last.Left))
            {
                value = last.Text;
                return ExpressionFailure.None;
            }

            value = Literal.Of(Literal.NumberText(number.Number, decimals, true));
            if (last != null)
            {
                last.Left = number;
                last.Text = value;
            }

            return ExpressionFailure.None;
        }

        /// <inheritdoc />
        public override bool TypeOf(ITypeScope scope, out ValueKind? kind)
        {
            kind = null;
            if (Kind == FunctionKind.Round || Kind == FunctionKind.Format)
            {
                ValueKind? rounded;
                var decimals = Decimals;
                if (decimals < 0 || !Arguments[0].TypeOf(scope, out rounded) || rounded != null && !IsNumber(rounded.Value))
                    return false;

                kind = Kind == FunctionKind.Format ? ValueKind.Text : decimals == 0 ? ValueKind.Integer : ValueKind.Real;
                return true;
            }

            var given = new List<ValueKind?>(Arguments.Count);
            for (var i = 0; i < Arguments.Count; i++)
            {
                ValueKind? one;
                if (!Arguments[i].TypeOf(scope, out one))
                    return false;

                given.Add(one);
            }

            return Reckoning.TypeOf(Kind, given, out kind);
        }

        /// <inheritdoc />
        public override void NameLists(List<IList<string>> into)
        {
            for (var i = 0; i < Arguments.Count; i++)
                Arguments[i].NameLists(into);
        }

        /// <inheritdoc />
        public override void Settings(List<string> into)
        {
            for (var i = 0; i < Arguments.Count; i++)
                Arguments[i].Settings(into);
        }

        /// <inheritdoc />
        public override Expression Renamed(string was, string now, bool state)
        {
            return new Function(Kind, Mapped(e => e.Renamed(was, now, state)));
        }

        /// <inheritdoc />
        public override Expression Copied()
        {
            return new Function(Kind, Mapped(e => e.Copied()));
        }

        IList<Expression> Mapped(Func<Expression, Expression> map)
        {
            var mapped = new List<Expression>(Arguments.Count);
            for (var i = 0; i < Arguments.Count; i++)
                mapped.Add(map(Arguments[i]));

            return mapped;
        }

        /// <inheritdoc />
        public override void Walk(Action<Expression> visit)
        {
            visit(this);
            for (var i = 0; i < Arguments.Count; i++)
                Arguments[i].Walk(visit);
        }
    }
}
