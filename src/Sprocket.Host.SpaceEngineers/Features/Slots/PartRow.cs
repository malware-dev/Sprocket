using Sprocket.Host.SpaceEngineers.Framework.Game.Grids;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Running;
using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Arranging;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Shell;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Tips;
using System.Collections.Generic;
using Lumel;
using Lumel.Controls;
using Lumel.Drawing;
using Lumel.Input;
using Lumel.Layout;
using VRageMath;

namespace Sprocket.Host.SpaceEngineers.Features.Slots
{
    /// <summary>One slot of a blueprint: its name, what it says about itself, the blocks one installation fills it with, and what is still to do about it.</summary>
    public partial class PartRow : HStack, IReorderable, IDragged, IStandsIn
    {
        readonly List<Mention> _pieces = new List<Mention>();
        readonly List<Mention> _signalPieces = new List<Mention>();
        readonly List<Mention> _named = new List<Mention>();
        readonly HashSet<string> _said = new HashSet<string>();
        readonly Texts _texts;
        string _id = "";
        string _short = "";
        string _mark = "";

        float _wide = PartList.Widest;
        bool _plain;
        string _opensAbout;
        string _fillsAbout;
        NoticeLevel _level = NoticeLevel.Problem;

        /// <summary>A slot saying nothing yet, its words in <paramref name="texts" />.</summary>
        public PartRow(Texts texts)
        {
            _texts = texts;
            Blocks = new List<long>();
            Signals = new List<EntityEvent>();
            CreateView();
            StyleName();
        }

        /// <summary>What the slot is called.</summary>
        public string Name
        {
            get { return _id; }
            set
            {
                _id = value ?? "";
                Label();
            }
        }

        /// <summary>The few words a signal slot's buttons and toolbar slots show, said after its name in brackets; empty for none.</summary>
        public string Short
        {
            get { return _short; }
            set
            {
                _short = value ?? "";
                Label();
            }
        }

        /// <summary>The button holding the slot's mark and name.</summary>
        public SlotChip NameButton => _name;

        /// <summary>The part holding what fills the slot, or the value of a setting.</summary>
        public SlotChip ValueChip => _blocks;

        /// <summary>The mark of what kind of slot it is: the block, or the signal.</summary>
        public string Mark
        {
            get { return _mark; }
            set
            {
                _mark = value ?? "";
                Label();
            }
        }

        /// <summary>What the author wrote about the slot beyond its name, as markup read into rich text, or empty.</summary>
        public string Described
        {
            get { return _about.Markdown ?? ""; }
            set
            {
                var said = value ?? "";
                _about.Markdown = said;
                _aboutRoom.IsVisible = said.Length != 0;
            }
        }

        /// <summary>What pressing the slot's name does, which is opening it to be named and described, or null where it cannot be.</summary>
        /// <remarks>Drawn as a button while it opens something, and as the name alone where it does not.</remarks>
        public ICommand Opens
        {
            get { return _name.Command; }
            set
            {
                _name.Command = value;
                StyleName();
            }
        }

        /// <summary>Whether the slot's name is never pressed where it is shown, and stands as words alone rather than in a box.</summary>
        public bool Plain
        {
            set
            {
                _plain = value;
                StyleName();
            }
        }

        /// <summary>What pressing the slot's name does, said where the pointer rests on it; null for nothing.</summary>
        public string OpensAbout
        {
            get { return _opensAbout; }
            set
            {
                _opensAbout = value;
                _name.Tip = CodexTip.For(_name.Tip, value, true);
            }
        }

        /// <summary>What is wrong with the slot's block, or worth a word, said beside it, or null where nothing is.</summary>
        public string Problem
        {
            get { return string.IsNullOrEmpty(_problem.Markdown) ? null : _problem.Markdown; }
            set
            {
                _problem.Markdown = value ?? "";
                _problem.IsVisible = value != null;
            }
        }

