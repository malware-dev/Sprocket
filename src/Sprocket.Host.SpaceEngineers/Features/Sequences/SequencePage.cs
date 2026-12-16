using Sprocket.Host.SpaceEngineers.Features.Expressions;
using Sprocket.Host.SpaceEngineers.Features.Selector;
using Sprocket.Host.SpaceEngineers.Features.Sequences.Edits;
using Sprocket.Host.SpaceEngineers.Features.States;
using Sprocket.Host.SpaceEngineers.Framework.Editing;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Running;
using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Shell;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Tips;
using System;
using System.Collections.Generic;
using Lumel;
using Lumel.Input;
using Lumel.Layout;
using Lumel.Windows;
using Run = Sprocket.Host.SpaceEngineers.Framework.Model.Run;

namespace Sprocket.Host.SpaceEngineers.Features.Sequences
{
    /// <summary>The screen of one sequence: what it is doing, its steps, and the ways to add a step.</summary>
    public sealed partial class SequencePage : EditorPage
    {
        const int JustRanTicks = 10;

        readonly Sequence _sequence;
        readonly List<object> _keys = new List<object>();
        readonly List<int> _shown = new List<int>();
        readonly HashSet<string> _termed = new HashSet<string>();
        Dictionary<Step, object> _ends = new Dictionary<Step, object>();

        // The row the last catch or finally ends at, kept so it is not made again.
        readonly object _handlersEnd = new object();

        // Whether a run of the sequence is in its catch or finally, which locks it.
        bool _cleaning;

        readonly LastRunText _account;
        readonly StepEditing _stepwork;
        readonly WaitCoverage _ties;
        int _wiring = -1;
        string _madeName;
        int _madeEdits;
        KeyedChildren<object, StepRow> _rows;
        DurationQuestion _duration;
        AbortQuestion _abort;
        PartQuestion _values;

        /// <summary>The page of <paramref name="sequence" />, in the editor <paramref name="editor" />.</summary>
        public SequencePage(SprocketEditor editor, Sequence sequence) : base(editor)
        {
            _sequence = sequence;
            _account = new LastRunText(sequence);
            _stepwork = new StepEditing(editor, sequence);
            _ties = new WaitCoverage(_stepwork.Lasting);
        }

        /// <summary>The id of the sequence the page shows.</summary>
        public int SequenceId => _sequence.Id;

        /// <summary>The duration a state is set to or compared with being given, or null while none is.</summary>
        public DurationQuestion StateDuration => (_values as DurationQuestion)?.IsOpen == true ? (DurationQuestion)_values : null;

        /// <summary>The panel a wait's duration is being given in, or null while none is open.</summary>
        public DurationPanel Durations => _duration != null && _duration.IsOpen ? _duration.Panel : null;

        /// <summary>The form an abort's message and level are being given in, or null while none is open.</summary>
        public FieldSet Aborting => _abort != null && _abort.IsOpen ? _abort.Form : null;

        /// <summary>The panel a step's values are being given in, or null while none is open.</summary>
        public ValuesQuestion Giving => _values != null && _values.IsOpen ? _values as ValuesQuestion : null;

        /// <summary>What the sequence is called: its name, or its number where it has none.</summary>
        public override string Title => SequenceText.Called(Editor.Texts, _sequence);

        /// <inheritdoc />
        public override bool Edits => true;

        /// <summary>Whether the screen has a switch, which is its logic system's.</summary>
        public override bool CanSwitch => _sequence.System != null;

        /// <inheritdoc />
        public override bool SwitchIsOn => _sequence.System != null && _sequence.System.Enabled;

        /// <inheritdoc />
        public override string SwitchAbout => _sequence.System == null ? null : Editor.SwitchAbout(_sequence.System);

        /// <inheritdoc />
        public override bool IsRunning
        {
            get
            {
                var state = Editor.Runner.Get(_sequence);
                return state != null && state.IsRunning;
            }
        }

        /// <summary>The command that runs the sequence by hand, or null while it or the installation shown is switched off.</summary>
        public override ICommand Runs => RunLocked == null ? Editor.Act(CommandKind.RunNow, () => Editor.RunNow(_sequence)) : null;

        /// <inheritdoc />
        public override string RunLocked => SequenceText.RunLocked(Editor.Texts, _sequence, Editor.StandIn(_sequence.System));

        /// <inheritdoc />
        public override ICommand Stops => Editor.Act(CommandKind.StopNow, () => Editor.StopNow(_sequence));

        /// <summary>The command that deletes the sequence, or null while it cannot be changed.</summary>
        public override ICommand Deletes => Editable ? Editor.Act(CommandKind.DeleteSequence, () => Editor.DeleteSequence(_sequence)) : null;

        /// <inheritdoc />
        public override string DeleteLocked => Editable ? null : LockedText;

        /// <inheritdoc />
        public override string DeleteAbout => Editor.Texts.Codex.SequenceDelete;

        /// <summary>Always true: the screen walks back the changes to the sequence's logic system.</summary>
        public override bool HasHistory => true;

        /// <summary>Whether a change to the sequence's logic system can be taken back from this screen, while nobody else holds the editor.</summary>
        public override bool CanUndo => Editor.Holder == null && Editor.CanUndo(_sequence.System, _sequence);

        /// <inheritdoc />
        public override string UndoText => Editor.UndoLabel(_sequence.System, _sequence);

        /// <inheritdoc />
        public override bool CanRedo => Editor.Holder == null && Editor.CanRedo(_sequence.System, _sequence);

        /// <inheritdoc />
        public override string RedoText => Editor.RedoLabel(_sequence.System, _sequence);

        /// <summary>Whether the sequence just made is unchanged since it was made.</summary>
        public override bool Untouched => _sequence.Name == _madeName && Editor.Program.Edits == _madeEdits;

        /// <summary>The sequence's name, which renaming overtypes.</summary>
        public override string CustomName => _sequence.Name ?? "";

        /// <inheritdoc />
        public override bool CanRename => true;

        /// <inheritdoc />
        public override string NameAbout => Editor.Texts.Codex.SequenceNameAbout;

        /// <summary>Always true: a sequence must have a name.</summary>
        public override bool NameRequired => true;

        /// <summary>
        /// Whether the sequence may be changed now: not while its system is switched on, not while somebody else holds the editor,
        /// and not while a run of it is in its catch or finally.
        /// </summary>
        public bool Editable => !SwitchIsOn && Editor.Holder == null && !_cleaning;

        /// <summary>Why nothing can be changed, said where the ways to add a step would be; empty while it can.</summary>
        public string LockedText => Editable
            ? ""
            : Editor.Holder != null
                ? NamedText.Fill(Editor.Texts.SequenceHeld, NamedText.Name("holder", null, Editor.Holder))
                : _cleaning
                    ? NamedText.Words(Editor.Texts.SequenceCleaning)
                    : NamedText.Fill(Editor.Texts.SystemLocked, NamedText.Name("name", MarkImages.LogicSystem, _sequence.System.Name));

        /// <summary>The line saying what the sequence is doing.</summary>
        public SequenceBar Bar => _bar;

        /// <summary>The steps, one row each, in order.</summary>
        public Element.Collection Rows => _steps.Children;

