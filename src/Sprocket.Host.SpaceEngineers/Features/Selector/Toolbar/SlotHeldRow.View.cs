using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Lumel;

namespace Sprocket.Host.SpaceEngineers.Features.Selector.Toolbar
{
    public partial class SlotHeldRow
    {
        Chip _blocks;
        Chip _answers;

        /// <summary>Makes the blocks' part and the part beside it, standing in from the row's mark as the name above them does.</summary>
        void CreateView()
        {
            Base.Spacing = Gaps.Parts;
            Base.Padding = new Thickness(48f, 0f, 8f, 0f);
            Children.Add(new Chip(false) { Spacing = Gaps.Within }.As(out _blocks));
            Children.Add(new Chip { IsVisible = false, Align = Align.Top }.As(out _answers));
        }
    }
}