        /// <summary>Offers to take the blocks only their names found as the slot's own, by <paramref name="command" />, or nothing where that is null.</summary>
        public void Accepts(ICommand command)
        {
            _accept.IsVisible = command != null;
            _accept.Command = command;
            if (command == null)
                return;

            _accept.Text = _texts.SlotUseBlock;
            _accept.Tip = CodexTip.For(_accept.Tip, _texts.Codex.SlotUseBlockAbout, true);
        }

        /// <summary>How much <see cref="Problem" /> matters: a problem, a warning or a note.</summary>
        public NoticeLevel Level
        {
            get { return _level; }
            set
            {
                _level = value;
                _problem.Style = RemarkLook.Line(value, Styles.Remark);
            }
        }

        /// <summary>Whether the row shows its bin at its end.</summary>
        public bool Removable
        {
            get { return _remove.IsVisible; }
            set { _remove.IsVisible = value; }
        }

        /// <summary>What pressing the bin does, which is taking the slot out, or null where it cannot be pressed now.</summary>
        public ICommand Removes
        {
            get { return _remove.Command; }
            set
            {
                _remove.Command = value;
                _remove.IsEnabled = value != null;
            }
        }

        /// <summary>What pressing the bin does, or why it cannot be pressed, said where the pointer rests on it.</summary>
        public string RemovesAbout
        {
            set { _remove.Tip = EssentialTip.For(_remove.Tip, value); }
        }

        /// <summary>What other installations still have to do about the slot, as Markdown, said under its blocks, or null where nothing.</summary>
        public string Marks
        {
            get { return string.IsNullOrEmpty(_marks.Markdown) ? null : _marks.Markdown; }
            set
            {
                _marks.Markdown = value ?? "";
                _marks.IsVisible = value != null;
            }
        }

        /// <summary>How wide the slot's name and description stand, which the list it is in decides.</summary>
        public float Column
        {
            get { return _wide; }
            set
            {
                if (_wide == value)
                    return;

                _wide = value;
                _column.Placement = FixedSize.Width(value);
            }
        }

        /// <summary>Whether the slot stands under a category, in from its name; its blocks stay in line with every other slot's.</summary>
        public bool Indented
        {
            get { return _indented; }
            set
            {
                _indented = value;
                _column.Base.Padding = new Thickness(value ? Sizes.Indent : 0f, 0f, 0f, 0f);
            }
        }

        bool _indented;

        /// <summary>None: it sets its name in itself, keeping its blocks in line with every other slot's.</summary>
        public bool SetsInWhole => false;

        /// <summary>Whether its place can be changed at all: where it can, it shows a grip.</summary>
        public bool Arranged
        {
            set
            {
                _grip.IsVisible = value;

                // The grip's width and the gap after it, so the description starts under the slot's name. Held by the
                // description's holder, since the description's style sets its own padding.
                _aboutRoom.Base.Padding = new Thickness(value ? Sizes.Indent : 0f, 0f, 0f, 0f);
            }
        }

        /// <summary>Lets the grip be taken where <paramref name="can" />, dimmed where not, saying <paramref name="about" /> where the pointer rests on it.</summary>
        public void Grips(bool can, string about)
        {
            _grip.CanDrag = can;
            _grip.Base.Color = can ? Palette.Faint : Palette.Dim;
            _grip.Tip = EssentialTip.For(_grip.Tip, about);
        }

        /// <inheritdoc />
        public DragHandle DragHandle => _grip;

        /// <inheritdoc />
        public bool IsDragging { get; private set; }

        /// <inheritdoc />
        bool IDragged.IsDragging
        {
            set
            {
                IsDragging = value;
                RemarkLook.Ground(this, NoticeLevel.Info, value ? Palette.SlotFill : Palette.None);
            }
        }

        /// <summary>None: a slot goes alone.</summary>
        public int DraggedWithCount => 0;

        /// <summary>The blocks the installation fills the slot with, by entity id; none where it is empty.</summary>
        public List<long> Blocks { get; }

        /// <summary>For a signal slot, the signals its blocks send that answer it, such as "button 2 is pressed"; none for any other slot.</summary>
        public List<EntityEvent> Signals { get; }

        /// <summary>Why the blocks cannot be changed, said over them while <see cref="Fills" /> is null; empty for nothing to say.</summary>
        /// <remarks>Set before <see cref="Fills" />, which says it.</remarks>
        public string FillsLocked { get; set; } = "";