        /// <inheritdoc />
        public override void Rename(string name)
        {
            var wanted = NameRules.Clean(name);
            if (wanted.Length == 0)
                return;

            Editor.Do(_sequence, new RenameSequence(_sequence.Name, wanted));
        }

        /// <inheritdoc />
        public override bool IsAbout(AutomationSystem system)
        {
            return system == _sequence.System;
        }

        // How expression reads where it stands in a step, or null where there is none.
        string Shown(Expression expression)
        {
            if (expression == null)
                return null;

            return _sequence.System == null ? expression.Written : ExpressionShown.Of(Editor, _sequence.System, expression);
        }

        IList<Mention> Pieces(Expression expression)
        {
            return expression == null || _sequence.System == null ? null : ExpressionShown.Pieces(Editor, _sequence.System, expression);
        }

        /// <inheritdoc />
        public override void Unmake()
        {
            Editor.TakeOut(_sequence);
        }

        /// <summary>Notes the sequence just made, as it was made.</summary>
        protected override void Remember()
        {
            _madeName = _sequence.Name;
            _madeEdits = Editor.Program.Edits;
        }

        /// <inheritdoc />
        public override void Switch(bool on)
        {
            if (_sequence.System != null)
                Editor.SwitchSystem(_sequence.System, on);
        }

        /// <inheritdoc />
        public override void Undo()
        {
            Editor.Undo(_sequence.System, _sequence);
        }

        /// <inheritdoc />
        public override void Redo()
        {
            Editor.Redo(_sequence.System, _sequence);
        }

        /// <summary>Puts the screen's heading in <paramref name="parts" />: one part, what the sequence is called.</summary>
        public override void Heading(List<HeadingPart> parts)
        {
            var does = new HeadingPart("");
            does.Mark = Symbols.Sequence;
            does.MarkAbout = Editor.Texts.Codex.TermSequence;
            does.About = NameAbout;
            does.NameRequired = NameRequired;
            does.Renames = Editor.Renaming(Rename, null);
            does.NamedOnArrival = NameOnArrival;
            NameOnArrival = false;

            parts.Add(does);
            RefreshHeading(parts);
        }

        /// <inheritdoc />
        public override void RefreshHeading(List<HeadingPart> parts)
        {
            if (parts.Count < 1)
                return;

            parts[0].Name = CustomName;
            parts[0].Text = SequenceText.Called(Editor.Texts, _sequence);
        }

        /// <summary>Brings the view up to date, parts and all.</summary>
        public override void Build()
        {
            Show(true);
        }

        /// <summary>Brings the view up to what the sequence is doing, and to its steps where they have changed.</summary>
        /// <remarks>Called every tick the page is showing; faults are worked out once a second.</remarks>
        public override void Refresh()
        {
            var reshaped = _wiring != Editor.Program.Wiring;
            Show(reshaped);
        }

        /// <summary>Keeps the rows by step, and fills the view.</summary>
        protected override void ViewCreated()
        {
            _rows = new KeyedChildren<object, StepRow>(_steps.Children, delegate { return Row(); });
            _steps.FnAllowedDropIndexes = Landings;
            _steps.Reordered += moved =>
            {
                var move = Editor.Act(CommandKind.MoveStep, () => Move(moved.From, moved.To));
                if (move != null)
                    move.Execute();
            };

            Show(true);
        }

        void Show(bool reshaped)
        {
            if (_rows == null)
                return;

            var texts = Editor.Texts;

            var recount = Revised() || reshaped;

            if (reshaped)
                Arrange(texts);

            var state = Editor.Runner.Get(_sequence);
            var tick = Editor.CurrentTick;

            // Looked at on every refresh, as the bar's status is; walks the steps only while a run is under way, and lays the
            // page out again only as a catch or finally starts or ends.
            var cleaning = state != null && state.Cleaning;
            if (cleaning != _cleaning)
            {
                _cleaning = cleaning;
                Arrange(texts);
            }

            var status = SequenceSummary.Status(_sequence, state);
            _bar.Status = status == SequenceStatus.Stopped ? _account.CalledOff(texts, state) : NamedText.Words(SequenceText.Status(texts, status));
            _bar.JustRan = state != null && state.LastFiredTick >= 0 && tick - state.LastFiredTick < JustRanTicks;
            _bar.LastRun = Editor.Ago.Said(SequenceSummary.TicksSinceRun(state, tick));
            _bar.Skipped = _account.Skips(texts, state?.SkippedCount ?? 0, state?.RefusedCount ?? 0, state?.LastRefusal ?? RunRefusal.Unknown, state?.HeldBy);

            if (recount)
                Mark();

            _ties.Light(_keys, _rows, _steps.IsDragging);
            var glow = _ties.Glow(tick);

            for (var i = 0; i < _keys.Count; i++)
            {
                var row = _rows[_keys[i]];
                var from = _shown[i];
                var to = from + 1;
                row.IsCurrent = _keys[i] is Step && state != null && state.IsRunning && state.CurrentStep >= from
                                && state.CurrentStep < to;
                row.Glow = glow;
                row.Show(Editor.World, texts);
            }

            _bar.Show(texts);

            if (_duration != null)
                _duration.Hang();

            if (_abort != null)
                _abort.Hang();

            if (_values != null)
                _values.Hang();
        }

        /// <summary>The chip of the first part of <paramref name="step" />'s row that is a <typeparamref name="TSlot" />, or null where its row shows none.</summary>
        Element Chip<TSlot>(Step step) where TSlot : SentenceSlot
        {
            return Chip(step, slot => slot is TSlot);
        }

        /// <summary>The chip of the first part of <paramref name="step" />'s row saying values that are <paramref name="holds" /> to it, or null where its row shows none.</summary>
        Element Chip(Step step, ArgumentRole holds)
        {
            return Chip(step, slot => slot.Says(holds));
        }

        /// <summary>
        /// Finds the chip of the first part of <paramref name="step" />'s row saying values that are <paramref name="holds" /> to
        /// it, for a step just changed: the first time it is asked, the page is brought up to the program before it looks.
        /// </summary>
        Func<Element> Redrawn(Step step, ArgumentRole holds)
        {
            // Bringing the page up to date hangs any open panel again, which asks for this chip; once is enough.
            var drawn = false;
            return () =>
            {
                if (!drawn)
                {
                    drawn = true;
                    Refresh();
                }

                return Chip(step, holds);
            };
        }

        /// <summary>The chip of the first part of <paramref name="step" />'s row that <paramref name="wanted" /> takes, or null where its row shows none.</summary>
        Element Chip(Step step, Func<SentenceSlot, bool> wanted)
        {
            var row = _rows == null || !_keys.Contains(step) ? null : _rows[step];
            if (row == null)
                return null;

            foreach (var slot in row.Slots)
            {
                if (wanted(slot))
                    return row.ChipOf(slot);
            }

            return null;
        }

