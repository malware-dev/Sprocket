using Sprocket.Host.SpaceEngineers.Features.Expressions;
using Sprocket.Host.SpaceEngineers.Features.Selector;
using Sprocket.Host.SpaceEngineers.Features.Triggers;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Running;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Shell;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Tips;
using System;
using System.Collections.Generic;
using System.Text;
using Lumel;
using Lumel.Controls;
using Lumel.Input;
using Lumel.Layout;

namespace Sprocket.Host.SpaceEngineers.Features.States
{
    /// <summary>
    /// One of a logic system's states and a value for it, side by side: the states, then what the state is set to or how it
    /// compares and with what, then, for a trigger, what it does. A new state can be made here, named and given the value it
    /// starts at as on the State tab, and a new type for it, named and given its choices as on the State tab.
    /// </summary>
    public sealed class StatePage : EditorPage
    {
        // The row that makes a new state, keyed apart from every state's name, which never holds this character.
        const string NewRow = "\u0000";

        readonly AutomationSystem _system;
        readonly string _lead;
        readonly bool _sets;
        readonly OutcomeColumn _aim;
        readonly Action<StateTest, NewState> _done;
        readonly List<string> _keys = new List<string>();

        string _state;
        bool _making;
        bool _opensNew;
        string _word;
        Literal _held;

        // The type of the state the calculation held was built for: a choice of one type is no choice of another.
        string _heldFor;

        // The title its heading was last said in, in pieces.
        string _titled;
        string _setting;
        ValuesQuestion _makingSetting;
        Relation _relation;
        string _valueAsked;
        PickStrip _strip;
        StageColumn _states;
        StageColumn _define;
        StageColumn _value;
        StageColumn _does;
        KeyedChildren<string, PickRow> _rows;
        NewStateForm _newState;
        FieldSet _form;
        List<Field> _asking;
        ICommand _finish;

        /// <summary>
        /// The states of <paramref name="system" />, opened on <paramref name="start" /> where there is one, its sentence led by
        /// <paramref name="lead" />, asking what the state is set to where <paramref name="sets" /> says so and how it compares
        /// otherwise, then what a trigger does in <paramref name="aim" /> where it is not null; hands what is chosen to
        /// <paramref name="done" />, a set as the test it makes hold, with the state and type made here where they were, and null
        /// otherwise.
        /// </summary>
        public StatePage(SprocketEditor editor, AutomationSystem system, string lead, bool sets, StateTest start, OutcomeColumn aim,
            Action<StateTest, NewState> done) : base(editor)
        {
            _system = system;
            _lead = lead;
            _sets = sets;
            _aim = aim;
            _done = done;
            _state = start?.State ?? "";
            _relation = start?.Relation ?? Relation.Is;
            var state = system.FindState(_state);
            var other = start?.Other ?? "";
            _held = other.Length != 0 ? StateValueQuestion.Of(other) : start != null && start.Value.IsExpression ? start.Value : default(Literal);
            _heldFor = state?.Type ?? "";
            _setting = start != null && other.Length == 0 && start.Value.IsSetting ? start.Value.Text : "";
            _word = start == null || state == null || _held.IsExpression || _setting.Length != 0 ? "" : SettingPanel.Shown(state.Type, start.Value).Said;

            if (aim == null)
                return;

            aim.MovesOn = delegate
            {
                if (_finish != null && CanPrimary)
                    _finish.Execute();
            };
        }

        /// <inheritdoc />
        public override void Heading(List<HeadingPart> parts)
        {
            _titled = null;
            base.Heading(parts);
        }

        /// <inheritdoc />
        /// <remarks>The state's name, and a setting or a state the value comes from, are said on their pills, as a sentence says them.</remarks>
        public override void RefreshHeading(List<HeadingPart> parts)
        {
            base.RefreshHeading(parts);
            if (parts.Count == 0 || parts[0].Text == _titled)
                return;

            _titled = parts[0].Text;
            var state = Chosen;
            parts[0].Pieces = state == null || state.Name.Length == 0 ? null : TitlePieces();
        }

