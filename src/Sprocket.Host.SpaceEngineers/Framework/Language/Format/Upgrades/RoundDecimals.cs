namespace Sprocket.Host.SpaceEngineers.Framework.Language.Format.Upgrades
{
    /// <summary>
    /// Version 3 alpha 4: <c>round</c> takes how many decimals it rounds to, <c>round(a, decimals)</c>. A program written
    /// before it says <c>round(a)</c>, which rounded to a whole number, read as <c>round(a, 0)</c>.
    /// </summary>
    /// <remarks>
    /// Carried over while the script is parsed: a one-argument <c>round</c> is refused once read as an expression, before any
    /// program-level change could reach it.
    /// </remarks>
    public sealed class RoundDecimals : FormatChange
    {
        /// <inheritdoc />
        public override int Arrived => 4;

        /// <summary>Whether a program written for <paramref name="draft" /> of version <paramref name="version" /> was written before the change, so a <c>round</c> with one argument rounds to 0 decimals.</summary>
        public static bool Before(int version, int draft)
        {
            return version < 3 || version == 3 && draft < 4;
        }
    }
}