        /// <summary>Puts a row in place for each step with the parts of its sentence, and offers what may be done now.</summary>
        /// <remarks>Walks the steps' blocks for their names, so it runs only when the program changes.</remarks>
        void Arrange(Texts texts)
        {
            _wiring = Editor.Program.Wiring;

            _account.Forget();

            var editable = Editable;
            _add.Show(new AddOption(texts.SequenceStep, null, Last(texts)));
            _locked.IsVisible = !editable;
            _locked.Markdown = LockedText;

            var locked = editable
                ? ""
                : Editor.Holder != null
                    ? NamedText.Fill(texts.SequenceHeld, NamedText.Name("holder", null, Editor.Holder))
                    : _cleaning
                        ? NamedText.Words(texts.SequenceCleaning)
                        : texts.Codex.SystemTurnOffToEdit;

            var ends = new Dictionary<Step, object>();
            _keys.Clear();
            _shown.Clear();
            for (var i = 0; i < _sequence.Steps.Count; i++)
            {
                var step = _sequence.Steps[i];
                if (editable && (step is Else || step is EndIf || step is Handler))
                {
                    object end;
                    if (!_ends.TryGetValue(step, out end))
                        end = new object();

                    ends[step] = end;
                    _keys.Add(end);
                    _shown.Add(i);
                }

                _keys.Add(step);
                _shown.Add(i);
            }

            // The last catch or finally ends at its own way to add a step, as a branch does.
            if (editable && _sequence.HandlersAt < _sequence.Steps.Count)
            {
                _keys.Add(_handlersEnd);
                _shown.Add(_sequence.Steps.Count);
            }

            _ends = ends;
            _rows.Show(_keys);

            var depth = 0;
            var number = 0;
            var offTo = -1;
            _termed.Clear();
            for (var i = 0; i < _keys.Count; i++)
            {
                var row = _rows[_keys[i]];
                var index = _shown[i];
                var step = _keys[i] as Step;
                if (step == null)
                {
                    BranchEnd(row, texts, index, depth, index <= offTo, locked);
                    row.IsVisible = editable;
                    continue;
                }

                var branch = step is Else;
                var closes = step is EndIf;
                var handler = step is Handler;

                if ((branch || closes) && depth > 0)
                    depth--;

                // A catch or finally stands at the sequence's own level, its steps under it.
                if (handler)
                    depth = 0;

                if (step is If && step.IsOff && index > offTo)
                    offTo = _sequence.EndOf(index);

                row.Depth = depth;
                row.Number = closes ? 0 : ++number;
                row.Kind = Kind(step);
                row.LeadTerm = Term(row.Kind);
                row.DraggedWithCount = step is If ? Within(i) : Kind(step) == StepKind.OtherwiseIf ? Branch(i) : 0;
                row.Slots.Clear();
                row.Advanced = null;
                Word(row, step);
                foreach (var slot in row.Slots)
                    (slot as ArgumentsSlot)?.ShowExpressions(Shown, Pieces);

                row.Deletes = closes ? null : Changes(CommandKind.DeleteStep, () => _stepwork.Remove(index));
                row.Copies = closes || handler || branch && Kind(step) != StepKind.OtherwiseIf
                    ? null
                    : Changes(CommandKind.DuplicateStep, () => _stepwork.Duplicate(index));
                row.IsOff = step.IsOff || index <= offTo;
                row.Pauses = branch || closes || handler ? null : Changes(CommandKind.SwitchStep, () => _stepwork.SwitchStep(index));
                row.DragHandle.CanDrag = editable && !closes && !handler && (!branch || Kind(step) == StepKind.OtherwiseIf);
                Branches(row, texts, step, index);
                row.Locked = locked;

                // The end of an if holds nothing but its ways to add, which only an editable sequence offers.
                row.IsVisible = !closes || editable;

                if (step is If || branch || handler)
                    depth++;
            }

            _ties.Cover(_keys, _rows);
        }

        /// <summary>Makes <paramref name="row" /> the end of a branch, holding the ways to add a step at the line <paramref name="at" />.</summary>
        void BranchEnd(StepRow row, Texts texts, int at, int depth, bool off, string locked)
        {
            row.Depth = depth;
            row.Number = 0;
            row.Kind = StepKind.Adds;
            row.LeadTerm = null;
            row.DraggedWithCount = 0;
            row.Slots.Clear();
            row.Advanced = null;
            row.Deletes = null;
            row.Copies = null;
            row.IsOff = off;
            row.Pauses = null;
            row.DragHandle.CanDrag = false;
            row.Locked = locked;
            row.Adds.Clear();
            row.Adds.Add(new AddOption(texts.SequenceStep, null, Kinds(texts, at)));
        }

        /// <summary>Every kind of step there is, each added at the line <paramref name="at" />, in the order a menu offers them.</summary>
        List<AddOption> Kinds(Texts texts, int at)
        {
            var kinds = new List<AddOption>
            {
                new AddOption(texts.SequenceDoSomething, texts.Codex.SequenceDoSomethingAbout,
                    SourceSwitch.Options(texts, false, false, from => Changes(CommandKind.AddAction, () => _stepwork.AddAction(at, from)))),
                new AddOption(SentenceText.WaitWord, texts.Codex.TermDelay, Changes(CommandKind.AddWait, () => AddWait(at)))
            };

            kinds.Add(new AddOption(SentenceText.AwaitWords, texts.Codex.SequenceAwaitAbout,
                Changes(CommandKind.AddAwait, () => Editor.Do(_sequence, new AddStep(ChangeKind.AddStep, at, new Await())))));

            kinds.Add(new AddOption(SentenceText.AbortWord, texts.Codex.SequenceAbortAbout,
                Changes(CommandKind.AddAbort, () => Editor.Do(_sequence, new AddStep(ChangeKind.AddStep, at, new Abort())))));

            kinds.Add(new AddOption(SentenceText.RunWord, texts.Codex.TermRunAndStop, Changes(CommandKind.AddRun, () => _stepwork.AddRun(false, at))));
            kinds.Add(new AddOption(SentenceText.StopWord, texts.Codex.TermRunAndStop, Changes(CommandKind.AddStop, () => _stepwork.AddRun(true, at))));
            kinds.Add(new AddOption(SentenceText.SetStateWords, texts.Codex.SequenceSetStateAbout, Changes(CommandKind.AddSetState, () => _stepwork.AddSetState(at))));
            kinds.Add(new AddOption(SentenceText.IfWord, texts.Codex.TermIf,
                SourceSwitch.Options(texts, true, _stepwork.ChecksMods, from => Changes(CommandKind.AddIf, () => _stepwork.AddIf(at, from)), true)));
            return kinds;
        }

        /// <summary>
        /// What the sequence's last way to add offers: every kind of step, added at its end, while it has no catch or finally;
        /// and each of those it has not got yet.
        /// </summary>
        List<AddOption> Last(Texts texts)
        {
            var options = _sequence.HandlersAt < _sequence.Steps.Count ? new List<AddOption>() : Kinds(texts, _sequence.Steps.Count);
            if (_sequence.CatchAt < 0)
            {
                // A catch comes before a finally.
                var at = _sequence.FinallyAt;
                options.Add(new AddOption(SentenceText.CatchWords, texts.Codex.TermCatch,
                    Changes(CommandKind.AddHandler, () => Editor.Do(_sequence, new AddStep(ChangeKind.AddStep, at < 0 ? _sequence.Steps.Count : at, new Catch())))));
            }

            if (_sequence.FinallyAt < 0)
            {
                options.Add(new AddOption(SentenceText.FinallyWord, texts.Codex.TermFinally,
                    Changes(CommandKind.AddHandler, () => Editor.Do(_sequence, new AddStep(ChangeKind.AddStep, _sequence.Steps.Count, new Finally())))));
            }

            return options;
        }

