using Lumel;
using Lumel.Styling;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>What a part of a sentence looks like in one state, on top of what any button's words do: the room around its plain words.</summary>
    public class SlotChipLook : TextLook
    {
        Thickness? _wordsPadding;

        /// <summary>The room around each of its plain words, where they stand as a name renamed in place does, or null for none.</summary>
        public Thickness? WordsPadding
        {
            get { return _wordsPadding; }
            set
            {
                _wordsPadding = value;
                OnChanged();
            }
        }

        /// <inheritdoc />
        public override void Merge(ElementLook over)
        {
            base.Merge(over);
            var look = over as SlotChipLook;
            if (look == null)
                return;

            _wordsPadding = look._wordsPadding ?? _wordsPadding;
        }

        /// <inheritdoc />
        public override void Clear()
        {
            base.Clear();
            _wordsPadding = null;
        }
    }
}
