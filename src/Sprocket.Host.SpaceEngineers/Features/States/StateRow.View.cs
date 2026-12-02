using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Lumel;
using Lumel.Controls;
using Lumel.Images;
using Lumel.Layout;
using Lumel.Text;

namespace Sprocket.Host.SpaceEngineers.Features.States
{
    partial class StateRow
    {
        DragHandle _grip;
        SlotChip _name;
        SlotChip _holds;
        Label _startsLead;
        SlotChip _start;
        Label _nowLead;
        SlotChip _now;
        Glyph _remove;

        /// <summary>Makes the grip, the name, what it holds, the value it starts at, what it holds now, and the bin.</summary>
        void CreateView()
        {
            Base.Spacing = Gaps.Parts;

            Children.Add(new DragHandle { Placement = FixedSize.Size(24f, 24f) }.As(out _grip));
            // One sentence: the state's name and what it holds, the value it starts as, and what it holds now.
            Children.Add(new HStack
            {
                Base = { Spacing = Gaps.Parts },
                Placement = Flex.Grow,
                Children =
                {
                    new HStack
                    {
                        
                        Children =
                        {
                            new Glyph { Style = Styles.Waits, Symbol = Symbols.State, Align = Align.Center },
                            new SlotChip { Style = Styles.PlateChip }.As(out _name)
                        }
                    },
                    new SlotChip { Style = Styles.SlotName, Trims = true }.As(out _holds),
                    new Label { Style = Styles.Aside }.As(out _startsLead),
                    new SlotChip { Style = Styles.SlotName, Trims = true }.As(out _start),
                    new Label { Style = Styles.Aside }.As(out _nowLead),
                    new SlotChip { Style = Styles.SlotName, Trims = true }.As(out _now)
                }
            });
            Children.Add(new Glyph { Symbol = Symbols.Delete, Style = Styles.Bin, Placement = FixedSize.Size(32f, 32f) }.As(out _remove));
        }
    }
}