        /// <summary>Gives the row closing an if, or an otherwise, its plus for adding a branch or a test.</summary>
        void Branches(StepRow row, Texts texts, Step step, int index)
        {
            row.Adds.Clear();
            if (step is EndIf)
            {
                var ends = _sequence.Otherwise(_sequence.OpenOf(index)) < 0;
                row.Adds.Add(new AddOption(texts.SequenceBranch, texts.Codex.SequenceBranchAbout, new[]
                {
                    new AddOption(SentenceText.OtherwiseIfWords, texts.Codex.SequenceOtherwiseIfAbout,
                        SourceSwitch.Options(texts, true, _stepwork.ChecksMods, from => Changes(CommandKind.AddBranch, () => _stepwork.AddBranch(index, from)), true)),
                    new AddOption(SentenceText.OtherwiseWord, texts.Codex.SequenceOtherwiseAbout,
                        ends ? Changes(CommandKind.AddBranch, () => _stepwork.AddLast(index)) : null)
                }));
            }
            else if (Kind(step) == StepKind.Otherwise)
            {
                row.Adds.Add(new AddOption(SentenceText.IfWord, texts.Codex.SequenceOtherwiseTestAbout, new[]
                {
                    new AddOption(SentenceText.IfWord, texts.Codex.SequenceOtherwiseTestAbout,
                        SourceSwitch.Options(texts, true, _stepwork.ChecksMods, from => Changes(CommandKind.AddBranch, () => _stepwork.GiveTest(step, from)), true))
                }));
            }
        }

        /// <summary>How many rows after the one at <paramref name="row" />, which opens a branch, are the rest of the branch, its end among them.</summary>
        int Branch(int row)
        {
            var next = _sequence.BranchAfter(_shown[row]);
            var count = 0;
            for (var i = row + 1; i < _shown.Count && (_shown[i] < next || !(_keys[i] is Step)); i++)
                count++;

            return count;
        }

        /// <summary>How many rows after the one at <paramref name="row" />, which opens an if, are the rest of that if.</summary>
        int Within(int row)
        {
            var end = _sequence.EndOf(_shown[row]);
            var count = 0;
            for (var i = row + 1; i < _shown.Count && _shown[i] <= end; i++)
                count++;

            return count;
        }

        /// <summary>Says what is wrong once, on the bar, and marks the row it is wrong on.</summary>
        void Mark()
        {
            var through = Editor.StandIn(_sequence.System);
            var fault = SequenceSummary.Fault(Editor.Runner.Get(_sequence, through));

            var said = fault.Exists ? SequenceText.Problem(Editor.Texts, fault, _sequence) : "";
            var level = SequenceText.Level(fault);

            var at = -1;
            for (var i = 0; i < _keys.Count; i++)
            {
                var from = _shown[i];
                if (fault.Exists && at < 0 && _keys[i] is Step && fault.Step >= from && fault.Step < from + 1)
                    at = i;
            }

            _bar.Problem = at < 0 ? said : "";
            _bar.Level = level;
            for (var i = 0; i < _keys.Count; i++)
            {
                var row = _rows[_keys[i]];
                row.HasProblem = i == at;
                row.Problem = i == at ? said : "";
                row.Level = level;
            }
        }

        /// <summary>A command made only while the sequence may be changed, and null while it may not.</summary>
        ICommand Changes(CommandKind kind, Action action)
        {
            return SwitchIsOn || _cleaning ? null : Editor.Act(kind, action);
        }

        /// <summary>Gives a step's row the parts of its sentence, each pressed to open the question it was answered with.</summary>
        void Word(StepRow row, Step step)
        {
            var branch = step as Branch;
            if (branch != null)
            {
                var compared = branch.Test as Comparison;
                if (compared != null)
                    Tested(row, step, compared);

                var kept = branch.Test as StateTest;
                if (kept != null)
                    Tested(row, step, kept, kept);

                var host = branch.Test as HostTest;
                if (host != null)
                    row.Slots.Add(new HostSlot(host, Changes(CommandKind.StepSlot, () => _stepwork.EditTest(step, host, OpeningColumn.Blocks)))
                    {
                        Sources = Changes(CommandKind.StepSlot, () => _stepwork.EditTest(step, host, OpeningColumn.Sources)),
                        SourcesAsk = SourceQuestion.Condition
                    });

                // A condition that is an expression reads as it does, and opens its builder.
                var worked = branch.Test as ExpressionTest;
                // A state compared with a value not given yet reads as a test of the state, its value to be given.
                var unfinished = worked == null ? null : ConditionShapes.Unfinished(_sequence.System, worked.Condition);
                if (unfinished != null)
                    Tested(row, step, worked, unfinished);
                else if (worked != null)
                    row.Slots.Add(ArgumentsSlot.Testing(Shown(worked.Condition), Changes(CommandKind.StepSlot, () => _stepwork.EditTest(step, worked, OpeningColumn.What)), worked.Condition,
                        Changes(CommandKind.StepSlot, () => _stepwork.EditTest(step, worked, OpeningColumn.Sources))));

                return;
            }

            var set = step as SetState;
            if (set != null)
            {
                Setting(row, set);
                return;
            }

            var wait = step as Wait;
            if (wait != null)
            {
                row.Slots.Add(new DurationSlot(wait.Duration, wait.Setting, Shown(wait.Expression), Pieces(wait.Expression), Changes(CommandKind.StepSlot, () => Open(wait, false)))
                {
                    Sources = Changes(CommandKind.StepSlot, () => Sources(wait))
                });
                return;
            }

            var abort = step as Abort;
            if (abort != null)
            {
                ArgumentsSlot.Aborting(row.Slots, abort.Message, abort.Setting, Shown(abort.Expression), abort.Level, Changes(CommandKind.StepSlot, () => Open(abort)),
                    Changes(CommandKind.StepSlot, () => Source(abort)),
                    (field, values) => field.Words == null ? Saying(abort) : Leveling(abort, field, values), abort.Expression);
                return;
            }

            var run = step as Run;
            if (run != null)
            {
                var called = _sequence.System?.FindSequence(run.Number);
                row.Slots.Add(new SequenceSlot(run.Number, called == null ? "" : called.Name,
                    Changes(CommandKind.StepSlot, () => _stepwork.Rerun(run))));
                return;
            }

            var act = step as Act;
            if (act == null)
                return;

            var chosen = act.Names(Editor.SlotBlocks.Actions(_sequence.System, act.Targets));

            var verb = act.Sets ? SentenceText.Switching(chosen, act.Arguments) : "";
            if (verb.Length != 0)
            {
                row.Kind = StepKind.Enable;
                row.Slots.Add(ArgumentsSlot.Switching(verb, Changes(CommandKind.StepSlot, () => _stepwork.Switch(act))));
            }

            row.Slots.Add(new ActionSlot(chosen, Changes(CommandKind.StepSlot, () => _stepwork.EditStep(act, OpeningColumn.What))));
            var blocks = Editor.Blocks(_sequence.System, act.Targets);
            var entities = new EntitiesSlot(blocks, act.Targets, true, MarkText.OfSlots(_sequence.System, act.Targets),
                Changes(CommandKind.StepSlot, () => _stepwork.EditStep(act, OpeningColumn.Blocks)))
            {
                Sources = Changes(CommandKind.StepSlot, () => _stepwork.EditStep(act, OpeningColumn.Sources)),
                SourcesAsk = SourceQuestion.Blocks,
                Screens = Editor.SlotBlocks.Screens(_sequence.System, act.Targets, blocks)
            };
            if (verb.Length != 0 || chosen == null || chosen.Wants == 0)
            {
                row.Slots.Add(entities);
                return;
            }

            var fields = new List<Field>();
            chosen.Fields(fields, Vocabulary.Terminals(Editor.World, blocks));
            var holds = act.Sets ? ArgumentRole.NewValue : ArgumentRole.Options;
            if (fields.Exists(ValuesQuestion.Advanced))
                row.Advanced = Changes(CommandKind.StepSlot, () => Advance(act, fields));
            ArgumentsSlot.Lay(row.Slots, entities, chosen.Join, act.Arguments, fields, Changes(CommandKind.StepSlot, () => Give(act, fields, holds)), holds,
                names => new EntitiesSlot(Editor.Blocks(_sequence.System, names), names, true, MarkText.OfSlots(_sequence.System, names),
                    Changes(CommandKind.StepSlot, () => _stepwork.EditStep(act, OpeningColumn.Target)))
                {
                    Sources = Changes(CommandKind.StepSlot, () => _stepwork.EditStep(act, OpeningColumn.TargetSources)),
                    SourcesAsk = SourceQuestion.Blocks
                },
                field => Sourcing(act, fields, field, holds),
                (field, values) => Pressing(act, fields, holds, field, values));
        }

