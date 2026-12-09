using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Lumel;
using Lumel.Layout;
using Lumel.Text;

namespace Sprocket.Host.SpaceEngineers.Features.Expressions
{
    public partial class ExpressionShelf
    {
        Label _heading;
        Flow _pieces;

        /// <summary>Makes the shelf top to bottom: its heading over its pieces, which wrap onto as many lines as they need.</summary>
        void CreateView()
        {
            Style = Styles.ExpressionShelf;
            Placement = Flex.Grow;
            Align = Align.FillHeight;
            Children.Add(new Label { Style = Styles.Detail }.As(out _heading));
            Children.Add(new Flow { Base = { Spacing = Gaps.Parts, LineSpacing = Gaps.Parts }, Align = Align.FillWidth }.As(out _pieces));
        }
    }
}
