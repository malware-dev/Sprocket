using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using System.Collections.Generic;
using Lumel;
using Lumel.Controls;
using Lumel.Layout;
using Lumel.Styling;
using Lumel.Text;
using VRage.Game;
using VRageMath;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>What a part of a sentence says, in pieces: each block it names with its icon, a member with its marks, and the words around them.</summary>
    public class SlotPieces : Stack, ITextual
    {
        /// <summary>How wide a color shown in place of the words is: a short word's width.</summary>
        const float SampleWide = 44f;

        readonly List<Mention> _said = new List<Mention>();
        readonly bool _across;

        Color _glow;
        Texts _texts;
        string _font = MyFontEnum.White;
        float _fontSize = TextLook.NeutralFontSize;
        Color _color = Color.White;
        Thickness? _wordsPadding;
        bool _trims;

        /// <summary>Nothing said yet, its pieces in a line across where <paramref name="piecesAcross" /> is set and one under the other otherwise, words standing at the right.</summary>
        public SlotPieces(bool piecesAcross) : base(piecesAcross)
        {
            _across = piecesAcross;
        }

        /// <summary>The texts what the members it says have to say are in.</summary>
        public Texts Texts
        {
            get { return _texts; }
            set
            {
                if (_texts == value)
                    return;

                _texts = value;
                for (var i = 0; i < Children.Count && i < _said.Count; i++)
                {
                    var member = Children[i] as MarkedName;
                    if (member != null && _said[i].IsMember)
                        member.About = Noted(_said[i].Mark);
                }
            }
        }

        /// <summary>The color of the outline around the marks of the members it says, transparent for none: tied to the wait or step under the pointer.</summary>
        public Color Glow
        {
            get { return _glow; }
            set
            {
                if (_glow == value)
                    return;

                _glow = value;
                for (var i = 0; i < Children.Count && i < _said.Count; i++)
                {
                    var member = Children[i] as MarkedName;
                    if (member != null && _said[i].IsMember)
                        member.Glow = value;
                }
            }
        }

        /// <summary>Whether the marks of the members and names it says are as quiet as the words of a paused step.</summary>
        public bool Paused
        {
            set
            {
                foreach (var child in Children)
                {
                    var member = child as MarkedName;
                    if (member != null)
                        member.Paused = value;
                }
            }
        }

        /// <summary>What it says, its pieces joined as they read.</summary>
        public string Text
        {
            get
            {
                var said = "";
                foreach (var mention in _said)
                    said += mention.Text;

                return said;
            }
        }

        /// <inheritdoc />
        public string Font => _font;

        /// <inheritdoc />
        public float FontSize => _fontSize;

        /// <inheritdoc />
        public Color Color => _color;

        /// <summary>Whether words wider than the room given are cut short with an ellipsis, rather than standing past its edge.</summary>
        public bool Trims
        {
            get { return _trims; }
            set
            {
                if (_trims == value)
                    return;

                _trims = value;
                Dress();
            }
        }

        /// <summary>
        /// Draws every piece's words in <paramref name="font" />, <paramref name="fontSize" /> and <paramref name="color" />, with
        /// <paramref name="wordsPadding" /> around the plain words, or none for null.
        /// </summary>
        public void Dress(string font, float fontSize, Color color, Thickness? wordsPadding)
        {
            if (_font == font && _fontSize == fontSize && _color == color && _wordsPadding == wordsPadding)
                return;

            _font = font;
            _fontSize = fontSize;
            _color = color;
            _wordsPadding = wordsPadding;
            Dress();
        }

        /// <summary>Says <paramref name="words" />, and nothing else.</summary>
        public void Say(string words)
        {
            _said.Clear();
            _said.Add(new Mention(words, null));
            Lay(null);
        }

        /// <summary>Says <paramref name="pieces" />, in order.</summary>
        public void Say(IList<Mention> pieces)
        {
            _said.Clear();
            for (var i = 0; i < pieces.Count; i++)
                _said.Add(pieces[i]);

            Lay(null);
        }

        /// <summary>Says <paramref name="pieces" />, in order, showing <paramref name="sample" /> in place of the words where it is a color and they are one piece.</summary>
        public void Say(IList<Mention> pieces, Color? sample)
        {
            _said.Clear();
            for (var i = 0; i < pieces.Count; i++)
                _said.Add(pieces[i]);

            Lay(sample);
        }

        void Lay(Color? sample)
        {
            // A piece keeps its element where the kind is unchanged, so new words over the same blocks allocate
            // nothing.
            for (var i = 0; i < _said.Count; i++)
            {
                var piece = _said[i];
                var sampled = _said.Count == 1 && sample.HasValue && piece.Icon == null && !piece.IsMember && !piece.IsName;

                if (i < Children.Count && !Says(Children[i], piece, sampled))
                    Children.Remove(Children[i]);

                if (i >= Children.Count || !Says(Children[i], piece, sampled))
                    Children.Insert(i, piece.Icon != null ? new BlockName() : piece.IsMember || piece.IsName ? new MarkedName() : sampled ? new Swatch { Style = Styles.ColorSample } : (Element)new Label());

                if (sampled)
                {
                    var swatch = (Swatch)Children[i];
                    swatch.Color = sample.Value;
                    continue;
                }

                if (piece.Icon != null)
                {
                    var named = (BlockName)Children[i];
                    named.Name = piece.Text;
                    named.Icon = piece.Icon;
                    continue;
                }

                if (piece.IsMember || piece.IsName)
                {
                    // A name a player gave wears the pill only among other words, and its mark neither glows nor explains
                    // itself as a member's does.
                    var marked = (MarkedName)Children[i];
                    marked.Name = piece.Text;
                    marked.Mark = piece.Mark;
                    marked.Pill = piece.IsName && _said.Count > 1;
                    marked.About = piece.IsName ? null : Noted(piece.Mark);
                    marked.Glow = piece.IsName ? Color.Transparent : _glow;
                    continue;
                }

                var words = (Label)Children[i];
                words.Text = piece.Text;
                words.Align = _across ? Align.Default : Align.Right;
            }

            while (Children.Count > _said.Count)
                Children.Remove(Children[Children.Count - 1]);

            Dress();
        }

        /// <summary>What a member under <paramref name="mark" /> says, in the texts given, or null before they are.</summary>
        string Noted(string mark)
        {
            return _texts == null ? null : MarkText.About(_texts, mark);
        }

        /// <summary>Whether <paramref name="child" /> is the element that says <paramref name="piece" />: a block's, a member's or a name's, a color where <paramref name="sampled" />, or words.</summary>
        static bool Says(Element child, Mention piece, bool sampled)
        {
            return piece.Icon != null ? child is BlockName : piece.IsMember || piece.IsName ? child is MarkedName : sampled ? child is Swatch : child is Label;
        }

        void Dress()
        {
            foreach (var child in Children)
            {
                // A color stands as tall as a line of the words would.
                var swatch = child as Swatch;
                if (swatch != null)
                    swatch.Placement = FixedSize.Size(SampleWide, _fontSize);

                var named = child as BlockName;
                if (named != null)
                    named.Dress(_font, _fontSize, _color);

                var marked = child as MarkedName;
                if (marked != null)
                    marked.Dress(_font, _fontSize, _color);

                var words = child as Label;
                if (words == null)
                    continue;

                words.Base.Wear(_font, _fontSize, _color);
                words.TextWrapping = _trims ? TextWrapping.Trim : TextWrapping.NoWrap;
                if (words.Base.Padding != _wordsPadding)
                    words.Base.Padding = _wordsPadding;
            }
        }
    }
}