        /// <summary>
        /// The press of the part saying <paramref name="values" /> for <paramref name="field" />, one of the <paramref name="fields" />
        /// <paramref name="act" /> gives, which are <paramref name="holds" /> to it, where they are one value among several that comes
        /// from elsewhere: an expression opens the page it is built on, a setting or a state alone offers the others of its type. Null
        /// otherwise, for the press of all its values.
        /// </summary>
        ICommand Pressing(Act act, List<Field> fields, ArgumentRole holds, Field field, IList<Literal> values)
        {
            if (field.IsAdvanced)
                return Changes(CommandKind.StepSlot, () => Advance(act, fields));

            if (fields.Count < 2)
                return null;

            if (ValuesQuestion.IsBuilt(values))
                return Changes(CommandKind.StepSlot, () => _stepwork.Repaired(act, () => ValuesQuestion.Rebuild(Editor, _sequence.System, fields, act.Arguments, field,
                    () => Chip(act, holds), Answered(act, fields), Asking)));

            var choosing = ValuesQuestion.Choosing(Editor, _sequence.System, fields, act.Arguments, field, values, () => Chip(act, holds),
                given => Answered(act, fields)(given, false), Asking);
            return choosing == null ? null : Changes(CommandKind.StepSlot, () => _stepwork.Repaired(act, choosing));
        }

        /// <summary>Gives the row of an if, or of a branch that tests, the parts of its test.</summary>
        void Tested(StepRow row, Step step, Comparison test)
        {
            var blocks = Editor.Blocks(_sequence.System, test.Targets);
            var value = test.Names(Editor.SlotBlocks.Actions(_sequence.System, test.Targets));

            // A line naming slots says how it reads them whatever they hold; one naming blocks, only where it names several.
            var slotted = _sequence.System.IsBlueprint;
            var shape = TestShape.Of(test.Quantifier, value == null || !value.IsStatus, slotted || blocks.Count > 1, slotted, ComparisonQuestion.Join(value, test.Arguments));
            var numeric = value != null && (value.Holds == ValueKind.Integer || value.Holds == ValueKind.Real);
            var said = shape.Reading;
            var reading = shape.IsRead
                ? new ArgumentsSlot(new[] { Literal.Name(said) }, new[] { Field.Among("reading", new[] { said }, new[] { said }) },
                    Changes(CommandKind.StepSlot, () => _stepwork.Quantify(step, test, numeric)), ArgumentRole.Read)
                : null;
            var named = shape.NamesValue
                ? new ActionSlot(value, Changes(CommandKind.StepSlot, () => _stepwork.EditTest(step, test, OpeningColumn.What)))
                : null;
            var targets = new EntitiesSlot(blocks, test.Targets, shape.JoinsAll, MarkText.OfSlots(_sequence.System, test.Targets),
                Changes(CommandKind.StepSlot, () => _stepwork.EditTest(step, test, OpeningColumn.Blocks)))
            {
                Sources = Changes(CommandKind.StepSlot, () => _stepwork.EditTest(step, test, OpeningColumn.Sources)),
                SourcesAsk = SourceQuestion.Condition,
                Screens = Editor.SlotBlocks.Screens(_sequence.System, test.Targets, blocks)
            };
            var parameters = ComparisonQuestion.Parameters(value, Vocabulary.Terminals(Editor.World, Editor.Blocks(_sequence.System, test.Targets)));
            var taking = ComparisonQuestion.SaysAny(parameters, test.Arguments) ? new List<SentenceSlot>() : null;
            if (taking != null)
                ArgumentsSlot.Each(taking, test.Arguments, parameters, Changes(CommandKind.StepSlot, () => Compare(step, test, parameters, ArgumentRole.ReadWith)),
                    ArgumentRole.ReadWith, field => Sourcing(step, test, parameters, field, ArgumentRole.ReadWith), (field, values) => Rebuilding(step, test, parameters, field, values));

            shape.Lay(row.Slots, reading, named, targets, taking);

            if (value == null)
                return;

            var fields = ComparisonQuestion.Fields(value, Editor.SlotBlocks.Events(_sequence.System, test.Targets), test.Arguments,
                Vocabulary.Terminals(Editor.World, Editor.Blocks(_sequence.System, test.Targets)));
            var plural = shape.IsPlural;
            row.Slots.Add(new ArgumentsSlot(new[] { ComparisonQuestion.Of(test.Relation) }, fields.GetRange(0, 1),
                Changes(CommandKind.StepSlot, () => _stepwork.Relate(step, test, fields[0], plural)), ArgumentRole.Compared, plural));
            var checks = fields.GetRange(1, fields.Count - 1);
            ArgumentsSlot.Each(row.Slots, new[] { test.Value }, checks, Changes(CommandKind.StepSlot, () => Compare(step, test, checks, ArgumentRole.Checked)),
                ArgumentRole.Checked, field => Sourcing(step, test, checks, field, ArgumentRole.Checked));
        }

        /// <summary>Gives the row of a step setting one of the system's states its parts: the state, and what it is set to.</summary>
        void Setting(StepRow row, SetState set)
        {
            var opens = Changes(CommandKind.StepSlot, () => _stepwork.Restate(set, made => Redrawn(made, ArgumentRole.NewValue), Asking));
            row.Slots.Add(new SystemStateSlot(set.State, opens));
            row.Slots.Add(StateValueQuestion.Part(_sequence.System, set.State, set.Expression != null ? Literal.Worked(set.Expression) : set.Value, set.From,
                Changes(CommandKind.StepSlot, () => _stepwork.SetStateTo(set, () => Chip(set, ArgumentRole.NewValue), Asking)),
                Changes(CommandKind.StepSlot, () => _stepwork.SetStateTo(set, () => Chip(set, ArgumentRole.NewValue), Asking, true)), ArgumentRole.NewValue));
        }

