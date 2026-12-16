using Sprocket.Host.SpaceEngineers.Framework.Game.Grids;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Shell;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Tips;
using System.Collections.Generic;
using System.Globalization;
using Lumel;
using Lumel.Controls;
using Lumel.Drawing;
using Lumel.Input;
using Lumel.Layout;
using Lumel.Text;
using VRageMath;

namespace Sprocket.Host.SpaceEngineers.Features.Sequences
{
    /// <summary>One step of a sequence as the line it reads as: its number, a lead-in, then the parts that complete it.</summary>
    public partial class StepRow : HStack, IReorderable, IDragged
    {
        const float SpineIn = 6f;

        // Half the room the step list leaves between its rows, so the lines of two rows meet.
        const float Reach = Gaps.Items / 2f;

        // How far left of the sentence the spine joining lit lines runs, and so how far it turns in.
        const float JoinOut = 10f;

        readonly List<Label> _joins = new List<Label>();
        readonly List<Chip> _chips = new List<Chip>();
        readonly List<SentenceSlot> _shown = new List<SentenceSlot>();
        readonly List<Mention> _pieces = new List<Mention>();
        readonly List<PlusMenu> _adders = new List<PlusMenu>();

        int _numbered;
        StepKind _led = (StepKind)(-1);
        string _ledTerm;

        /// <summary>An empty row, filled in by setting what it shows and calling <see cref="Show" />.</summary>
        public StepRow()
        {
            Slots = new List<SentenceSlot>();
            Adds = new List<AddOption>();
            CreateView();
        }

        /// <summary>Where the step stands in the sequence, counted from one; nothing is shown for none.</summary>
        public int Number { get; set; }

        /// <summary>How many ifs it stands inside, which is how far its sentence is indented.</summary>
        public int Depth { get; set; }

        /// <summary>How many rows after it are carried with it: the rest of the if, for the row that opens one.</summary>
        public int DraggedWithCount { get; set; }

        /// <summary>The pluses it offers after its sentence to add to the sequence with.</summary>
        public List<AddOption> Adds { get; }

        /// <summary>What sort of step it is, which is what its line opens with.</summary>
        public StepKind Kind { get; set; }

        /// <summary>The codex page the words its line opens with are the term of, shown in the term's look with that page as their tip; null for plain words.</summary>
        public string LeadTerm { get; set; }

        /// <summary>The parts that complete its sentence.</summary>
        public List<SentenceSlot> Slots { get; }

        /// <summary>What deleting it does, or null while it cannot be deleted.</summary>
        public ICommand Deletes { get; set; }

        /// <summary>What copying it does, or null while it cannot be copied.</summary>
        public ICommand Copies { get; set; }

        /// <summary>What pressing its advanced options does, or null where its action has none, which shows no mark.</summary>
        public ICommand Advanced { get; set; }

        /// <summary>The mark its advanced options are pressed on, which their panel hangs under.</summary>
        public Element AdvancedMark => _advanced;

        /// <summary>Why nothing on it can be changed, said over everything that would change it; empty while it can.</summary>
        public string Locked { get; set; } = "";


        /// <summary>Whether the clock of its wait is lit.</summary>
        public bool ClockLit { get; set; }

        /// <summary>Whether the clock marks of its sentence are lit, tied to the wait under the pointer.</summary>
        public bool MarksLit { get; set; }

        /// <summary>The color of the ring pulsing around what is lit on it, this tick.</summary>
        public Color Glow { get; set; }

        /// <summary>Whether the spine joining lit lines runs beside the row.</summary>
        public bool Joins { get; set; }

        /// <summary>Whether the spine joining lit lines starts at this row, its first lit line.</summary>
        public bool JoinFirst { get; set; }

        /// <summary>Whether the spine joining lit lines ends at this row, its last lit line.</summary>
        public bool JoinLast { get; set; }

