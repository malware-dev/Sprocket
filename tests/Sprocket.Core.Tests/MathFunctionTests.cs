using Sprocket.Host.SpaceEngineers.Features.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Language.Format;
using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Xunit;

namespace Sprocket.Tests;

/// <summary>
/// The functions on numbers: what each comes to, whether it gives an integer or a real, which arguments it has no number for,
/// and that a call of fixed values folds to its value unless it fails.
/// </summary>
public class MathFunctionTests
{
    static Expression Argument(object given) => new Operand(given is long whole ? Literal.Of(whole) : Literal.Of(Convert.ToDouble(given)));

    static Function Call(FunctionKind kind, params object[] given) => new(kind, given.Select(Argument).ToList());

    static ExpressionFailure Worked(FunctionKind kind, out Literal value, params object[] given) => Call(kind, given).Evaluate(null!, out value);

    /// <summary>A function whose result is an integer where its arguments are, abs, min, max and clamp, gives one; a real argument makes it a real.</summary>
    [Theory]
    [InlineData(FunctionKind.Abs, 3L, -3L)]
    [InlineData(FunctionKind.Min, 1L, 2L, 1L)]
    [InlineData(FunctionKind.Max, 3L, 2L, 3L, 1L)]
    [InlineData(FunctionKind.Clamp, 10L, 12L, 0L, 10L)]
    [InlineData(FunctionKind.Clamp, 0L, -4L, 0L, 10L)]
    [InlineData(FunctionKind.Clamp, 5L, 5L, 0L, 10L)]
    [InlineData(FunctionKind.Clamp, 7L, 7L, 7L, 7L)]
    public void AFunctionOfIntegersGivesAnInteger(FunctionKind kind, long expected, params object[] given)
    {
        Assert.Equal(ExpressionFailure.None, Worked(kind, out var value, given));
        Assert.Equal(ValueKind.Integer, value.Kind);
        Assert.Equal(expected, value.Integer);
        Assert.True(Call(kind, given).TypeOf(null!, out var typed));
        Assert.Equal(ValueKind.Integer, typed);
    }

    /// <summary>abs, min, max and clamp give a real where any argument is one.</summary>
    [Theory]
    [InlineData(FunctionKind.Abs, 2.5, -2.5)]
    [InlineData(FunctionKind.Min, 1.5, 2L, 1.5)]
    [InlineData(FunctionKind.Max, 2.0, 2L, 1.5)]
    [InlineData(FunctionKind.Clamp, 0.0, -1.5, 0L, 10L)]
    [InlineData(FunctionKind.Clamp, 2.5, 3L, 0L, 2.5)]
    public void AFunctionOfARealGivesAReal(FunctionKind kind, double expected, params object[] given)
    {
        Assert.Equal(ExpressionFailure.None, Worked(kind, out var value, given));
        Assert.Equal(ValueKind.Real, value.Kind);
        Assert.Equal(expected, value.Real);
        Assert.True(Call(kind, given).TypeOf(null!, out var typed));
        Assert.Equal(ValueKind.Real, typed);
    }

    /// <summary>sign, floor and ceil always give an integer.</summary>
    [Theory]
    [InlineData(FunctionKind.Sign, -1L, -4L)]
    [InlineData(FunctionKind.Sign, 0L, 0L)]
    [InlineData(FunctionKind.Sign, 1L, 9L)]
    [InlineData(FunctionKind.Sign, -1L, -0.5)]
    [InlineData(FunctionKind.Sign, 0L, 0.0)]
    [InlineData(FunctionKind.Sign, 1L, 2.5)]
    [InlineData(FunctionKind.Floor, 2L, 2.7)]
    [InlineData(FunctionKind.Floor, -3L, -2.3)]
    [InlineData(FunctionKind.Floor, 5L, 5L)]
    [InlineData(FunctionKind.Ceiling, 3L, 2.3)]
    [InlineData(FunctionKind.Ceiling, -2L, -2.7)]
    [InlineData(FunctionKind.Ceiling, -5L, -5L)]
    public void SignFloorAndCeilGiveAnInteger(FunctionKind kind, long expected, object given)
    {
        Assert.Equal(ExpressionFailure.None, Worked(kind, out var value, given));
        Assert.Equal(ValueKind.Integer, value.Kind);
        Assert.Equal(expected, value.Integer);
        Assert.True(Call(kind, given).TypeOf(null!, out var typed));
        Assert.Equal(ValueKind.Integer, typed);
    }

