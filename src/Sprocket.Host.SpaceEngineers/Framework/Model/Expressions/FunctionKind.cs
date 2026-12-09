namespace Sprocket.Host.SpaceEngineers.Framework.Model.Expressions
{
    /// <summary>The functions an expression has of its own.</summary>
    public enum FunctionKind
    {
        /// <summary>The smallest of two or more numbers.</summary>
        Min,

        /// <summary>The largest of two or more numbers.</summary>
        Max,

        /// <summary>A number to the nearest integer.</summary>
        Round,

        /// <summary>A number without its sign.</summary>
        Abs,

        /// <summary>A number held between a low and a high number.</summary>
        Clamp,

        /// <summary>Whether a number is below, at or above zero, as -1, 0 or 1.</summary>
        Sign,

        /// <summary>The integer at or below a number.</summary>
        Floor,

        /// <summary>The integer at or above a number.</summary>
        Ceiling,

        /// <summary>The square root of a number.</summary>
        SquareRoot,

        /// <summary>A number raised to the power of another.</summary>
        Power,

        /// <summary>e raised to the power of a number.</summary>
        Exponential,

        /// <summary>The natural logarithm of a number.</summary>
        NaturalLogarithm,

        /// <summary>The logarithm of a number to base 10.</summary>
        CommonLogarithm,

        /// <summary>The sine of an angle in degrees.</summary>
        Sine,

        /// <summary>The cosine of an angle in degrees.</summary>
        Cosine,

        /// <summary>The tangent of an angle in degrees.</summary>
        Tangent,

        /// <summary>The angle in degrees whose sine is a number.</summary>
        ArcSine,

        /// <summary>The angle in degrees whose cosine is a number.</summary>
        ArcCosine,

        /// <summary>The angle in degrees whose tangent is a number.</summary>
        ArcTangent,

        /// <summary>The angle in degrees of the point at y and x, from the x axis.</summary>
        ArcTangentOfPoint,

        /// <summary>A number as text with a given count of decimals.</summary>
        Format
    }
}
