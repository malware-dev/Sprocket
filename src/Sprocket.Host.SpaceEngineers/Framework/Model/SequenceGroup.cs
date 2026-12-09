namespace Sprocket.Host.SpaceEngineers.Framework.Model
{
    /// <summary>A group a logic system declares, whose sequences run one at a time in each instance: <c>preemptive group Drilling</c>.</summary>
    public sealed class SequenceGroup
    {
        /// <summary>The group called <paramref name="name" />, its sequences running one at a time as <paramref name="mode" /> says.</summary>
        public SequenceGroup(string name, GroupMode mode)
        {
            Name = name;
            Mode = mode;
        }

        /// <summary>What the group is called, by which its sequences join it.</summary>
        public string Name { get; }

        /// <summary>How its sequences run one at a time: <see cref="GroupMode.Exclusive" /> or <see cref="GroupMode.Preemptive" />.</summary>
        public GroupMode Mode { get; }
    }
}