        /// <summary>Whether the pointer is on the step: the row itself, its grip, its number or any part of its sentence.</summary>
        /// <remarks>Asked every tick; reads a handful of flags, nothing measured.</remarks>
        public bool IsUnderPointer
        {
            get
            {
                // The row takes the pointer wherever nothing inside it does, as on its plain words and the room round them.
                if (IsPointerOver || _grip.IsPointerOver || _sentence.IsPointerOver || _lead.IsPointerOver || _leadWaits.IsPointerOver)
                    return true;

                foreach (var chip in _chips)
                {
                    if (chip.IsPointerOver)
                        return true;
                }

                return false;
            }
        }

        /// <summary>Whether the step is paused: switched off, kept as it is and passed over.</summary>
        public bool IsOff { get; set; }

        /// <summary>What pausing it, or letting it go again, does, or null while it cannot be paused.</summary>
        public ICommand Pauses { get; set; }

        /// <summary>Whether the sequence is inside this step right now.</summary>
        public bool IsCurrent { get; set; }

        /// <summary>Whether what is wrong with the sequence is on this step.</summary>
        public bool HasProblem { get; set; }

        /// <summary>What is wrong with the step, said under it where <see cref="HasProblem" />.</summary>
        public string Problem { get; set; } = "";

        /// <summary>How much <see cref="Problem" /> matters: a problem, a warning or a note.</summary>
        public NoticeLevel Level { get; set; } = NoticeLevel.Problem;

        /// <summary>Whether the row is being dragged to another place.</summary>
        public bool IsDragging { get; private set; }

        /// <inheritdoc />
        bool IDragged.IsDragging
        {
            set { IsDragging = value; }
        }

        /// <summary>The handle the row is dragged by.</summary>
        public DragHandle DragHandle => _grip;

        /// <summary>Where a spine of the ifs it stands in that ends at it turns in: level with its sentence.</summary>
        public float SpineAt => Bounds.Y + Bounds.Height * 0.5f;