    /// <summary>
    /// The roots, powers, logarithms and angles give a real, an integer argument included; sin, cos and tan take degrees,
    /// and the arcs give degrees, a whole number of right angles exactly.
    /// </summary>
    [Theory]
    [InlineData(FunctionKind.SquareRoot, 3.0, 9L)]
    [InlineData(FunctionKind.SquareRoot, 1.5, 2.25)]
    [InlineData(FunctionKind.Power, 8.0, 2L, 3L)]
    [InlineData(FunctionKind.Power, 0.25, 2L, -2L)]
    [InlineData(FunctionKind.Exponential, 1.0, 0L)]
    [InlineData(FunctionKind.NaturalLogarithm, 0.0, 1L)]
    [InlineData(FunctionKind.CommonLogarithm, 3.0, 1000L)]
    [InlineData(FunctionKind.Sine, 1.0, 90L)]
    [InlineData(FunctionKind.Sine, 0.0, 180L)]
    [InlineData(FunctionKind.Sine, -1.0, -90L)]
    [InlineData(FunctionKind.Sine, -1.0, 630L)]
    [InlineData(FunctionKind.Cosine, 1.0, 0L)]
    [InlineData(FunctionKind.Cosine, 0.0, 90L)]
    [InlineData(FunctionKind.Cosine, -1.0, 180L)]
    [InlineData(FunctionKind.Cosine, 0.0, 270.0)]
    [InlineData(FunctionKind.Tangent, 0.0, 180L)]
    [InlineData(FunctionKind.ArcSine, 90.0, 1L)]
    [InlineData(FunctionKind.ArcSine, -90.0, -1L)]
    [InlineData(FunctionKind.ArcCosine, 0.0, 1L)]
    [InlineData(FunctionKind.ArcCosine, 180.0, -1L)]
    [InlineData(FunctionKind.ArcTangent, 45.0, 1L)]
    [InlineData(FunctionKind.ArcTangentOfPoint, 45.0, 1L, 1L)]
    [InlineData(FunctionKind.ArcTangentOfPoint, 135.0, 1L, -1L)]
    [InlineData(FunctionKind.ArcTangentOfPoint, -90.0, -2L, 0L)]
    public void ARealFunctionGivesAReal(FunctionKind kind, double expected, params object[] given)
    {
        Assert.Equal(ExpressionFailure.None, Worked(kind, out var value, given));
        Assert.Equal(ValueKind.Real, value.Kind);
        Assert.Equal(expected, value.Real, 12);
        Assert.True(Call(kind, given).TypeOf(null!, out var typed));
        Assert.Equal(ValueKind.Real, typed);
    }

    /// <summary>An angle that is no whole number of right angles is worked out in degrees.</summary>
    [Theory]
    [InlineData(FunctionKind.Sine, 0.5, 30L)]
    [InlineData(FunctionKind.Cosine, 0.5, 60L)]
    [InlineData(FunctionKind.Tangent, 1.0, 45L)]
    [InlineData(FunctionKind.Tangent, -1.0, -45L)]
    [InlineData(FunctionKind.ArcSine, 30.0, 0.5)]
    [InlineData(FunctionKind.ArcCosine, 60.0, 0.5)]
    public void AnAngleIsInDegrees(FunctionKind kind, double expected, object given)
    {
        Assert.Equal(ExpressionFailure.None, Worked(kind, out var value, given));
        Assert.Equal(expected, value.Real, 12);
    }

