using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Lumel;
using Lumel.Images;
using Lumel.Layout;
using Lumel.Text;

namespace Sprocket.Host.SpaceEngineers.Features.Expressions
{
    public partial class ExpressionTray
    {
        Label _calculations;
        VStack _calculationGroups;
        Label _conditionsHeading;
        Flow _conditions;
        Label _typedHeading;
        Flow _typed;
        Label _values;
        Flow _sources;
        HStack _bin;
        Label _binWords;

        /// <summary>Makes the tray left to right: the calculations, the comparisons and what joins flags, the fixed values, the kinds of value, and the bin.</summary>
        void CreateView()
        {
            Base.Spacing = Gaps.Items;
            Align = Align.FillWidth;
            Children.Add(Shelf(out _calculations, new VStack { Base = { Spacing = Gaps.Parts }, Align = Align.FillWidth }.As(out _calculationGroups)));
            Children.Add(Shelf(out _conditionsHeading, out _conditions));
            Children.Add(Shelf(out _typedHeading, out _typed));
            Children.Add(Shelf(out _values, out _sources));
            Children.Add(new HStack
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
            }.As(out _bin));
        }

        // A shelf: its heading over the pieces it holds, in a flow, sharing the tray's width with the others.
        static VStack Shelf(out Label heading, out Flow pieces)
        {
            return Shelf(out heading, Pieces().As(out pieces));
        }

        // A shelf: its heading over what holds its pieces, sharing the tray's width with the others.
        static VStack Shelf(out Label heading, Element holding)
        {
            return new VStack
            {
                Style = Styles.ExpressionShelf,
                Placement = Flex.Grow,
                Align = Align.FillHeight,
                Children =
                {
                    new Label { Style = Styles.Detail }.As(out heading),
                    holding
                }
            };
        }

        // A flow of pieces, wrapping onto as many lines as they need.
        static Flow Pieces() => new Flow { Base = { Spacing = Gaps.Parts, LineSpacing = Gaps.Parts }, Align = Align.FillWidth };
    }
}