        /// <summary>Shows what it has been told, naming blocks as <paramref name="world" /> calls them and saying its fixed words in <paramref name="texts" />.</summary>
        /// <remarks>Runs every tick, so it words only a part that has changed.</remarks>
        public void Show(GridWorld world, Texts texts)
        {
            if (_numbered != Number)
            {
                _numbered = Number;
                _number.Text = Number > 0 ? Number.ToString(CultureInfo.InvariantCulture) : "";
            }

            _sentence.Base.Padding = new Thickness(Depth * Sizes.Indent, 0f, 0f, 0f);
            _problem.Base.Padding = _sentence.Base.Padding;
            _problem.Markdown = HasProblem ? Problem : "";
            _problem.IsVisible = HasProblem && Problem.Length != 0;
            _problem.Base.Color = RemarkLook.Of(Level, Palette.Faint);

            if (_led != Kind || _ledTerm != LeadTerm)
            {
                _led = Kind;
                _ledTerm = LeadTerm;
                var lead = SentenceText.Lead(Kind);
                _lead.Markdown = LeadTerm == null ? Markdown.Escape(lead) : CodexPages.Term(lead, LeadTerm);
                _lead.IsVisible = lead.Length != 0;
                _leadWaits.IsVisible = Kind == StepKind.Run || Kind == StepKind.Await;
                // A run is waited for, as an action that takes time is, and carries that mark; a wait carries the clock it waits by.
                _leadWaits.Symbol = Kind == StepKind.Run ? Symbols.Lasting : Symbols.Awaited;
                _leadWaits.Halo = Symbols.OutlineOf(_leadWaits.Symbol);
            }

            _leadWaits.Set(LookStates.Paused, IsOff);
            _leadWaits.Base.HaloTint = !IsOff && (MarksLit || Kind == StepKind.Await && ClockLit) ? Glow : Palette.None;
            foreach (var chip in _chips)
                chip.Glow = MarksLit && !IsOff ? Glow : Palette.None;

            _sentence.Tip = CodexTip.For(_sentence.Tip, Kind == StepKind.Run ? texts.Codex.MemberWaits : Kind == StepKind.Await ? texts.Codex.SequenceAwaitRow : null, true);

            var adds = Kind == StepKind.End || Kind == StepKind.Adds;
            var branch = adds || Kind == StepKind.OtherwiseIf || Kind == StepKind.Otherwise || Kind == StepKind.Catch || Kind == StepKind.Finally;
            _pause.IsVisible = !branch;
            _delete.IsVisible = !adds;

            _duplicate.IsVisible = !branch || Kind == StepKind.OtherwiseIf;

            if (_chips.Count != Slots.Count || _adders.Count != Adds.Count)
                Reshape();

            for (var i = 0; i < Adds.Count; i++)
                _adders[i].Show(Adds[i]);

            for (var i = 0; i < Slots.Count; i++)
            {
                _chips[i].Texts = texts;
                var press = Slots[i].Opens == null ? Why() : About(texts, Kind, Slots[i]);
                _chips[i].Tip = EssentialTip.For(_chips[i].Tip, PartTips.Of(texts, world, Slots[i], texts.Codex.PartStepBlocks, press));
                Part(i, Slots[i], world);
                _chips[i].ShowSource(Slots[i], Locked.Length == 0, Slots[i].SourcesAbout(texts));
            }

            _lead.Set(LookStates.Paused, IsOff);
            for (var i = 0; i < _chips.Count; i++)
            {
                _joins[i].Set(LookStates.Paused, IsOff);
                _chips[i].Set(LookStates.Paused, IsOff);
                _chips[i].Paused = IsOff;
            }

            var fixedInPlace = branch && Kind != StepKind.OtherwiseIf;
            _grip.Base.Color = fixedInPlace ? Palette.None : _grip.CanDrag ? Palette.Faint : Palette.Dim;
            _grip.Tip = EssentialTip.For(_grip.Tip, _grip.CanDrag ? texts.Codex.SequenceDragStep : Why());
            _advanced.Symbol = Advanced == null ? "" : Symbols.AdvancedOptions;
            _advanced.Command = Advanced;
            _advanced.Tip = Advanced == null ? null : EssentialTip.For(_advanced.Tip, texts.Codex.SequenceAdvancedStep);
            _duplicate.Command = Copies;
            _duplicate.IsEnabled = Copies != null;
            _duplicate.Tip = EssentialTip.For(_duplicate.Tip, Copies != null ? texts.Codex.SequenceCopyStep : Why());
            _delete.Command = Deletes;
            _delete.IsEnabled = Deletes != null;
            _delete.Tip = EssentialTip.For(_delete.Tip, Deletes != null ? texts.Codex.SequenceDeleteStep : Why());

            _pause.Set(LookStates.Paused, IsOff);
            _pause.Command = Pauses;
            _pause.IsEnabled = Pauses != null;
            _pause.Tip = EssentialTip.For(_pause.Tip, Pauses == null ? Why() : IsOff ? texts.Codex.SequenceUnpauseStep : texts.Codex.SequencePauseStep);

            RemarkLook.Ground(this, IsDragging || !HasProblem ? NoticeLevel.Info : Level,
                IsDragging ? Palette.SlotFill : IsCurrent ? Palette.LiveWash : Palette.None);
        }

        /// <summary>Makes the words its line opens with, where they are a term, show the page <paramref name="codex" /> has on it.</summary>
        public void Explain(CodexPages codex)
        {
            codex.Explain(_lead);
        }

        /// <inheritdoc />
        // Every step takes the pointer wherever nothing inside it does, so the pointer anywhere on a step lights what it is tied to.
        protected override bool TakesPointer => true;

        /// <summary>Where the spine of the if <paramref name="level" /> ifs out from the sequence runs down its indent.</summary>
        public float SpineX(int level)
        {
            return _sentence.Bounds.X + level * Sizes.Indent + SpineIn;
        }

        /// <summary>Draws the row, then its stretch of the spine joining lit lines where it is joined.</summary>
        protected override void DrawContent(IGraphics g)
        {
            base.DrawContent(g);

            if (Joins)
                Join(g, Bounds.Y - Reach, Bounds.Y + Bounds.Height + Reach);

        }

