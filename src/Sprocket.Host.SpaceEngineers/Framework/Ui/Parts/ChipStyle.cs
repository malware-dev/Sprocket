using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Lumel.Controls;
using Lumel.Styling;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>How a part of a sentence looks, and how it changes while nothing fills it, while it cannot be pressed, and while hot.</summary>
    public class ChipStyle : Style<Chip, ChipLook>
    {
        /// <summary>A style with nothing set, which applies as the neutral values.</summary>
        public ChipStyle()
        {
        }

        /// <summary>A style that is everything <paramref name="basedOn" /> is, with whatever this sets laid over it.</summary>
        public ChipStyle(IStyle<Chip> basedOn) : base(basedOn)
        {
        }

        /// <summary>A style that is everything <paramref name="basedOn" />, a button's style, is, with whatever this sets laid over it.</summary>
        public ChipStyle(IStyle<Button> basedOn) : base(basedOn)
        {
        }

        /// <summary>What changes while nothing fills the part.</summary>
        public ChipLook Empty => this[LookStates.Empty];

        /// <summary>What changes while the part cannot be pressed.</summary>
        public ChipLook Still => this[LookStates.Still];
    }
}
