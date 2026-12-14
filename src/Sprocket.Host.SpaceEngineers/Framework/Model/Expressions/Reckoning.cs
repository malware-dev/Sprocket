using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using System;
using System.Collections.Generic;

namespace Sprocket.Host.SpaceEngineers.Framework.Model.Expressions
{
    /// <summary>The arithmetic of expressions: what each operator and function makes of values, and of kinds.</summary>
    /// <remarks>Numbers work out without allocating; only joining text does.</remarks>
    public static class Reckoning
    {
        /// <summary>What <paramref name="left" /> and <paramref name="right" /> come to under <paramref name="op" />, or why they come to nothing.</summary>
        public static ExpressionFailure Apply(Operator op, Literal left, Literal right, out Literal value)
        {
            value = default(Literal);
            if (op == Operator.Add && (left.Kind == ValueKind.Text || right.Kind == ValueKind.Text))
            {
                value = Literal.Of(left.AsText + right.AsText);
                return ExpressionFailure.None;
            }

            if (Expression.IsNumber(left.Kind) && Expression.IsNumber(right.Kind))
                return Numbers(op, left, right, out value);

            if (left.Kind == ValueKind.Duration && right.Kind == ValueKind.Duration && (op == Operator.Add || op == Operator.Subtract))
                return Sum(left.Duration, right.Duration, op == Operator.Add ? 1 : -1, out value);

            if (left.Kind == ValueKind.Duration && Expression.IsNumber(right.Kind) && (op == Operator.Multiply || op == Operator.Divide))
                return Scaled(left.Duration, right.Number, op == Operator.Divide, out value);

            if (op == Operator.Multiply && Expression.IsNumber(left.Kind) && right.Kind == ValueKind.Duration)
                return Scaled(right.Duration, left.Number, false, out value);

            return ExpressionFailure.Mistyped;
        }

        static ExpressionFailure Numbers(Operator op, Literal left, Literal right, out Literal value)
        {
            value = default(Literal);
            if (op == Operator.Divide)
            {
                if (right.Number == 0)
                    return ExpressionFailure.DividedByZero;

                return Finite(left.Number / right.Number, out value);
            }

            if (left.Kind == ValueKind.Integer && right.Kind == ValueKind.Integer)
            {
                long whole;
                if (!Whole(op, left.Integer, right.Integer, out whole))
                    return ExpressionFailure.Overflowed;

                value = Literal.Of(whole);
                return ExpressionFailure.None;
            }

            var x = left.Number;
            var y = right.Number;
            return Finite(op == Operator.Add ? x + y : op == Operator.Subtract ? x - y : x * y, out value);
        }

        /// <summary><paramref name="a" /> and <paramref name="b" /> under <paramref name="op" /> into <paramref name="result" />; false where it is too large for an integer.</summary>
        static bool Whole(Operator op, long a, long b, out long result)
        {
            unchecked
            {
                result = op == Operator.Add ? a + b : op == Operator.Subtract ? a - b : a * b;
                if (op == Operator.Add)
                    return ((a ^ result) & (b ^ result)) >= 0;

                if (op == Operator.Subtract)
                    return ((a ^ b) & (a ^ result)) >= 0;

                if (a == 0 || b == 0)
                    return true;

                return !(a == -1 && b == long.MinValue) && !(b == -1 && a == long.MinValue) && result / b == a;
            }
        }

        /// <summary>The real <paramref name="number" /> as a value; overflowed where it is no number a real holds.</summary>
        static ExpressionFailure Finite(double number, out Literal value)
        {
            value = Literal.Of(number);
            return double.IsNaN(number) || double.IsInfinity(number) ? ExpressionFailure.Overflowed : ExpressionFailure.None;
        }

        static ExpressionFailure Sum(Duration left, Duration right, int sign, out Literal value)
        {
            if (left.InSeconds || right.InSeconds)
                return Seconds(left.Seconds + sign * right.Seconds, out value);

            return Ticks(left.Ticks + sign * (long)right.Ticks, out value);
        }

        static ExpressionFailure Seconds(double seconds, out Literal value)
        {
            value = default(Literal);
            var ticks = seconds * Duration.PerSecond;
            if (double.IsNaN(ticks) || ticks > int.MaxValue || ticks < int.MinValue)
                return ExpressionFailure.Overflowed;

            value = Literal.Of(Duration.OfSeconds(seconds));
            return ExpressionFailure.None;
        }