        /// <summary>The title in pieces, each name in it on its pill once a state is chosen.</summary>
        List<Mention> TitlePieces()
        {
            var said = SentenceText.Capitalised(_lead);
            var state = Chosen;
            if (state == null)
                return new List<Mention> { new Mention($"{said} {SentenceText.Empty}", null) };

            var pieces = new List<Mention>
            {
                new Mention(said + " ", null),
                state.Name.Length == 0 ? new Mention(SentenceText.Empty, null) : Mention.Name(state.Name, Symbols.State)
            };
            var joined = _sets ? " to " : $" {ComparisonQuestion.Said(Relating)} ";
            var held = Held;
            if (held.IsExpression)
            {
                pieces.Add(new Mention(joined, null));
                pieces.AddRange(ExpressionShown.Pieces(Editor, _system, held.Tree));
            }
            else if (Setting.Length != 0)
            {
                pieces.Add(new Mention(joined, null));
                pieces.Add(Mention.Name(Setting, Symbols.Setting));
            }
            else
                pieces.Add(new Mention(joined + (Word.Length == 0 ? SentenceText.Empty : Word), null));

            return pieces;
        }

        /// <inheritdoc />
        public override string Title
        {
            get
            {
                var title = new StringBuilder();
                foreach (var piece in TitlePieces())
                    title.Append(piece.Text);

                return title.ToString();
            }
        }

        /// <inheritdoc />
        public override bool Asks => true;

        /// <inheritdoc />
        public override string PrimaryText => Editor.Texts.ChromeDone;

        /// <inheritdoc />
        public override bool CanPrimary => Chosen != null && Why.Length == 0 && (Word.Length != 0 || Held.IsExpression || Setting.Length != 0)
            && (_aim == null || _aim.Chosen);

        /// <inheritdoc />
        public override string PrimaryAbout => "";

        /// <inheritdoc />
        public override string PrimaryWaits => Editor.Texts.Codex.PickDoneFirst;

        /// <inheritdoc />
        public override bool ScrollsItself => true;

        /// <summary>The strip the pick is drawn in.</summary>
        public PickStrip Strip => _strip;

        /// <summary>Where a new state's name and type, and a new type's name, are given, once the page is built.</summary>
        public FieldSet Head => _newState.Head;

        /// <summary>The choices of the type being made for a new state, one chip each by name, once one is.</summary>
        public KeyedChildren<string, Chip> Choices => _newState.Choices;

        /// <summary>The button that adds a choice to the type being made.</summary>
        public Button AddChoice => _newState.AddChoice;

        /// <summary>Where a new state's starting value is given, once the page is built.</summary>
        public FieldSet Starts => _newState.Starts;

        /// <summary>Where the value of the state chosen is given, once the page is built.</summary>
        public FieldSet Form => _form;

        /// <summary>
        /// The state chosen, or null while none is: one of the system's, or the one being made, as its name and start now stand.
        /// </summary>
        State Chosen
        {
            get
            {
                return _making ? _newState.State : _system.FindState(_state);
            }
        }

        /// <summary>The type being made, where the state being made holds it, or null.</summary>
        DeclaredType TypeMade => _making ? _newState.TypeMade : null;

        /// <summary>Why what is being made cannot be added as it stands: a name taken or missing, for the state or its type; empty where it can.</summary>
        string Why => _making ? _newState.Why : "";

        /// <summary>Where the value's field stands among those asked: after how the state compares, where it is tested.</summary>
        int ValueAt => _sets ? 0 : 1;

        /// <summary>The word the value is given in: what its field holds, once it is asked.</summary>
        string Word => _asking == null ? _word : Held.IsExpression ? "" : _form.Fields[ValueAt].Text ?? "";

        /// <summary>The calculation the value is given by, while the field still says it and the state chosen can hold what it comes to; none otherwise.</summary>
        Literal Held => _asking == null ? (Takes(Chosen) ? _held : default(Literal)) : _form.HeldAt(ValueAt);

        /// <summary>The setting the value is given by, while the state chosen can hold what it holds; empty otherwise.</summary>
        string Setting => _asking == null ? (Fits(Chosen, _setting) ? _setting : "") : _form.SettingAt(ValueAt);

