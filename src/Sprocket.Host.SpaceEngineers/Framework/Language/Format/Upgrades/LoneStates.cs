namespace Sprocket.Host.SpaceEngineers.Framework.Language.Format.Upgrades
{
    /// <summary>
    /// Version 3 alpha 6: a state named alone, <c>wait pause</c> or <c>wait state(pause)</c>, is its value wherever a value goes,
    /// as it is inside an expression, and a bare name that is also another thing's, such as a setting's, is ambiguous there. A
    /// program written before it names no state alone where a value goes, and a bare name a setting and a state share is the
    /// setting's there.
    /// </summary>
    /// <remarks>Carried over while the script is read; nothing a program says is rewritten.</remarks>
    public sealed class LoneStates : FormatChange
    {
        /// <inheritdoc />
        public override int Arrived => 6;

        /// <summary>Whether a program written for <paramref name="draft" /> of version <paramref name="version" /> reads a state named alone as its value.</summary>
        public static bool Reads(int version, int draft)
        {
            return version > 3 || version == 3 && draft >= 6;
        }
    }
}
