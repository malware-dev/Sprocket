using Sprocket.Host.SpaceEngineers.Framework.Model;
using System.Collections.Generic;
using Lumel.Input;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>A length of time, in the unit the program writes it in.</summary>
    public sealed class DurationSlot : SentenceSlot
    {
        readonly IList<Mention> _pieces;

        /// <summary>A part saying <paramref name="length" />, pressed by <paramref name="opens" />.</summary>
        public DurationSlot(Duration length, ICommand opens) : this(length, "", opens)
        {
        }

        /// <summary>A part saying the setting <paramref name="setting" />, or <paramref name="length" /> where it is empty, pressed by <paramref name="opens" />.</summary>
        public DurationSlot(Duration length, string setting, ICommand opens) : this(length, setting, "", null, opens)
        {
        }

        /// <summary>
        /// A part saying the expression written <paramref name="expression" />, in <paramref name="pieces" /> where they are given, or the setting
        /// <paramref name="setting" /> where that is empty, or <paramref name="length" /> where both are, pressed by <paramref name="opens" />.
        /// </summary>
        public DurationSlot(Duration length, string setting, string expression, IList<Mention> pieces, ICommand opens) : base(opens)
        {
            Length = length;
            Setting = setting ?? "";
            Expression = expression ?? "";
            _pieces = Expression.Length == 0 ? null : pieces;
        }

        /// <summary>The length it says.</summary>
        public Duration Length { get; private set; }

        /// <summary>The setting whose length it says, or empty where it says <see cref="Length" /> itself.</summary>
        public string Setting { get; private set; }

        /// <summary>The expression whose length it says, as the program writes it, or empty where it says a setting or <see cref="Length" />.</summary>
        public string Expression { get; private set; }

        /// <inheritdoc />
        public override IList<Mention> Pieces => _pieces;

        /// <summary>False, since a duration always has a value.</summary>
        public override bool IsEmpty => false;
    }
}
