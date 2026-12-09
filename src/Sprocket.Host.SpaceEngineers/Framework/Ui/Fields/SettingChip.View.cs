using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Lumel;
using Lumel.Text;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Fields
{
    public partial class SettingChip
    {
        MarkedName _name;
        Label _default;

        /// <summary>Makes the setting's mark and name, and its default beside them, framed as the value it stands for.</summary>
        void CreateView()
        {
            Base.Spacing = Gaps.Within;
            Base.Border = Palette.Link;
            Base.Padding = new Thickness(8f, 4f, 8f, 4f);
            Children.Add(new MarkedName { Style = Styles.SettingName, Base = { Spacing = Gaps.Within }, Mark = Symbols.Setting }.As(out _name));
            Children.Add(new Label { Style = Styles.ValueLabel, IsVisible = false }.As(out _default));
        }
    }
}