    /// <summary>
    /// A function with no number for its arguments says so: the square root or logarithm of a negative number, the logarithm
    /// of 0, an arcsine or arccosine past -1 to 1, the tangent of a right angle, and a clamp whose low is above its high.
    /// </summary>
    [Theory]
    [InlineData(FunctionKind.SquareRoot, -1L)]
    [InlineData(FunctionKind.SquareRoot, -0.25)]
    [InlineData(FunctionKind.NaturalLogarithm, 0L)]
    [InlineData(FunctionKind.NaturalLogarithm, -2.5)]
    [InlineData(FunctionKind.CommonLogarithm, 0L)]
    [InlineData(FunctionKind.CommonLogarithm, -10L)]
    [InlineData(FunctionKind.ArcSine, 2L)]
    [InlineData(FunctionKind.ArcSine, -1.5)]
    [InlineData(FunctionKind.ArcCosine, 1.0001)]
    [InlineData(FunctionKind.ArcCosine, -2L)]
    [InlineData(FunctionKind.Tangent, 90L)]
    [InlineData(FunctionKind.Tangent, -90L)]
    [InlineData(FunctionKind.Tangent, 270.0)]
    [InlineData(FunctionKind.Power, -8L, 0.5)]
    [InlineData(FunctionKind.Clamp, 5L, 10L, 1L)]
    [InlineData(FunctionKind.Clamp, 5L, 1.5, 1L)]
    public void AFunctionWithNoNumberSaysSo(FunctionKind kind, params object[] given)
    {
        Assert.Equal(ExpressionFailure.NoNumber, Worked(kind, out _, given));
    }

    /// <summary>A function whose result is too large to hold, as a real or as an integer, has overflowed.</summary>
    [Theory]
    [InlineData(FunctionKind.Exponential, 1000L)]
    [InlineData(FunctionKind.Power, 10L, 400L)]
    [InlineData(FunctionKind.Floor, 1e200)]
    [InlineData(FunctionKind.Ceiling, -1e200)]
    [InlineData(FunctionKind.Abs, long.MinValue)]
    public void AFunctionTooLargeHasOverflowed(FunctionKind kind, params object[] given)
    {
        Assert.Equal(ExpressionFailure.Overflowed, Worked(kind, out _, given));
    }

    /// <summary>A function of anything but numbers is of the wrong kind.</summary>
    [Fact]
    public void AFunctionOfTextIsMistyped()
    {
        var call = new Function(FunctionKind.SquareRoot, new List<Expression> { new Operand(Literal.Of("nine")) });

        Assert.Equal(ExpressionFailure.Mistyped, call.Evaluate(null!, out _));
        Assert.False(call.TypeOf(null!, out _));
    }

    /// <summary>A function of fixed values folds to its value, inside a calculation too; one with no number is left to fail where it runs.</summary>
    [Theory]
    [InlineData("min(2, 3)", "2")]
    [InlineData("sqrt(9)", "3")]
    [InlineData("clamp(12, 0, 10) + 1", "11")]
    [InlineData("floor(2.5) * 2", "4")]
    [InlineData("sqrt(-1)", "sqrt(-1)")]
    [InlineData("clamp(5, 10, 1)", "clamp(5, 10, 1)")]
    [InlineData("tan(90) + 1", "tan(90) + 1")]
    public void AFunctionOfFixedValuesFolds(string written, string folded)
    {
        Assert.Equal(folded, Folding.Fold(Parsed(written), null!).Written);
    }

    /// <summary>Every function is shown in the builder as a box of its own, and that box builds the function back.</summary>
    [Fact]
    public void EveryFunctionHasABoxOfItsOwn()
    {
        var boxes = new HashSet<JoinKind>();
        for (var i = 0; i < Function.Count; i++)
        {
            var kind = (FunctionKind)i;
            var box = JoinKinds.Of(kind);
            Assert.True(boxes.Add(box), $"{kind} shares its box");
            Assert.True(JoinKinds.IsFunction(box, out var back));
            Assert.Equal(kind, back);
            Assert.Equal(Function.Least(kind, out _), DraftJoin.Places(box));
            Assert.Contains(box, ExpressionOffers.Calculations);
        }
    }

    static Expression Parsed(string written)
    {
        var program = new Automation();
        var text = ScriptFormat.Line + "\n\nsystem \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as Works\n{\n"
            + "    let count = 0.0\n\n    sequence 1 {\n        set count to " + written + "\n    }\n}\n";
        Assert.Equal("", ProgramReader.Load(text, program, new Values()));
        var step = (SetState)program.Systems[0].Sequences[0].Steps[0];
        return step.Expression;
    }
}
