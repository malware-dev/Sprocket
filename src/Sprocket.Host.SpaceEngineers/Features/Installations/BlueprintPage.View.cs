using Sprocket.Host.SpaceEngineers.Features.Slots;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Shell;
using Lumel;
using Lumel.Controls;
using Lumel.Layout;
using Lumel.Text;

namespace Sprocket.Host.SpaceEngineers.Features.Installations
{
    public sealed partial class BlueprintPage
    {
        RichText _description;
        HStack _troubled;
        RichText _trouble;
        Button _openTrouble;
        Separator _rule;
        RichText _partsHeading;
        Label _needs;
        RichText _locked;
        PartList _partList;

        /// <summary>What the blueprint's author wrote about it, then the slots with how many still need filling in.</summary>
        protected override Element CreateView()
        {
            return new VStack
            {
                Base = { Spacing = Gaps.Items },
                Children =
                {
                    new RichText { Style = Styles.Description, IsVisible = false }.As(out _description),

                    new HStack
                    {
                        Base = { Spacing = Gaps.Parts },
                        IsVisible = false,
                        Children =
                        {
                            new RichText { Style = Styles.ProblemRemarkLine, Placement = Flex.Grow }.As(out _trouble),
                            new Button { Style = Styles.Button }.As(out _openTrouble)
                        }
                    }.As(out _troubled),

                    new Separator().As(out _rule),
                    new Section
                    {
                        Children =
                        {
                            new HStack
                            {
                                Base = { Spacing = Gaps.Parts },
                                Children =
                                {
                                    new RichText { Style = Styles.H1Term }.As(out _partsHeading),
                                    new Label { Style = Styles.Needs, IsVisible = false }.As(out _needs)
                                }
                            },
                            new RichText { Style = Styles.AsideRemark, IsVisible = false }.As(out _locked),
                            new PartList { Base = { Spacing = Gaps.Items } }.As(out _partList)
                        }
                    }
                }
            };
        }
    }
}