        /// <summary>
        /// Gives the row of an if, or of a branch, that tests one of the system's states the parts of <paramref name="test" />,
        /// each changing <paramref name="current" />, what the step tests.
        /// </summary>
        void Tested(StepRow row, Step step, BranchTest current, StateTest test)
        {
            var opens = Changes(CommandKind.StepSlot, () => _stepwork.Restate(step, current, test, made => Redrawn(made, ArgumentRole.Checked), Asking));
            row.Slots.Add(new SystemStateSlot(test.State, opens) { Sources = Changes(CommandKind.StepSlot, () => _stepwork.EditTest(step, current, OpeningColumn.Sources)), SourcesAsk = SourceQuestion.Condition });
            row.Slots.Add(new ArgumentsSlot(new[] { ComparisonQuestion.Of(test.Relation) }, ComparisonQuestion.StateFields(_sequence.System.FindState(test.State)?.IsOrdered == true),
                Changes(CommandKind.StepSlot, () => _stepwork.RelateState(step, current, test)), ArgumentRole.Compared));
            row.Slots.Add(StateValueQuestion.Part(_sequence.System, test.State, test.Value, test.Other,
                Changes(CommandKind.StepSlot, () => _stepwork.CompareState(step, current, test, () => Chip(step, ArgumentRole.Checked), Asking, false)),
                Changes(CommandKind.StepSlot, () => _stepwork.CompareState(step, current, test, () => Chip(step, ArgumentRole.Checked), Asking, true)), ArgumentRole.Checked));
        }

        /// <summary>A row for a step, whose opening words explain their term with the codex's page on it.</summary>
        StepRow Row()
        {
            var row = new StepRow();
            row.Explain(Editor.Codex);
            return row;
        }

        /// <summary>The codex page the words a step of <paramref name="kind" /> opens with are the term of, where no row above on the screen links that page; null otherwise.</summary>
        string Term(StepKind kind)
        {
            string page;
            switch (kind)
            {
                case StepKind.If:
                    page = CodexPages.If;
                    break;
                case StepKind.OtherwiseIf:
                case StepKind.Otherwise:
                    page = CodexPages.Branch;
                    break;
                case StepKind.Wait:
                    page = CodexPages.Delay;
                    break;
                case StepKind.Set:
                    page = CodexPages.Set;
                    break;
                case StepKind.Await:
                    page = CodexPages.Await;
                    break;
                case StepKind.Abort:
                    page = CodexPages.Abort;
                    break;
                case StepKind.Catch:
                    page = CodexPages.Catch;
                    break;
                case StepKind.Finally:
                    page = CodexPages.Finally;
                    break;
                case StepKind.Run:
                case StepKind.Stop:
                    page = CodexPages.RunAndStop;
                    break;
                default:
                    return null;
            }

            return _termed.Add(page) ? page : null;
        }

        static StepKind Kind(Step step)
        {
            if (step is Catch)
                return StepKind.Catch;

            if (step is Finally)
                return StepKind.Finally;

            if (step is Wait)
                return StepKind.Wait;

            if (step is Await)
                return StepKind.Await;

            if (step is Abort)
                return StepKind.Abort;

            var branch = step as Branch;
            if (branch != null)
                return step is If ? StepKind.If : branch.Test == null ? StepKind.Otherwise : StepKind.OtherwiseIf;

            if (step is EndIf)
                return StepKind.End;

            var act = step as Act;
            if (act != null && act.Sets || step is SetState)
                return StepKind.Set;

            var run = step as Run;
            if (run != null)
                return run.Stops ? StepKind.Stop : StepKind.Run;

            return StepKind.Do;
        }

        /// <summary>Adds a wait of a second at <paramref name="at" /> and opens the panel its duration is given in.</summary>
        void AddWait(int at)
        {
            var wait = new Wait(Editor.NewDuration);
            Editor.Do(_sequence, new AddStep(ChangeKind.AddWait, at, wait));
            Open(wait, true);
        }

        /// <summary>
        /// Opens the panel the duration of <paramref name="wait" /> is given in, hung from its chip; the page its expression is built on
        /// where it is one, and the menu of where it comes from where it lasts as long as a state alone, the state marked.
        /// </summary>
        void Open(Wait wait, bool added)
        {
            if (_duration != null)
                _duration.Finish(false);

            if (wait.Expression != null && !(wait.Expression is StateOperand))
            {
                _stepwork.BuildDuration(_sequence.Steps.IndexOf(wait));
                return;
            }

            var now = SettingSources.Given(wait.Setting, wait.Expression);
            if (SettingSources.Choose(Editor, _sequence.System, "duration", now, Literal.Of(wait.Duration), () => Chip<DurationSlot>(wait),
                    built => _stepwork.PutDuration(_sequence.Steps.IndexOf(wait), built), made => _values = made))
                return;

            AskDuration(wait, added);
        }

        /// <summary>Asks under the chip of <paramref name="wait" /> where its duration comes from, the source it has now marked.</summary>
        void Sources(Wait wait)
        {
            if (_duration != null)
                _duration.Finish(false);

            var system = _sequence.System;
            var state = (wait.Expression as StateOperand)?.Name ?? "";
            var setting = wait.Setting ?? "";
            Func<Element> chip = () => Chip<DurationSlot>(wait);
            Action<Literal> last = built => _stepwork.PutDuration(_sequence.Steps.IndexOf(wait), built);
            if (_values != null)
                _values.Finish(true);

            SettingSources.Offer(Editor, system, type => type == "duration", setting,
                (chose, said) =>
                {
                    if (chose.Length == 0)
                        AskDuration(wait, false);
                    else if (chose != setting)
                        last(Literal.Setting(chose));
                },
                () => _values = SettingSources.New(Editor, system, "duration", Literal.Of(wait.Duration), chip, made => last(Literal.Setting(made)), delegate { }),
                () => _stepwork.BuildDuration(_sequence.Steps.IndexOf(wait)), wait.Expression != null,
                SettingSources.Holding(system, "duration"), state, name => last(StateValueQuestion.Of(name)),
                () => _values = SettingSources.NewState(Editor, system, "duration", Literal.Of(wait.Duration), chip, name => last(StateValueQuestion.Of(name)), delegate { }));
        }

        /// <summary>
        /// Opens the panel a duration of its own for <paramref name="wait" /> is given in, hung from its chip, opening on the
        /// starting value of the state it lasts as long as where it lasts as long as one.
        /// </summary>
        void AskDuration(Wait wait, bool added)
        {
            _duration = new DurationQuestion(Editor, _sequence.System, DurationQuestion.Starting(_sequence.System, wait.Setting, StateOperand.Starting(_sequence.System, wait.Expression, wait.Duration)), null, false, () => Chip<DurationSlot>(wait),
                (duration, setting, cancelled) => _stepwork.Closed(wait, duration, setting, added, cancelled),
                () =>
                {
                    var index = _sequence.Steps.IndexOf(wait);
                    _duration.Finish(false);
                    _stepwork.BuildDuration(index);
                },
                state =>
                {
                    var index = _sequence.Steps.IndexOf(wait);
                    _duration.Finish(false);
                    _stepwork.PutDuration(index, StateValueQuestion.Of(state));
                });
            _duration.Hang();
        }

