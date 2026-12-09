namespace Sprocket.Host.SpaceEngineers.Framework.Language.Format.Upgrades
{
    /// <summary>
    /// Version 3 alpha 7: a system declares the groups its sequences run one at a time in, <c>exclusive group Drilling</c> or
    /// <c>preemptive group Drilling</c>, and a sequence joins one with <c>in Drilling</c>. A program written before it puts
    /// <c>exclusive Drilling</c> on each sequence instead: that sequence is read as in the <c>exclusive</c> group Drilling,
    /// which the system declares as it is read.
    /// </summary>
    /// <remarks>Carried over while the script is read; the program is written in the new form the next time it is saved.</remarks>
    public sealed class SequenceGroups : FormatChange
    {
        /// <inheritdoc />
        public override int Arrived => 7;

        /// <summary>Whether a program written for <paramref name="draft" /> of version <paramref name="version" /> declares its groups.</summary>
        public static bool Reads(int version, int draft)
        {
            return version > 3 || version == 3 && draft >= 7;
        }
    }
}