        /// <summary>What pressing the blocks says where the pointer rests on them, in place of the slot's own words; null for those.</summary>
        /// <remarks>Set before <see cref="Fills" />, which says it.</remarks>
        public string FillsAbout
        {
            set { _fillsAbout = value; }
        }

        /// <summary>What pressing the blocks does, which is choosing others, or null where they cannot be changed.</summary>
        public ICommand Fills
        {
            get { return _blocks.Command; }
            set
            {
                _blocks.Command = value;
                _signals.Command = value;
                var about = value != null ? _fillsAbout ?? _texts.Codex.PartFillsAbout : FillsLocked;
                _blocks.Tip = CodexTip.For(_blocks.Tip, about, true);
                _signals.Tip = CodexTip.For(_signals.Tip, about, true);
            }
        }

        /// <summary>Styles the name as a button where it opens the slot, as words alone where it never does, and as a quiet box otherwise.</summary>
        void StyleName()
        {
            _name.Style = _plain && _name.Command == null ? Styles.SlotNamePlain : Styles.SlotName;
            _name.Set(LookStates.Still, _name.Command == null);
        }

        /// <summary>Says the slot's name, and its short name after it in brackets where it has one.</summary>
        void Label()
        {
            var words = _short.Length == 0 ? _id : $"{_id} ({_short})";
            _named.Clear();
            _named.Add(Mention.Name(words, _mark));
            _name.Say(_named);
            _name.AutomationId = words;
        }

        /// <summary>How wide the slot's name and description would stand in <paramref name="available" />.</summary>
        public float Asks(IGraphics g, Vector2 available)
        {
            _column.Measure(g, available);
            return _column.DesiredSize.X;
        }

        /// <summary>
        /// Takes as its blocks the ones <paramref name="filled" /> names that <paramref name="bindings" /> finds, and for a signal
        /// slot the signals <paramref name="at" /> says each sends; answers the first name whose block is gone, or null.
        /// </summary>
        public string Take(Bindings bindings, IList<string> filled, IList<ToolbarSlot> at)
        {
            Blocks.Clear();
            Signals.Clear();

            string gone = null;
            for (var i = 0; filled != null && i < filled.Count; i++)
            {
                var block = bindings.Entity(filled[i]);
                if (block == null)
                {
                    if (gone == null)
                        gone = filled[i];

                    continue;
                }

                Blocks.Add(block.Id);
                var answers = at != null && i < at.Count ? block.Kind.Signal(at[i]) : null;
                if (answers != null)
                    Signals.Add(answers);
            }

            return gone;
        }

        /// <summary>Says <paramref name="words" /> in place of blocks, marked as a slot still to be filled where <paramref name="unfilled" /> is true.</summary>
        public void Say(string words, bool unfilled)
        {
            _pieces.Clear();
            _pieces.Add(new Mention(words, null));
            _blocks.Say(_pieces);
            _blocks.IsEmpty = unfilled;
            _signals.IsVisible = false;
        }

        /// <summary>Says the blocks one under the other, naming them as <paramref name="world" /> calls them, and for a signal slot beside them each signal they send, once.</summary>
        /// <remarks>Walks the blocks for their names, so it is for calling only when they change.</remarks>
        public void Show(GridWorld world)
        {
            _pieces.Clear();
            HeldBlocks.List(_texts, world, Blocks, Signals.Count == 0, _pieces);

            _blocks.Say(_pieces);
            _blocks.IsEmpty = Blocks.Count == 0;

            _signalPieces.Clear();
            _said.Clear();
            foreach (var signal in Signals)
            {
                var slot = new EventSlot(signal, null);
                if (!_said.Add(SentenceText.InTrigger(world, slot)))
                    continue;

                if (_signalPieces.Count > 0)
                    _signalPieces.Add(new Mention(", ", null));

                SentenceText.InTrigger(world, slot, _signalPieces);
            }

            _signals.Say(_signalPieces);
            _signals.IsVisible = Signals.Count != 0;
        }
    }
}