        /// <summary>
        /// Opens the panel the values <paramref name="act" /> gives, asked for by <paramref name="fields" />, are given in, hung
        /// from the part of its row saying them, which are <paramref name="holds" /> to it; the expression page or the page text is
        /// written on where the one value is an expression or such a text, and the selector where a value is chosen on a screen of its own.
        /// Slots it names are left out, since parts of their own give them.
        /// </summary>
        void Give(Act act, List<Field> fields, ArgumentRole holds)
        {
            var given = new List<Literal>();
            var asked = new List<Field>();
            ValuesQuestion.Apart(fields, act.Arguments, ValuesQuestion.Values, asked, given);
            Action<List<Literal>, bool> answered = (values, cancelled) => Answered(act, fields)(ValuesQuestion.Together(fields, act.Arguments, ValuesQuestion.Values, values), cancelled);

            if (ValuesQuestion.Sourced(Editor, _sequence.System, asked, given, () => Chip(act, holds), values => answered(values, false), Asking))
                return;

            if (ValuesQuestion.Opens(Editor, _sequence.System, asked, given, values => _stepwork.Closed(act, ValuesQuestion.Together(fields, act.Arguments, ValuesQuestion.Values, values), false)))
                return;

            if (ValuesQuestion.Chooses(asked, given))
            {
                _stepwork.EditStep(act, OpeningColumn.Arguments);
                return;
            }

            _stepwork.Repaired(act, delegate
            {
                if (ValuesQuestion.Offer(Editor, asked, given, said => answered(FieldSet.Read(said, asked), false)))
                    return;

                if (_values != null)
                    _values.Finish(true);

                _values = new ValuesQuestion(Editor, _sequence.System, asked, given, () => Chip(act, holds), answered);
                _values.Hang();
            });
        }

        /// <summary>
        /// Opens the panel of the advanced options <paramref name="act" /> gives, asked for among <paramref name="fields" />, under
        /// the mark at the end of its row, each under its name, since the mark names none of them.
        /// </summary>
        void Advance(Act act, List<Field> fields)
        {
            var given = new List<Literal>();
            var asked = new List<Field>();
            ValuesQuestion.Apart(fields, act.Arguments, ValuesQuestion.Advanced, asked, given);
            Action<List<Literal>, bool> answered = (values, cancelled) =>
                Answered(act, fields)(ValuesQuestion.Together(fields, act.Arguments, ValuesQuestion.Advanced, values), cancelled);

            _stepwork.Repaired(act, delegate
            {
                if (_values != null)
                    _values.Finish(true);

                _values = new ValuesQuestion(Editor, _sequence.System, asked, given, () => AdvancedMark(act), answered);
                // The mark stands at the right end of its row.
                _values.Window.Edge = PopupEdge.Right;
                _values.Hang();
            });
        }

        /// <summary>The mark the advanced options of <paramref name="step" /> are pressed on, or null where its row is not shown.</summary>
        Element AdvancedMark(Step step)
        {
            return _rows == null || !_keys.Contains(step) ? null : _rows[step].AdvancedMark;
        }

        /// <summary>What closes a question giving the values <paramref name="act" /> gives, asked for by <paramref name="fields" />: given the values it closes on and whether it was put away.</summary>
        Action<List<Literal>, bool> Answered(Act act, List<Field> fields)
        {
            return (values, cancelled) => _stepwork.Closed(act, FieldSet.LeavingOut(values, fields, act.Arguments.Count), cancelled);
        }

        /// <summary>
        /// The press of the link at the end of the part saying the value <paramref name="field" /> asks for, one of the
        /// <paramref name="fields" /> <paramref name="act" /> gives, which are <paramref name="holds" /> to it; null where that value
        /// cannot come from elsewhere.
        /// </summary>
        ICommand Sourcing(Act act, List<Field> fields, Field field, ArgumentRole holds)
        {
            if (!ArgumentsSlot.TakesSource(field))
                return null;

            return Changes(CommandKind.StepSlot, () => _stepwork.Repaired(act, () => ValuesQuestion.Source(Editor, _sequence.System, fields, act.Arguments, field,
                () => Chip(act, holds), Answered(act, fields), Asking)));
        }

        /// <summary>
        /// The press of the link at the end of the part saying the value <paramref name="field" /> asks for, one of the
        /// <paramref name="fields" /> <paramref name="test" />, the test of <paramref name="step" />, takes where they are
        /// <paramref name="holds" /> to it; null where that value cannot come from elsewhere.
        /// </summary>
        ICommand Sourcing(Step step, Comparison test, List<Field> fields, Field field, ArgumentRole holds)
        {
            if (!ArgumentsSlot.TakesSource(field))
                return null;

            return Changes(CommandKind.StepSlot, () =>
            {
                var apply = Retesting(step, test, holds);
                ValuesQuestion.Source(Editor, _sequence.System, fields, Given(test, holds), field, () => Chip(step, holds),
                    (values, cancelled) =>
                    {
                        if (!cancelled)
                            apply(values);
                    }, Asking);
            });
        }

        /// <summary>
        /// The press of the part saying <paramref name="values" /> for the parameter <paramref name="field" /> of
        /// <paramref name="test" />, the test of <paramref name="step" />, one of <paramref name="fields" />, where they are one
        /// expression among several values: the panel giving them, at once on the page the expression is changed on. Null otherwise.
        /// </summary>
        ICommand Rebuilding(Step step, Comparison test, List<Field> fields, Field field, IList<Literal> values)
        {
            if (fields.Count < 2)
                return null;

            if (!ValuesQuestion.IsBuilt(values))
            {
                var choosing = ValuesQuestion.Choosing(Editor, _sequence.System, fields, test.Arguments, field, values, () => Chip(step, ArgumentRole.ReadWith),
                    Retesting(step, test, ArgumentRole.ReadWith), Asking);
                return choosing == null ? null : Changes(CommandKind.StepSlot, choosing);
            }

            return Changes(CommandKind.StepSlot, () =>
            {
                var apply = Retesting(step, test, ArgumentRole.ReadWith);
                ValuesQuestion.Rebuild(Editor, _sequence.System, fields, test.Arguments, field, () => Chip(step, ArgumentRole.ReadWith),
                    (built, cancelled) =>
                    {
                        if (!cancelled)
                            apply(built);
                    }, Asking);
            });
        }

        /// <summary>What <paramref name="test" /> takes where its values are <paramref name="holds" /> to it: what it compares with where they are checked, what it reads with otherwise.</summary>
        static IList<Literal> Given(Comparison test, ArgumentRole holds) => holds == ArgumentRole.Checked ? new[] { test.Value } : test.Arguments;

        /// <summary>What changes <paramref name="test" />, the test of <paramref name="step" />, as one edit to take the values given where they are <paramref name="holds" /> to it.</summary>
        Action<List<Literal>> Retesting(Step step, Comparison test, ArgumentRole holds)
        {
            var checks = holds == ArgumentRole.Checked;
            return values =>
            {
                var now = test.Copy();
                ComparisonQuestion.Give(now.Arguments, values, checks, value => now.Value = value);
                _stepwork.Retest(step, test, now);
            };
        }