        static ExpressionFailure Ticks(long ticks, out Literal value)
        {
            value = default(Literal);
            if (ticks > int.MaxValue || ticks < int.MinValue)
                return ExpressionFailure.Overflowed;

            value = Literal.Of(Duration.OfTicks((int)ticks));
            return ExpressionFailure.None;
        }

        static ExpressionFailure Scaled(Duration duration, double factor, bool divide, out Literal value)
        {
            value = default(Literal);
            if (divide && factor == 0)
                return ExpressionFailure.DividedByZero;

            var by = divide ? 1 / factor : factor;
            if (duration.InSeconds)
                return Seconds(duration.Seconds * by, out value);

            var scaled = Math.Round(duration.Ticks * by, MidpointRounding.AwayFromZero);
            if (double.IsNaN(scaled) || scaled > int.MaxValue || scaled < int.MinValue)
                return ExpressionFailure.Overflowed;

            return Ticks((long)scaled, out value);
        }

        /// <summary>The kind <paramref name="op" /> makes of operands of the kinds <paramref name="left" /> and <paramref name="right" />; false where it takes none such, and null where an operand's kind is not known.</summary>
        public static bool TypeOf(Operator op, ValueKind? left, ValueKind? right, out ValueKind? kind)
        {
            kind = null;
            if (op == Operator.Add && (left == ValueKind.Text || right == ValueKind.Text))
            {
                kind = ValueKind.Text;
                return true;
            }

            if (left == null || right == null)
                return true;

            if (Expression.IsNumber(left.Value) && Expression.IsNumber(right.Value))
            {
                kind = op == Operator.Divide || left == ValueKind.Real || right == ValueKind.Real ? ValueKind.Real : ValueKind.Integer;
                return true;
            }

            if (left == ValueKind.Duration && right == ValueKind.Duration && (op == Operator.Add || op == Operator.Subtract))
            {
                kind = ValueKind.Duration;
                return true;
            }

            var scaling = op == Operator.Multiply || op == Operator.Divide;
            if (scaling && left == ValueKind.Duration && Expression.IsNumber(right.Value)
                || op == Operator.Multiply && Expression.IsNumber(left.Value) && right == ValueKind.Duration)
            {
                kind = ValueKind.Duration;
                return true;
            }

            return false;
        }

        /// <summary>
        /// <paramref name="given" /> rounded to <paramref name="decimals" /> decimals, halves away from zero: an integer where they
        /// are 0, a real otherwise; or why it comes to nothing.
        /// </summary>
        public static ExpressionFailure Round(Literal given, int decimals, out Literal value)
        {
            value = default(Literal);
            if (!Expression.IsNumber(given.Kind) || decimals < 0)
                return ExpressionFailure.Mistyped;

            if (decimals > 0)
            {
                value = given.Kind == ValueKind.Integer
                    ? Literal.Of((double)given.Integer)
                    : Literal.Of(Math.Round(given.Number, decimals, MidpointRounding.AwayFromZero));
                return ExpressionFailure.None;
            }

            if (given.Kind == ValueKind.Integer)
            {
                value = given;
                return ExpressionFailure.None;
            }

            var rounded = Math.Round(given.Number, MidpointRounding.AwayFromZero);
            if (double.IsNaN(rounded) || rounded >= 9223372036854775808d || rounded < -9223372036854775808d)
                return ExpressionFailure.Overflowed;

            value = Literal.Of((long)rounded);
            return ExpressionFailure.None;
        }

        // A real with no fraction as an integer; overflowed where an integer cannot hold it, and no number where it is none.
        static ExpressionFailure Integral(double whole, out Literal value)
        {
            value = default(Literal);
            if (double.IsNaN(whole))
                return ExpressionFailure.NoNumber;

            if (whole >= 9223372036854775808d || whole < -9223372036854775808d)
                return ExpressionFailure.Overflowed;

            value = Literal.Of((long)whole);
            return ExpressionFailure.None;
        }

        // A real a function gives, as a value: no number where it is none, overflowed where it is too large for a real.
        static ExpressionFailure Real(double number, out Literal value)
        {
            value = Literal.Of(number);
            if (double.IsNaN(number))
                return ExpressionFailure.NoNumber;

            return double.IsInfinity(number) ? ExpressionFailure.Overflowed : ExpressionFailure.None;
        }

