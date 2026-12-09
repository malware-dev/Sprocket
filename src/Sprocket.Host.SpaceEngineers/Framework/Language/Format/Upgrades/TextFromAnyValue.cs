using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;

namespace Sprocket.Host.SpaceEngineers.Framework.Language.Format.Upgrades
{
    /// <summary>
    /// Version 3 alpha 7: a value of any type used where text is expected is converted to text, and an expression has the
    /// function <c>format</c>. A program written before it spells no <c>format</c> as a function: a name spelled like it,
    /// followed by brackets, is a kind there, as a type the system declares, and reads as it always did.
    /// </summary>
    /// <remarks>Carried over while the script is parsed; nothing a program says is rewritten.</remarks>
    public sealed class TextFromAnyValue : FormatChange
    {
        /// <inheritdoc />
        public override int Arrived => 7;

        /// <summary>Whether a program written for <paramref name="draft" /> of version <paramref name="version" /> reads the function <paramref name="kind" /> as one.</summary>
        public static bool Reads(FunctionKind kind, int version, int draft)
        {
            return kind != FunctionKind.Format || version > 3 || version == 3 && draft >= 7;
        }
    }
}
