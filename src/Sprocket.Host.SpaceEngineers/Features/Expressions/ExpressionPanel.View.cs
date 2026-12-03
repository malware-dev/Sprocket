using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Lumel;
using Lumel.Controls;
using Lumel.Layout;
using Lumel.Text;
using Lumel.Viewing;

namespace Sprocket.Host.SpaceEngineers.Features.Expressions
{
    public partial class ExpressionPanel
    {
        ExpressionTray _tray;
        Label _hint;
        Label _asideHeading;
        Flow _asides;
        ScrollView _scroll;
        HStack _board;
        Button _optimize;
        Label _optimized;
        RichText _why;
        Label _now;

        /// <summary>
        /// Makes the page top to bottom: the tray of pieces to drag with the bin beside it, the hint while dragging, the places
        /// pieces are set aside in, the well the expression is built in, Optimize, what is wrong with the expression, and what it
        /// comes to now.
        /// </summary>
        /// <remarks>The tray stands above the expression, so it stays where it is as the expression grows.</remarks>
        void CreateView()
        {
            Base.Spacing = Gaps.Items;
            Base.Padding = new Thickness(Gaps.Sections);
            // Given the whole of the screen's room, it stands from the top, so the expression stays put as the hint over it comes and goes.
            Align = Align.FillWidth | Align.Top;

            Children.Add(new ExpressionTray(Grab).As(out _tray));
            Children.Add(new Label { Style = Styles.Detail }.As(out _hint));
            Children.Add(new HStack
            {
                Base = { Spacing = Gaps.Parts },
                Children =
                {
                    new Label { Style = Styles.Detail, Align = Align.Center }.As(out _asideHeading),
                    // The places wrap onto the next line where they do not fit on one.
                    new Flow { Base = { Spacing = Gaps.Parts, LineSpacing = Gaps.Parts }, Placement = Flex.Grow }.As(out _asides)
                }
            });
            Children.Add(new HStack
            {
                Style = Styles.ExpressionLine,
                Align = Align.FillWidth,
                Children =
                {
                    // An expression wider than the page scrolls sideways, every box in it kept on the one line.
                    new ScrollView
                    {
                        Style = Styles.ScrollView,
                        ScrollsVertically = false,
                        ScrollsHorizontally = true,
                        FitsContent = true,
                        Placement = Flex.Grow,
                        Content = new HStack { Align = Align.Left | Align.Center }.As(out _board)
                    }.As(out _scroll)
                }
            });
            Children.Add(new HStack
            {
                Base = { Spacing = Gaps.Parts },
                Children =
                {
                    new Button { Style = Styles.Word }.As(out _optimize),
                    new Label { Style = Styles.Detail, Align = Align.Center }.As(out _optimized)
                }
            });
            Children.Add(new RichText { Style = Styles.ProblemRemark, TextWrapping = TextWrapping.Wrap, IsVisible = false }.As(out _why));
            Children.Add(new Label { Style = Styles.ValueLabel }.As(out _now));
        }
    }
}
