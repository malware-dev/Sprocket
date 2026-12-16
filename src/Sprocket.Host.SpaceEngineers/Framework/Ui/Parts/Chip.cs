using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Shell;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Tips;
using System.Collections.Generic;
using Lumel;
using Lumel.Controls;
using Lumel.Images;
using Lumel.Layout;
using Lumel.Styling;
using Lumel.Text;
using VRageMath;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>
    /// What a person presses to open, edit or choose something: a part of a sentence, or a name, holding what it says in pieces
    /// with their icons and marks; where a name can be given in place, its words with a pencil, which a press turns into a box.
    /// </summary>
    /// <remarks>Its looks dress the pieces' words, which the button takes as its own.</remarks>
    public class Chip : SplitButton, IRenamedInPlace
    {
        readonly SlotPieces _pieces;
        TextBox _box;
        InPlaceRename _rename;
        IStyle<TextBox> _boxStyle = Styles.PlateBox;
        string _about;

        /// <summary>An empty part, pressable where it is given a command, its pieces in a line across.</summary>
        public Chip() : this(true)
        {
        }

        /// <summary>An empty part, pressable where it is given a command, its pieces in a line across where <paramref name="piecesAcross" /> is set and one under the other otherwise.</summary>
        public Chip(bool piecesAcross)
        {
            _pieces = new SlotPieces(piecesAcross);
            End.Content = new Glyph { Style = Styles.Source, Symbol = Symbols.Link };
            End.IsVisible = false;
            Content = _pieces;
            Style = Styles.Slot;
        }

        /// <summary>How this looks.</summary>
        public new IStyle<Chip> Style
        {
            get { return (IStyle<Chip>)StyleSet; }
            set { SetStyle(value); }
        }

        /// <summary>What it says, in pieces: one element each for a block, a member and the words around them.</summary>
        public SlotPieces Pieces => _pieces;

        /// <summary>How far apart its pieces stand.</summary>
        public float Spacing
        {
            get { return _pieces.Spacing; }
            set { _pieces.Base.Spacing = value; }
        }

        /// <summary>The texts what the members it says have to say are in.</summary>
        public Texts Texts
        {
            get { return _pieces.Texts; }
            set { _pieces.Texts = value; }
        }

        /// <summary>The color of the outline around the marks of the members it says, transparent for none: tied to the wait or step under the pointer.</summary>
        public Color Glow
        {
            get { return _pieces.Glow; }
            set { _pieces.Glow = value; }
        }

        /// <summary>Whether the marks of the members it says are as quiet as the words of a paused step.</summary>
        public bool Paused
        {
            set { _pieces.Paused = value; }
        }

        /// <summary>Whether nothing fills the part yet, so it reads as an invitation.</summary>
        public bool IsEmpty
        {
            get { return Is(LookStates.Empty); }
            set { Set(LookStates.Empty, value); }
        }

        /// <summary>Whether words wider than the room given are cut short with an ellipsis, rather than standing past its edge.</summary>
        public bool Trims
        {
            get { return _pieces.Trims; }
            set { _pieces.Trims = value; }
        }

        /// <summary>What it says, its pieces joined as they read.</summary>
        public new string Text => _pieces.Text;

        /// <summary>Says <paramref name="words" />, and nothing else.</summary>
        public void Say(string words)
        {
            _pieces.Say(words);
        }

        /// <summary>Says <paramref name="pieces" />, in order.</summary>
        public void Say(IList<Mention> pieces)
        {
            _pieces.Say(pieces, null);
        }

        /// <summary>Says <paramref name="name" />, a name standing alone with no mark, and takes it as the name it is found and pressed by.</summary>
        public void SayName(string name)
        {
            _pieces.Say(name);
            AutomationId = name;
        }

        /// <summary>Shows <paramref name="part" /> as <paramref name="pieces" />, pressed by the part's own command.</summary>
        /// <remarks>A part standing for a color shows the color in place of its words.</remarks>
        public void Show(SentenceSlot part, IList<Mention> pieces)
        {
            _pieces.Say(pieces, part.Sample);
            IsEmpty = part.IsEmpty;
            Command = part.Opens;
            End.Command = part.Sources;
        }

        /// <summary>Whether the name it says can be given here, which shows the pencil after it.</summary>
        public bool CanRename
        {
            get { return _rename != null && _rename.CanRename; }
            set
            {
                if (!value && _rename == null)
                    return;

                Plate();
                _rename.CanRename = value;
            }
        }

        /// <summary>The style of the box the name is typed in, where it is other than the box a name in a row is typed in.</summary>
        public IStyle<TextBox> WordsBox
        {
            set
            {
                _boxStyle = value;
                if (_box != null)
                    _box.Style = value;
            }
        }

        /// <summary>What it is and what pressing it does, said where the pointer rests on it while no name is being typed in it, in markdown-lite; null for nothing.</summary>
        public string About
        {
            get { return _about; }
            set
            {
                _about = value;
                if (_rename != null)
                    _rename.About = value;
                else
                    Tip = CodexTip.For(Tip, value, true);
            }
        }

        /// <inheritdoc />
        public TextBox Box
        {
            get
            {
                Plate();
                return _box;
            }
        }

        /// <inheritdoc />
        public bool IsRenaming => _rename != null && _rename.IsRenaming;

        /// <inheritdoc />
        public void Begin(string name)
        {
            Plate();
            _rename.Begin(name);
        }

        /// <inheritdoc />
        void IRenamedInPlace.End()
        {
            _rename?.End();
        }

        /// <inheritdoc />
        public void Refuse(string why)
        {
            Plate();
            _rename.Refuse(why);
        }

        /// <summary>
        /// Shows the link at its end, which asks where <paramref name="part" /> takes its value from, where <paramref name="editable" />
        /// and the part has a link, explained by <paramref name="about" /> as the mark beside a value in a panel is.
        /// </summary>
        public void ShowSource(SentenceSlot part, bool editable, string about)
        {
            End.IsVisible = editable && part.Sources != null;
            End.Tip = EssentialTip.For(End.Tip, about);
        }

        /// <inheritdoc />
        public override State States => Command == null || !IsEnabled ? base.States | LookStates.Still : base.States;

        /// <inheritdoc />
        protected override bool Fits(IStyle style)
        {
            return style is IStyle<Chip>;
        }

        /// <inheritdoc />
        protected override ElementLook NewLook()
        {
            return new ChipLook();
        }

        /// <inheritdoc />
        protected override void Apply(ElementLook look)
        {
            base.Apply(look);
            _pieces.Dress(Font, FontSize, Color, ((ChipLook)look).WordsPadding);
            _rename?.SizePen(FontSize);
        }

        /// <summary>Makes the box the name is typed in and the pencil, after the words, where they are not made yet.</summary>
        // Made only for a name renamed in place, so a part of a sentence holds nothing it never uses.
        void Plate()
        {
            if (_box != null)
                return;

            Glyph pen;
            Content = null;
            Content = new HStack
            {
                Children =
                {
                    _pieces,
                    new TextBox { Style = _boxStyle, IsVisible = false, MaxLength = NamePlate.NameLongest }.As(out _box),
                    new Glyph { Symbol = Symbols.Pencil, Style = Styles.Pen, IsVisible = false, Align = Align.Center }.As(out pen)
                }
            };
            _rename = new InPlaceRename(this, _pieces, _box, pen) { About = _about };
            _rename.SizePen(FontSize);
        }
    }
}
