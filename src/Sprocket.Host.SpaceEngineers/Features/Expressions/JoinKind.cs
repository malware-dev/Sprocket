namespace Sprocket.Host.SpaceEngineers.Features.Expressions
{
    /// <summary>What a box of the expression builder does with the values in it.</summary>
    public enum JoinKind
    {
        /// <summary>Adds the two values, or joins them where either is a text.</summary>
        Add,

        /// <summary>Takes the second value from the first.</summary>
        Subtract,

        /// <summary>Multiplies the two values.</summary>
        Multiply,

        /// <summary>Divides the first value by the second.</summary>
        Divide,

        /// <summary>The value with its sign turned around.</summary>
        Negate,

        /// <summary>The lower of the values.</summary>
        Lowest,

        /// <summary>The higher of the values.</summary>
        Highest,

        /// <summary>The value rounded to the nearest integer.</summary>
        Rounded,

        /// <summary>The value without its minus sign.</summary>
        WithoutSign,

        /// <summary>The first value kept between the second and the third.</summary>
        Clamped,

        /// <summary>-1, 0 or 1 as the value is below, at or above zero.</summary>
        SignOf,

        /// <summary>The value rounded down to an integer.</summary>
        RoundedDown,

        /// <summary>The value rounded up to an integer.</summary>
        RoundedUp,

        /// <summary>The square root of the value.</summary>
        SquareRoot,

        /// <summary>The first value to the power of the second.</summary>
        Power,

        /// <summary>e to the power of the value.</summary>
        Exponential,

        /// <summary>The natural logarithm of the value.</summary>
        NaturalLogarithm,

        /// <summary>The logarithm of the value to base 10.</summary>
        CommonLogarithm,

        /// <summary>The sine of an angle in degrees.</summary>
        Sine,

        /// <summary>The cosine of an angle in degrees.</summary>
        Cosine,

        /// <summary>The tangent of an angle in degrees.</summary>
        Tangent,

        /// <summary>The angle in degrees whose sine is the value.</summary>
        ArcSine,

        /// <summary>The angle in degrees whose cosine is the value.</summary>
        ArcCosine,

        /// <summary>The angle in degrees whose tangent is the value.</summary>
        ArcTangent,

        /// <summary>The angle in degrees of the point the first value up and the second along.</summary>
        ArcTangentOfPoint,

        /// <summary>The number as text with a given count of decimals.</summary>
        Formatted,

        /// <summary>On where the two values are the same.</summary>
        Is,

        /// <summary>On where the two values differ.</summary>
        IsNot,

        /// <summary>On where the first value is higher than the second.</summary>
        Above,

        /// <summary>On where the first value is the second or higher.</summary>
        AtLeast,

        /// <summary>On where the first value is lower than the second.</summary>
        Below,

        /// <summary>On where the first value is the second or lower.</summary>
        AtMost,

        /// <summary>The other flag: on becomes off, off becomes on.</summary>
        Not,

        /// <summary>On where both flags are on.</summary>
        And,

        /// <summary>On where either flag is on.</summary>
        Or
    }
}
