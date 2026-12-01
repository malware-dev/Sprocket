using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;

namespace Sprocket.Host.SpaceEngineers.Framework.Language.Format.Upgrades
{
    /// <summary>
    /// Version 3 alpha 5: an expression has the functions <c>clamp</c>, <c>sign</c>, <c>floor</c>, <c>ceil</c>, <c>sqrt</c>,
    /// <c>pow</c>, <c>exp</c>, <c>log</c>, <c>log10</c>, <c>sin</c>, <c>cos</c>, <c>tan</c>, <c>asin</c>, <c>acos</c>,
    /// <c>atan</c> and <c>atan2</c>. A program written before it spells none of them as a function: a name spelled like one,
    /// followed by brackets, is a kind there, as a type the system declares, and reads as it always did.
    /// </summary>
    /// <remarks>Carried over while the script is parsed; nothing a program says is rewritten.</remarks>
    public sealed class MathFunctions : FormatChange
    {
        /// <inheritdoc />
        public override int Arrived => 5;

        /// <summary>Whether a program written for <paramref name="draft" /> of version <paramref name="version" /> reads the function <paramref name="kind" /> as one.</summary>
        public static bool Reads(FunctionKind kind, int version, int draft)
        {
            var arrived = kind != FunctionKind.Min && kind != FunctionKind.Max && kind != FunctionKind.Round && kind != FunctionKind.Abs;
            return !arrived || version > 3 || version == 3 && draft >= 5;
        }
    }
}