        /// <summary>How the state is compared: what the first field holds, once it is asked.</summary>
        Relation Relating
        {
            get
            {
                if (_sets || _asking == null)
                    return _relation;

                return ComparisonQuestion.Read(Literal.Name(_asking[0].Meaning(_form.Fields[0].Text ?? "")));
            }
        }

        /// <inheritdoc />
        public override void Primary()
        {
            var state = Chosen;
            var held = Held;
            var setting = Setting;
            var value = setting.Length != 0 ? Literal.Setting(setting) : default(Literal);
            if (state == null || Why.Length != 0
                || !held.IsExpression && setting.Length == 0 && !StateValueQuestion.Read(_system, state, Word, out value, TypeMade))
                return;

            // The value of another state alone is stored as that state's name, as a program reads it.
            var other = SettingSources.Taken(held);
            var test = new StateTest { State = state.Name, Relation = Relating, Value = other.Length != 0 ? default(Literal) : held.IsExpression ? held : value, Other = other };
            Editor.MakeWithNext(this, _system);
            _done(test, _making ? new NewState(state, TypeMade) : null);
        }

        /// <inheritdoc />
        /// <remarks>A state and a value both chosen are handed on as Done would; anything less has nothing to hand on.</remarks>
        public override void StoreUnfinished()
        {
            if (CanPrimary)
                Primary();
        }

        /// <inheritdoc />
        public override void Build()
        {
            var texts = Editor.Texts;
            if (_strip == null)
            {
                _strip = new PickStrip(texts);
                _finish = Editor.Act(CommandKind.Primary, Primary);

                _states = new StageColumn(_strip.Width, false, null, texts);
                _states.Title = texts.PickStates;
                _states.TitleTerm = CodexPages.LogicSystemStates;
                _states.Explain(Editor.Codex);

                _rows = new KeyedChildren<string, PickRow>(_states.Rows, Row);

                _define = new StageColumn(_strip.Width, false, null, texts);
                _define.Title = texts.PickNewStateHeading;
                _value = new StageColumn(_strip.Width, false, null, texts);
                _value.Title = _sets ? texts.PickStateSetTo : _aim == null ? texts.PickStateCheck : texts.PickStateWatch;
                _newState = new NewStateForm(Editor, _system, () => Editor.Current == this);
                _newState.TypeChanged += type =>
                {
                    // What the step sets belongs to the type before; an on or off state holds the off its switch shows.
                    _word = type.Length == 0 ? Literal.Of(false).Said : "";
                    _asking = null;
                };
                _newState.ChoiceRenamed += (was, now) =>
                {
                    if (_word == was)
                        _word = now;
                };
                _form = new FieldSet { Placement = Flex.Grow };
                _form.Edited += Edited;
                _form.Sourcing += Source;
                _form.Expressing += at =>
                {
                    var chosen = Chosen;
                    if (Editor.Current == this && chosen != null)
                        SettingSources.Build(Editor, _system, _form, at, SettingType(chosen), made: Unmade(chosen));
                };
                _form.Submitted += delegate
                {
                    if (_finish != null && CanPrimary)
                        _finish.Execute();
                };

                _define.Options.Add(_newState);
                _value.Options.Add(_form);

                if (_aim != null)
                {
                    _does = new StageColumn(_strip.Width, false, null, texts);
                    _does.Title = texts.PickWhatItDoes;
                }
            }

            if (_opensNew)
            {
                _opensNew = false;
                Choose(NewRow);
            }

            // The columns are laid again on every build: the new state's comes and goes with it.
            _strip.Clear();
            _strip.Add(_states);
            if (_making)
                _strip.Add(_define);

            _strip.Add(_value);
            if (_does != null)
                _strip.Add(_does);

            _strip.ShowsArguments = false;

            FillStates();
            FillValue();
            if (_aim != null)
                _aim.Fill(_does);

            _strip.Show();
        }

        /// <summary>Opens on a new state being made, rather than on the state it was given.</summary>
        public void OpensNew()
        {
            _opensNew = true;
        }

        /// <inheritdoc />
        public override void Refresh()
        {
            _strip.Tick();
            _makingSetting?.Hang();
        }

