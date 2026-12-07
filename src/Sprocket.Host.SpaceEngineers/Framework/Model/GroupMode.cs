namespace Sprocket.Host.SpaceEngineers.Framework.Model
{
    /// <summary>How the sequences of a group run one at a time, or that they do not.</summary>
    /// <remarks>Persisted only as the words a program declares a group with; the numbers are never stored.</remarks>
    public enum GroupMode
    {
        /// <summary>Not in a group: they run whenever they are started.</summary>
        None,

        /// <summary>A start while another sequence of the group runs is rejected: <c>exclusive group</c>.</summary>
        Exclusive,

        /// <summary>A start stops the sequence of the group that runs, and waits for its <c>finally</c>: <c>preemptive group</c>.</summary>
        Preemptive
    }
}