        /// <summary>Draws this row's stretch of the spine joining lit lines, turning in at what is lit on it.</summary>
        void Join(IGraphics g, float top, float bottom)
        {
            var x = _sentence.Bounds.X - JoinOut;
            var line = _sentence.Bounds.Y + _sentence.Bounds.Height * 0.5f;
            var onLine = MarksLit || ClockLit;
            var first = onLine ? line : top;
            var last = onLine ? line : bottom;

            TreeLine.Down(g, x, JoinFirst ? first : top, JoinLast ? last + Sizes.Spine : bottom, Sizes.Spine, Glow);
            if (onLine)
                g.Fill(new RectangleF(x, line, JoinOut, Sizes.Spine), Glow);
        }

        /// <summary><see cref="Locked" />, or null where there is nothing to say.</summary>
        string Why()
        {
            return Locked.Length == 0 ? null : Locked;
        }

        /// <summary>What pressing <paramref name="part" />, of a step of <paramref name="kind" />, does, or null where it goes without saying.</summary>
        static string About(Texts texts, StepKind kind, SentenceSlot part)
        {
            if (part is SequenceSlot)
                return kind == StepKind.Stop ? texts.Codex.PartStopsAbout : texts.Codex.PartRunsAbout;

            if (part is ActionSlot)
                return texts.Codex.SequenceActionAbout;

            var blocks = part as EntitiesSlot;
            if (blocks != null)
                return blocks.IsOption ? texts.Codex.SequenceOptionSlotsAbout : texts.Codex.SequenceBlocksAbout;

            var given = part as ArgumentsSlot;
            if (given != null)
                return given.About(texts);

            if (part is StateSlot)
                return texts.Codex.SequenceStateAbout;

            var taken = (part as SystemStateSlot)?.Holds;
            if (taken != null)
                return ArgumentsSlot.About(texts, taken.Value);

            if (part is SystemStateSlot)
                return kind == StepKind.Set ? texts.Codex.PartSetsAbout : texts.Codex.SequenceSystemStateAbout;

            return part is DurationSlot ? texts.Codex.SequenceDurationAbout : null;
        }

        /// <summary>The chip <paramref name="part" /> is drawn as, or null where the row does not show it yet.</summary>
        public Element ChipOf(SentenceSlot part)
        {
            var at = Slots.IndexOf(part);
            return at >= 0 && at < _chips.Count ? _chips[at] : null;
        }

        void Part(int at, SentenceSlot part, GridWorld world)
        {
            if (ReferenceEquals(_shown[at], part))
                return;

            _shown[at] = part;

            var join = SentenceText.Joining(Slots, at, Kind == StepKind.If || Kind == StepKind.OtherwiseIf);
            _joins[at].Text = join;
            _joins[at].IsVisible = join.Length != 0;

            _pieces.Clear();
            SentenceText.InStep(world, part, _pieces);
            _chips[at].Show(part, _pieces);
        }

        /// <summary>Lays the sentence out again with a chip for every part it now has and a plus for every adder, keeping the ones it had.</summary>
        void Reshape()
        {
            while (_chips.Count < Slots.Count)
            {
                _joins.Add(new Label { Style = Styles.Phrase, IsVisible = false });
                _chips.Add(new Chip());
            }

            while (_adders.Count < Adds.Count)
                _adders.Add(new PlusMenu());

            _adders.RemoveRange(Adds.Count, _adders.Count - Adds.Count);

            var sentence = _sentence.Children;
            sentence.Clear();
            sentence.Add(_leadWaits);
            sentence.Add(_lead);

            for (var i = 0; i < Slots.Count; i++)
            {
                sentence.Add(_joins[i]);
                sentence.Add(_chips[i]);
            }

            foreach (var adder in _adders)
                sentence.Add(adder);

            _joins.RemoveRange(Slots.Count, _joins.Count - Slots.Count);
            _chips.RemoveRange(Slots.Count, _chips.Count - Slots.Count);

            _shown.Clear();
            for (var i = 0; i < Slots.Count; i++)
                _shown.Add(null);
        }
    }
}