        /// <summary>The strip of the pick.</summary>
        protected override Element CreateView()
        {
            return _strip.View;
        }

        /// <summary>A row for the state <paramref name="key" /> names, or for a new one, choosing it when pressed and going on when pressed twice.</summary>
        PickRow Row(string key)
        {
            var row = new PickRow { Mark = Symbols.State };
            row.Picked += delegate(HeldModifier held, int presses)
            {
                var choose = Editor.Act(CommandKind.PickChoice, () => Choose(key));
                if (choose == null)
                    return;

                choose.Execute();
                if (presses > 1 && _finish != null && CanPrimary)
                    _finish.Execute();
            };
            return row;
        }

        /// <summary>Chooses the state <paramref name="key" /> names, or a new one, keeping the value where the state takes it too.</summary>
        void Choose(string key)
        {
            var making = key == NewRow;
            if (making == _making && (making || key == _state))
                return;

            Keep();
            _making = making;
            _state = making ? "" : key;
            if (making)
                _newState.Begin();

            var state = Chosen;
            if (state != null && !state.IsBuiltIn && !StateValueQuestion.Words(_system, state, TypeMade).Contains(_word))
                _word = "";

            // A switch always shows one of its two words, so an on or off state holds the one it will show: off.
            if (state != null && state.IsFlag && _word.Length == 0 && !_held.IsExpression)
                _word = Literal.Of(false).Said;

            // The value's fields belong to the state chosen before until the page is built again, so what they hold is let go.
            _asking = null;

            Editor.Invalidate();
        }

        /// <summary>Takes the calculation the field still says into the page's own, or lets it go where the field says something else.</summary>
        void Hold()
        {
            if (_asking == null)
                return;

            _held = _form.HeldAt(ValueAt);
            _heldFor = Chosen?.Type ?? "";
            _setting = _form.SettingAt(ValueAt);
        }

        /// <summary>The type a setting giving the value of <paramref name="state" /> holds, as the language names it.</summary>
        static string SettingType(State state)
        {
            return state.IsFlag ? "flag" : state.Type;
        }

        /// <summary>Whether the setting <paramref name="setting" /> of the system can give the value of <paramref name="state" />.</summary>
        bool Fits(State state, string setting)
        {
            var part = setting.Length == 0 || state == null ? null : Editor.SettingNamed(_system, setting);
            return part != null && part.IsSetting && SettingTypes.Fits(SettingType(state), part.Setting);
        }

        /// <summary>
        /// Asks under <paramref name="mark" /> where the value of the state chosen comes from: a fixed value, a setting of the
        /// system that holds what the state holds, a new setting, the value of another state that holds the same, or an expression.
        /// </summary>
        void Source(int at, Element mark)
        {
            var state = Chosen;
            if (Editor.Current != this || state == null)
                return;

            var type = SettingType(state);
            // A value not given yet gives a new setting no default.
            Literal start;
            if (!StateValueQuestion.Read(_system, state, _form.ValueAt(at), out start, TypeMade))
                start = Literal.Of("");

            SettingSources.Offer(Editor, _system, kind => SettingTypes.Fits(type, kind), _form.SettingAt(at),
                (setting, said) => _form.Choose(at, setting, said),
                () => _makingSetting = SettingSources.New(Editor, _system, type, start, () => mark,
                    made => _form.Choose(at, made, SettingSources.Default(Editor, _system, made)), () => _makingSetting = null),
                () => SettingSources.Build(Editor, _system, _form, at, type, made: Unmade(state)), _form.HeldAt(at).IsExpression,
                StateValueQuestion.Others(_system, state), SettingSources.Taken(_form.HeldAt(at)),
                name => SettingSources.Put(Editor, _system, _form, at, StateValueQuestion.Of(name)),
                () => _makingSetting = SettingSources.NewState(Editor, _system, type, start, () => mark,
                    name => SettingSources.Put(Editor, _system, _form, at, StateValueQuestion.Of(name)), () => _makingSetting = null));
        }

        /// <summary><paramref name="state" /> where it is being made here and the system does not have it yet, or null.</summary>
        State Unmade(State state)
        {
            return state != null && _system.FindState(state.Name) == null ? state : null;
        }