        /// <summary>
        /// Opens the panel the values <paramref name="test" />, the test of <paramref name="step" />, takes are given in, asked
        /// for by <paramref name="fields" />: what it compares with where they are <paramref name="holds" />
        /// <see cref="ArgumentRole.Checked" />, what it reads with otherwise; hung from the part saying them, and changing the test
        /// as one edit as it closes. The expression page or the page text is written on where the one value is an expression or such a text, and the selector where a value is chosen on a screen of its own.
        /// </summary>
        void Compare(Step step, Comparison test, List<Field> fields, ArgumentRole holds)
        {
            var given = Given(test, holds);
            var apply = Retesting(step, test, holds);
            if (ValuesQuestion.Sourced(Editor, _sequence.System, fields, given, () => Chip(step, holds), apply, Asking))
                return;

            if (ValuesQuestion.Opens(Editor, _sequence.System, fields, given, apply))
                return;

            if (ValuesQuestion.Chooses(fields, given))
            {
                _stepwork.EditTest(step, test, OpeningColumn.Arguments);
                return;
            }

            Action<List<Literal>, bool> answered = (values, cancelled) =>
            {
                if (!cancelled)
                    apply(values);
            };
            if (ValuesQuestion.Offer(Editor, fields, given, said => answered(FieldSet.Read(said, fields), false)))
                return;

            if (_values != null)
                _values.Finish(true);

            _values = new ValuesQuestion(Editor, _sequence.System, fields, given, () => Chip(step, holds), answered);
            _values.Hang();
        }

        /// <summary>
        /// The press of the message of <paramref name="abort" /> where it comes from elsewhere: the page an expression is built on,
        /// or the other settings or states that hold text where a setting or a state alone gives it. Null for a message of its own.
        /// </summary>
        ICommand Saying(Abort abort)
        {
            if (abort.Expression != null && !(abort.Expression is StateOperand))
                return Changes(CommandKind.StepSlot, () => Rebuild(abort));

            var now = SettingSources.Given(abort.Setting, abort.Expression);
            if (!now.IsSetting && !now.IsExpression)
                return null;

            return Changes(CommandKind.StepSlot, () => SettingSources.Choose(Editor, _sequence.System, "text", now, Literal.Of(""), () => Chip<ArgumentsSlot>(abort),
                said => _stepwork.Closed(abort, "", said.IsSetting ? said.Text : "", said.IsExpression ? said.Tree : null, abort.Level, false), Asking));
        }

        /// <summary>
        /// The press of the level of <paramref name="abort" />, asked for by <paramref name="field" /> and said as <paramref name="values" />:
        /// the levels offered under it, its own marked, the one chosen given to the abort as one edit.
        /// </summary>
        ICommand Leveling(Abort abort, Field field, IList<Literal> values)
        {
            var fields = new[] { field };
            return Changes(CommandKind.StepSlot, () => ValuesQuestion.Offer(Editor, fields, values,
                said => _stepwork.Closed(abort, abort.Message, abort.Setting, abort.Expression, SentenceText.AbortLevelOf(FieldSet.Read(said, fields)[0].Text), false)));
        }

        /// <summary>Opens the panel what <paramref name="abort" /> says is given in, and at once the page the expression its message holds is changed on.</summary>
        void Rebuild(Abort abort)
        {
            Open(abort);
            _abort.Rebuild();
        }

        /// <summary>Opens the panel what <paramref name="abort" /> says is given in, asking at once where its message comes from.</summary>
        void Source(Abort abort)
        {
            Open(abort);
            _abort.Form.MarkOf(0)?.Command?.Execute();
        }

        /// <summary>Opens the panel what <paramref name="abort" /> says is given in, hung from the part of its row saying it.</summary>
        void Open(Abort abort)
        {
            if (_abort != null)
                _abort.Finish(false);

            _abort = new AbortQuestion(Editor, _sequence.System, abort, () => Chip<ArgumentsSlot>(abort),
                (message, setting, expression, level, cancelled) => _stepwork.Closed(abort, message, setting, expression, level, cancelled));
            _abort.Hang();
        }

        /// <summary>Holds <paramref name="question" />, a panel just opened on a value, in place of any other, to hang until it closes.</summary>
        void Asking(PartQuestion question)
        {
            if (_values != null && _values != question)
                _values.Finish(true);

            _values = question;
        }

        /// <summary>The places the row at <paramref name="from" /> may land, counted among the rows it does not carry.</summary>
        IList<int> Landings(int from)
        {
            if (from < 0 || from >= _keys.Count)
                return null;

            if (!(_keys[from] is Else))
                return DropPlaces(from);

            var open = _sequence.OpenOf(_shown[from]);
            var branches = _sequence.Branches(open);
            var otherwise = _sequence.Otherwise(open);
            var end = _sequence.EndOf(open);
            var span = _rows[_keys[from]].DraggedWithCount + 1;
            var allowed = new List<int>();
            for (var r = 0; r < _keys.Count; r++)
            {
                if (r >= from && r < from + span || !(_keys[r] is Step))
                    continue;

                var line = _shown[r];
                if (!branches.Contains(line) && (line != end || otherwise >= 0))
                    continue;

                allowed.Add(r < from ? r : r - span);
                if (line == otherwise)
                    break;
            }

            return allowed;
        }

        /// <summary>Every gap between the rows the row at <paramref name="from" /> does not carry, but the one just under the end of a branch.</summary>
        List<int> DropPlaces(int from)
        {
            var span = _rows[_keys[from]].DraggedWithCount + 1;
            var gaps = new List<int>();
            var above = 0;
            object last = null;
            for (var r = 0; r <= _keys.Count; r++)
            {
                if (r < _keys.Count && r >= from && r < from + span)
                    continue;

                if (last == null || last is Step)
                    gaps.Add(above);

                if (r == _keys.Count)
                    break;

                last = _keys[r];
                above++;
            }

            return gaps;
        }

        /// <summary>Moves the dragged branch row at <paramref name="from" /> to the place in its if it was dropped.</summary>
        void Reorder(int from, int to)
        {
            var line = _shown[from];
            var open = _sequence.OpenOf(line);
            var last = from + _rows[_keys[from]].DraggedWithCount;
            var others = _shown.Count - (last - from + 1);
            if (open < 0 || to < 0 || to > others)
                return;

            var before = to == others ? _sequence.Steps.Count : _shown[to < from ? to : to + last - from + 1];

            var branches = _sequence.Branches(open);
            var target = before == _sequence.EndOf(open) ? branches.Count : branches.IndexOf(before);
            if (target < 0)
                return;

            var source = branches.IndexOf(line);
            if (target > source)
                target--;

            var limit = _sequence.Otherwise(open) >= 0 ? branches.Count - 2 : branches.Count - 1;
            if (target > limit || target == source)
                return;

            Editor.Do(_sequence, new MoveBranch(open, source, target));
        }

        /// <summary>Moves the dragged row, with the rows it carries, to the place among the other rows given by <paramref name="to" />.</summary>
        void Move(int from, int to)
        {
            if (from < 0 || from >= _shown.Count || to == from)
                return;

            if (_keys[from] is Else)
            {
                Reorder(from, to);
                return;
            }

            var last = from + _rows[_keys[from]].DraggedWithCount;
            var others = _shown.Count - (last - from + 1);
            if (last >= _shown.Count || to < 0 || to > others)
                return;

            var start = _shown[from];
            var count = _shown[last] + 1 - start;

            var before = to == others ? _sequence.Steps.Count : _shown[to < from ? to : to + last - from + 1];
            var landing = before > start ? before - count : before;

            Editor.Do(_sequence, new MoveStep(start, landing, count));
        }
    }
}