        /// <summary>What <paramref name="function" /> makes of <paramref name="given" />, or why it makes nothing.</summary>
        /// <remarks>A <c>round</c> is worked out by <see cref="Round" />, which takes its decimals.</remarks>
        public static ExpressionFailure Apply(FunctionKind function, IList<Literal> given, out Literal value)
        {
            value = default(Literal);
            var integers = true;
            for (var i = 0; i < given.Count; i++)
            {
                if (!Expression.IsNumber(given[i].Kind))
                    return ExpressionFailure.Mistyped;

                integers &= given[i].Kind == ValueKind.Integer;
            }

            if (given.Count == 0)
                return ExpressionFailure.NoValue;

            var first = given[0];
            switch (function)
            {
                case FunctionKind.Abs:
                    if (integers && first.Integer == long.MinValue)
                        return ExpressionFailure.Overflowed;

                    value = integers ? Literal.Of(Math.Abs(first.Integer)) : Literal.Of(Math.Abs(first.Number));
                    return ExpressionFailure.None;
                case FunctionKind.Min:
                case FunctionKind.Max:
                    return Extreme(function == FunctionKind.Max, given, integers, out value);
                case FunctionKind.Clamp:
                    return Clamped(first, given[1], given[2], integers, out value);
                case FunctionKind.Sign:
                    return Signed(first, out value);
                case FunctionKind.Floor:
                case FunctionKind.Ceiling:
                    if (first.Kind == ValueKind.Integer)
                    {
                        value = first;
                        return ExpressionFailure.None;
                    }

                    return Integral(function == FunctionKind.Floor ? Math.Floor(first.Number) : Math.Ceiling(first.Number), out value);
                case FunctionKind.Power:
                    return Real(Math.Pow(first.Number, given[1].Number), out value);
                case FunctionKind.ArcTangentOfPoint:
                    return Real(Math.Atan2(first.Number, given[1].Number) * DegreesPerRadian, out value);
                case FunctionKind.Sine:
                case FunctionKind.Cosine:
                case FunctionKind.Tangent:
                    return Turned(function, first.Number, out value);
            }

            return Real(OfOne(function, first.Number), out value);
        }

        // The number of degrees in a radian, and of radians in a degree, each worked out from Math.PI once.
        const double DegreesPerRadian = 180 / Math.PI;
        const double RadiansPerDegree = Math.PI / 180;

        // What a function of one number that gives a real makes of it; NaN where the number is outside what it takes.
        static double OfOne(FunctionKind function, double x)
        {
            switch (function)
            {
                case FunctionKind.SquareRoot: return x < 0 ? double.NaN : Math.Sqrt(x);
                case FunctionKind.Exponential: return Math.Exp(x);
                case FunctionKind.NaturalLogarithm: return x <= 0 ? double.NaN : Math.Log(x);
                case FunctionKind.CommonLogarithm: return x <= 0 ? double.NaN : Math.Log10(x);
                case FunctionKind.ArcSine: return x < -1 || x > 1 ? double.NaN : Math.Asin(x) * DegreesPerRadian;
                case FunctionKind.ArcCosine: return x < -1 || x > 1 ? double.NaN : Math.Acos(x) * DegreesPerRadian;
                case FunctionKind.ArcTangent: return Math.Atan(x) * DegreesPerRadian;
            }

            return double.NaN;
        }

        // The sine, cosine or tangent of an angle in degrees. The angle is brought within one turn first, which a remainder does
        // exactly, so a whole number of right angles gives its exact value, and the tangent of a right angle no number.
        static ExpressionFailure Turned(FunctionKind function, double degrees, out Literal value)
        {
            var turn = degrees % 360;
            if (turn < 0)
                turn += 360;

            if (turn % 90 != 0)
            {
                var radians = turn * RadiansPerDegree;
                var worked = function == FunctionKind.Sine ? Math.Sin(radians) : function == FunctionKind.Cosine ? Math.Cos(radians) : Math.Tan(radians);
                return Real(worked, out value);
            }

            // Right angles counted from 0: the sine runs 0, 1, 0, -1, and the cosine is the sine a right angle on.
            var quarter = (long)(turn / 90) % 4;
            if (function == FunctionKind.Tangent)
                return Real(quarter % 2 == 0 ? 0d : double.NaN, out value);

            if (function == FunctionKind.Cosine)
                quarter = (quarter + 1) % 4;

            return Real(quarter == 1 ? 1d : quarter == 3 ? -1d : 0d, out value);
        }

        // The smallest or largest of given: an integer where all of them are.
        static ExpressionFailure Extreme(bool largest, IList<Literal> given, bool integers, out Literal value)
        {
            var best = given[0];
            for (var i = 1; i < given.Count; i++)
            {
                if (largest ? given[i].Number > best.Number : given[i].Number < best.Number)
                    best = given[i];
            }

            value = integers ? best : Literal.Of(best.Number);
            return ExpressionFailure.None;
        }

