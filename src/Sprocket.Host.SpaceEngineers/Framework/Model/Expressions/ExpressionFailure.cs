namespace Sprocket.Host.SpaceEngineers.Framework.Model.Expressions
{
    /// <summary>Why an expression has no value.</summary>
    public enum ExpressionFailure
    {
        /// <summary>It has one.</summary>
        None,

        /// <summary>It divides by zero.</summary>
        DividedByZero,

        /// <summary>A reading has no value: no block to take one from, or the smallest, largest or average of no readings.</summary>
        NoValue,

        /// <summary>A reading names more than one block, and nothing says how to combine their values.</summary>
        ManyBlocks,

        /// <summary>An operand is of a kind its operator does not take.</summary>
        Mistyped,

        /// <summary>A setting it names has no value in the installation.</summary>
        Unanswered,

        /// <summary>It comes to a number too large for an integer, a real or a length of time.</summary>
        Overflowed,

        /// <summary>A part of it is missing: the player has not given it yet.</summary>
        Missing,

        /// <summary>
        /// It comes to no number: the square root or logarithm of a negative number, the logarithm of 0, an arcsine or arccosine
        /// of a number past -1 to 1, the tangent of a right angle, or a clamp whose low is above its high.
        /// </summary>
        NoNumber,

        /// <summary>A block read has no answer for its value right now, such as an altitude with no planet near.</summary>
        NoAnswer,

        /// <summary>A block read has no answer for its value yet, and the reading was told to wait for one.</summary>
        AwaitsAnswer
    }
}
