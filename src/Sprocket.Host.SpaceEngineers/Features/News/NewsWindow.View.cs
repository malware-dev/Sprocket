using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Lumel;
using Lumel.Controls;
using Lumel.Images;
using Lumel.Input;
using Lumel.Layout;
using Lumel.Text;
using Lumel.Viewing;
using Lumel.Windows;

namespace Sprocket.Host.SpaceEngineers.Features.News
{
    public partial class NewsWindow
    {
        RichText _title;
        Glyph _close;
        RichText _body;
        CheckBox _quiet;
        Button _closeButton;

        /// <summary>The bar it is moved by, holding its title and the close cross, over the news, with the box that keeps it from opening by itself at its foot.</summary>
        void CreateView()
        {
            Style = Styles.GuideWindow;
            Placement = FixedSize.Size(Wide, High);

            Content = new VStack
            {
                Children =
                {
                    new TitleBar
                    {
                        Window = this,
                        Content = new HStack
                        {
                            Base = { Spacing = Gaps.Parts, Background = Palette.Chrome, FollowsUserBackgroundOpacity = true, Padding = new Thickness(12f, 8f) },
                            Children =
                            {
                                new RichText { Style = Styles.Tip, Placement = Flex.Grow }.As(out _title),
                                new Glyph { Symbol = Symbols.Close, Style = Styles.Icon, Placement = FixedSize.Size(32f, 32f), Command = new RelayCommand(Close) }.As(out _close)
                            }
                        }
                    },
                    new Separator(),
                    new ScrollView
                    {
                        Style = Styles.ScrollView,
                        Placement = Flex.Grow,
                        Content = new RichText { Style = Styles.Reading }.As(out _body)
                    },
                    new Separator(),
                    new HStack
                    {
                        Base = { Spacing = Gaps.Parts, Background = Palette.Chrome, FollowsUserBackgroundOpacity = true, Padding = new Thickness(12f, 8f) },
                        Children =
                        {
                            new CheckBox { Style = Styles.NamedPickBox, Focusable = true, Placement = Flex.Grow, Align = Align.Center }.As(out _quiet),
                            new Button { Style = Styles.Primary, Command = new RelayCommand(Close) }.As(out _closeButton)
                        }
                    }
                }
            };
        }
    }
}
