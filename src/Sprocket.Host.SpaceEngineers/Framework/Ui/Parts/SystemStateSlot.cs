using Lumel.Input;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>One of the logic system's states, as what a step sets, what an if tests, or the value either takes from it.</summary>
    public sealed class SystemStateSlot : SentenceSlot
    {
        readonly ArgumentRole? _holds;

        /// <summary>
        /// The part naming the state <paramref name="name" />, opening the question it was answered with through <paramref name="opens" />;
        /// the value taken from it, <paramref name="holds" /> to what holds the part, where that is given.
        /// </summary>
        public SystemStateSlot(string name, ICommand opens, ArgumentRole? holds = null) : base(opens)
        {
            Name = name ?? "";
            _holds = holds;
        }

        /// <summary>The name of the state the part names.</summary>
        public string Name { get; private set; }

        /// <summary>Whether it names no state, which is a program that cannot run.</summary>
        public override bool IsEmpty => Name.Length == 0;

        /// <summary>What the value taken from the state is to what holds the part, or null where the part names the state set, tested or watched.</summary>
        public ArgumentRole? Holds => _holds;

        /// <inheritdoc />
        public override bool Says(ArgumentRole role) => role == _holds;
    }
}