        /// <summary>Whether <paramref name="state" /> can hold what the calculation held comes to.</summary>
        bool Takes(State state)
        {
            if (!_held.IsExpression || state == null)
                return false;

            var taken = SettingSources.Taken(_held);
            if (taken.Length != 0)
                return StateValueQuestion.Others(_system, state).Contains(taken);

            if (state.IsChoice)
                return state.Type == _heldFor;

            ValueKind? kind;
            var types = new ExpressionTypes(_system, Editor.StandIn(_system), Editor.Runner.Bindings, Unmade(state));
            return _held.Tree.TypeOf(types, out kind) && kind != null && State.Takes(state.Kind, kind.Value);
        }

        /// <summary>Takes what the fields hold into the page's own, before they are asked again for another state.</summary>
        void Keep()
        {
            Hold();
            _word = Word;
            _relation = Relating;
            _newState.Keep();
        }

        /// <summary>Lists the system's states, the one chosen lit, each with what it holds under its name, then the row that makes a new one.</summary>
        void FillStates()
        {
            _keys.Clear();
            foreach (var state in _system.States)
                _keys.Add(state.Name);

            _keys.Add(NewRow);
            _rows.Show(_keys);
            foreach (var state in _system.States)
            {
                var row = _rows[state.Name];
                row.Text = state.Name;
                row.Secondary = StateValueQuestion.Holding(Editor.Texts, state.Type);
                row.IsChosen = !_making && state.Name == _state;
                row.Show();
            }

            var made = _rows[NewRow];
            made.Text = Editor.Texts.PickNewState;
            made.IsChosen = _making;
            made.Show();

            _states.ShowEmpty();
        }

        /// <summary>
        /// Asks for the value of the state chosen, headed by its name; for a new state its name and start first, and the type
        /// being made for it where it holds that. Each part is asked again only when what it asks for changes.
        /// </summary>
        void FillValue()
        {
            var state = Chosen;
            var texts = Editor.Texts;
            _define.Note = Why;
            _form.IsVisible = state != null;
            _define.ShowEmpty();
            _value.ShowEmpty();

            if (_making)
                _newState.Fill();

            var made = TypeMade;
            var asked = state == null ? "" : _making ? NewRow + state.Type + (made == null ? "" : made.Name + "|" + string.Join("|", made.Choices)) : state.Name;
            if (asked == _valueAsked)
                return;

            if (_valueAsked != null)
            {
                Hold();
                _word = Word;
                _relation = Relating;
            }

            _valueAsked = asked;
            _asking = null;
            if (state == null)
                return;

            var filled = new List<string>();
            if (!_sets)
                filled.Add(ComparisonQuestion.Said(_relation));

            filled.Add((state.IsBuiltIn || StateValueQuestion.Words(_system, state, made).Contains(_word)) ? _word : "");
            var asking = StateValueQuestion.Fields(texts, _system, state, !_sets, made);

            // A switch always shows one of its two words, so it holds the one it shows: off, until it is flipped.
            if (asking[ValueAt].IsOnOff && filled[ValueAt].Length == 0)
                filled[ValueAt] = Literal.Of(false).Said;

            // The value may come from where it may on the step's row: another state of its type, an expression, and in a blueprint
            // a setting; but not while its type is still being made, which nothing else holds yet.
            var value = asking[ValueAt];
            _asking = asking;
            _form.Sourced = made == null ? field => field.Name == value.Name : (Func<Field, bool>)null;
            _form.Show(_asking, filled, null, texts);
            if (Takes(state))
                _form.Hold(ValueAt, _held, ExpressionShown.Of(Editor, _system, _held.Tree), ExpressionShown.Pieces(Editor, _system, _held.Tree));
            else if (Fits(state, _setting))
                _form.Choose(ValueAt, _setting, SettingSources.Default(Editor, _system, _setting));

        }

        /// <summary>Says again what the pick has come to, as the value's fields change.</summary>
        void Edited()
        {
            if (Editor.Current != this || _asking == null)
                return;

            Editor.Invalidate();
        }
    }
}
