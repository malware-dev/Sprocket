using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Lumel;
using Lumel.Controls;
using Lumel.Images;
using Lumel.Layout;
using Lumel.Text;

namespace Sprocket.Host.SpaceEngineers.Features.Expressions
{
    public partial class ExpressionTray
    {
        SearchBox _search;
        ExpressionShelf _calculations;
        ExpressionShelf _conditions;
        ExpressionShelf _typed;
        ExpressionShelf _sources;
        HStack _bin;
        Label _binWords;

        /// <summary>
        /// Makes the tray top to bottom: the search over every shelf, then left to right the calculations, the comparisons and what
        /// joins flags, the fixed values, the kinds of value, and the bin.
        /// </summary>
        void CreateView()
        {
            Base.Spacing = Gaps.Parts;
            Align = Align.FillWidth;
            // As wide as a pick's column, standing at the tray's right.
            Children.Add(new SearchBox { Style = Styles.Search, Placement = FixedSize.Width(Sizes.Column), Align = Align.Right }.As(out _search));
            Children.Add(new HStack
            {
                Base = { Spacing = Gaps.Items },
                Placement = Flex.Grow,
                Align = Align.FillWidth,
                Children =
                {
                    new ExpressionShelf().As(out _calculations),
                    new ExpressionShelf().As(out _conditions),
                    new ExpressionShelf().As(out _typed),
                    new ExpressionShelf().As(out _sources),
                    new HStack
                    {
                        Style = Styles.ExpressionBin,
                        Align = Align.FillHeight,
                        Children =
                        {
                            // The bin drawn faint behind its words, which say what a drop there does.
                            new ZStack
                            {
                                Placement = Flex.Grow,
                                Align = Align.FillHeight,
                                Children =
                                {
                                    new Glyph { Style = Styles.ExpressionBinMark, Symbol = Symbols.Delete },
                                    new Label { Style = Styles.Detail, Align = Align.Center }.As(out _binWords)
                                }
                            }
                        }
                    }.As(out _bin)
                }
            });
        }
    }
}