        // held kept between low and high, as integers where all three are; no number where low is above high.
        static ExpressionFailure Clamped(Literal held, Literal low, Literal high, bool integers, out Literal value)
        {
            value = default(Literal);
            if (integers)
            {
                if (low.Integer > high.Integer)
                    return ExpressionFailure.NoNumber;

                value = Literal.Of(Math.Min(Math.Max(held.Integer, low.Integer), high.Integer));
                return ExpressionFailure.None;
            }

            if (low.Number > high.Number)
                return ExpressionFailure.NoNumber;

            return Real(Math.Min(Math.Max(held.Number, low.Number), high.Number), out value);
        }

        // -1, 0 or 1 as given is below, at or above zero; no number where it is none.
        static ExpressionFailure Signed(Literal given, out Literal value)
        {
            value = default(Literal);
            var number = given.Number;
            if (given.Kind == ValueKind.Integer)
            {
                value = Literal.Of(Math.Sign(given.Integer));
                return ExpressionFailure.None;
            }

            if (double.IsNaN(number))
                return ExpressionFailure.NoNumber;

            value = Literal.Of(number > 0 ? 1L : number < 0 ? -1L : 0L);
            return ExpressionFailure.None;
        }

        /// <summary>The kind <paramref name="function" /> makes of arguments of the kinds <paramref name="given" />; false where they are not numbers, and null where one's kind is not known.</summary>
        public static bool TypeOf(FunctionKind function, IList<ValueKind?> given, out ValueKind? kind)
        {
            kind = null;
            var integers = true;
            var known = true;
            for (var i = 0; i < given.Count; i++)
            {
                if (given[i] == null)
                {
                    known = false;
                    continue;
                }

                if (!Expression.IsNumber(given[i].Value))
                    return false;

                integers &= given[i] == ValueKind.Integer;
            }

            switch (function)
            {
                case FunctionKind.Sign:
                case FunctionKind.Floor:
                case FunctionKind.Ceiling:
                    kind = ValueKind.Integer;
                    return true;
                case FunctionKind.Abs:
                case FunctionKind.Min:
                case FunctionKind.Max:
                case FunctionKind.Clamp:
                    if (known)
                        kind = integers ? ValueKind.Integer : ValueKind.Real;

                    return true;
            }

            kind = ValueKind.Real;
            return true;
        }

        /// <summary>What a reading of the values <paramref name="values" /> comes to under <paramref name="combine" />, or why it comes to nothing.</summary>
        public static ExpressionFailure Combine(Combination combine, List<Literal> values, out Literal value)
        {
            value = default(Literal);
            if (combine == Combination.None)
            {
                if (values.Count > 1)
                    return ExpressionFailure.ManyBlocks;

                if (values.Count == 0)
                    return ExpressionFailure.NoValue;

                if (values[0].Kind == ValueKind.NoAnswer)
                    return values[0].AwaitsAnswer ? ExpressionFailure.AwaitsAnswer : ExpressionFailure.NoAnswer;

                value = values[0];
                return ExpressionFailure.None;
            }

            if (values.Count == 0)
            {
                if (combine != Combination.Sum)
                    return ExpressionFailure.NoValue;

                value = Literal.Of(0L);
                return ExpressionFailure.None;
            }

            var integers = true;
            var total = 0d;
            var whole = 0L;
            var overflowed = false;
            for (var i = 0; i < values.Count; i++)
            {
                if (values[i].Kind == ValueKind.NoAnswer)
                    return values[i].AwaitsAnswer ? ExpressionFailure.AwaitsAnswer : ExpressionFailure.NoAnswer;

                if (!Expression.IsNumber(values[i].Kind))
                    return ExpressionFailure.Mistyped;

                integers &= values[i].Kind == ValueKind.Integer;
                total += values[i].Number;
                if (values[i].Kind != ValueKind.Integer)
                    continue;

                long added;
                if (Whole(Operator.Add, whole, values[i].Integer, out added))
                    whole = added;
                else
                    overflowed = true;
            }

            switch (combine)
            {
                case Combination.Sum:
                    if (integers)
                    {
                        value = Literal.Of(whole);
                        return overflowed ? ExpressionFailure.Overflowed : ExpressionFailure.None;
                    }

                    return Finite(total, out value);

                case Combination.Average:
                    return Finite(total / values.Count, out value);
            }

            return Apply(combine == Combination.Min ? FunctionKind.Min : FunctionKind.Max, values, out value);
        }
    }
}
