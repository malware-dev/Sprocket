using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Lumel;
using Lumel.Images;
using Lumel.Layout;
using Lumel.Styling;
using Lumel.Text;
using VRage.Game;
using VRageMath;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>
    /// Something named, as it is shown wherever it is named: the mark of its kind, then its words; or, among the other words
    /// of a sentence, a name a player gave on a pill with its mark inside.
    /// </summary>
    public class MarkedName : HStack, ITextual
    {
        readonly Glyph _mark;
        readonly Label _name;
        RichText _pill;
        string _font = MyFontEnum.White;
        float _fontSize = TextLook.NeutralFontSize;
        Color _color = Color.White;

        /// <summary>A name with no words and no mark yet.</summary>
        public MarkedName()
        {
            Base.Spacing = Gaps.Parts;
            Children.Add(new Glyph { Style = Styles.Waits, IsVisible = false, Base = { HaloSize = 20f * Sizes.Halo } }.As(out _mark));
            Children.Add(new Label().As(out _name));
        }

        /// <summary>What the thing is called.</summary>
        public string Name
        {
            get { return _name.Text; }
            set
            {
                _name.Text = value;
                Fill();
            }
        }

        /// <summary>The mark of what kind of thing it is, one of <see cref="Symbols" />, or empty for none.</summary>
        public string Mark
        {
            get { return _mark.Symbol ?? ""; }
            set
            {
                _mark.Symbol = value;
                _mark.Halo = string.IsNullOrEmpty(value) ? null : Symbols.OutlineOf(value);
                Fill();
            }
        }

        /// <summary>Whether it stands among the other words of a sentence, so it is a name a player gave drawn on a pill with its mark inside.</summary>
        public bool Pill
        {
            get { return _pill != null && _pill.IsVisible; }
            set
            {
                if (Pill == value)
                    return;

                if (value && _pill == null)
                {
                    Children.Add(new RichText { Style = Styles.ChipName, TextWrapping = TextWrapping.NoWrap }.As(out _pill));
                    Dress(_pill.Base);
                }

                _pill.IsVisible = value;
                Fill();
            }
        }

        /// <summary>The color of the outline around its mark, transparent for none: tied to the wait or step under the pointer.</summary>
        public Color Glow
        {
            set { _mark.Base.HaloTint = value; }
        }

        /// <summary>Whether its mark is as quiet as the words of a paused step.</summary>
        public bool Paused
        {
            set { _mark.Set(LookStates.Paused, value); }
        }

        /// <summary>What the thing says while the pointer rests on it, words and mark alike, or null for nothing.</summary>
        public string About
        {
            set { Tip = CodexTip.For(Tip, value, true); }
        }

        /// <summary>Whether the words take all the room given and run onto further lines where they are wider.</summary>
        public bool Wraps
        {
            get { return _name.TextWrapping == TextWrapping.Wrap; }
            set
            {
                _name.TextWrapping = value ? TextWrapping.Wrap : TextWrapping.NoWrap;
                _name.Placement = value ? Flex.Grow : null;
            }
        }

        /// <summary>Draws the words in <paramref name="font" />, <paramref name="fontSize" /> and <paramref name="color" />, touching only what differs.</summary>
        public void Dress(string font, float fontSize, Color color)
        {
            var look = Base;
            if (look.Font != font)
                look.Font = font;

            if (look.FontSize != fontSize)
                look.FontSize = fontSize;

            if (look.Color != color)
                look.Color = color;
        }

        /// <inheritdoc />
        public string Font => _name.Font;

        /// <inheritdoc />
        public float FontSize => _name.FontSize;

        /// <inheritdoc />
        public Color Color => _name.Color;

        /// <summary>How this looks.</summary>
        public new IStyle<MarkedName> Style
        {
            get { return (IStyle<MarkedName>)StyleSet; }
            set { SetStyle(value); }
        }

        /// <summary>This name's own look whatever state it is in, laid over its style's.</summary>
        public new MarkedNameLook Base => (MarkedNameLook)base.Base;

        /// <inheritdoc />
        protected override bool Fits(IStyle style)
        {
            return style is IStyle<MarkedName>;
        }

        /// <inheritdoc />
        protected override ElementLook NewLook()
        {
            return new MarkedNameLook();
        }

        /// <inheritdoc />
        protected override void Apply(ElementLook look)
        {
            base.Apply(look);

            var text = (MarkedNameLook)look;
            _font = text.Font ?? MyFontEnum.White;
            _fontSize = text.FontSize ?? TextLook.NeutralFontSize;
            _color = text.Color ?? Color.White;
            _name.Base.Wear(_font, _fontSize, _color);
            if (_mark.Base.Tint != text.MarkTint)
                _mark.Base.Tint = text.MarkTint;

            if (_pill != null)
                Dress(_pill.Base);
        }

        /// <summary>Shows the mark and the words, or the pill holding both where it stands among other words.</summary>
        void Fill()
        {
            var pill = Pill;
            _mark.IsVisible = !pill && !string.IsNullOrEmpty(_mark.Symbol);
            _name.IsVisible = !pill;
            if (pill)
                _pill.Markdown = NamedText.Under(_mark.Symbol, _name.Text);
        }

        /// <summary>Sets the face, size and color of the words on <paramref name="look" />, the pill's look, touching only what differs.</summary>
        // A look's change lays its text out again.
        void Dress(RichTextLook look)
        {
            if (look.Font != _font)
                look.Font = _font;

            if (look.FontSize != _fontSize)
                look.FontSize = _fontSize;

            if (look.Color != _color)
                look.Color = _color;
        }
    }
}
