using Sprocket.Host.SpaceEngineers.Features.Expressions;
using Sprocket.Host.SpaceEngineers.Features.Selector;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Shell;
using System;
using Lumel;
using Lumel.Input;

namespace Sprocket.Host.SpaceEngineers.Features.Triggers
{
    /// <summary>How often a trigger on a timer fires, and what it then does, side by side.</summary>
    public sealed class TimerPage : EditorPage
    {
        readonly AutomationSystem _system;
        readonly OutcomeColumn _aim;
        readonly Action<Duration, string, Expression> _done;
        readonly Duration _start;

        PickStrip _strip;
        StageColumn _rates;
        StageColumn _does;
        DurationPanel _rate;
        ICommand _finish;
        ValuesQuestion _making;

        /// <summary>
        /// Opens on <paramref name="start" />, and hands <paramref name="done" /> the rate given: a duration of its own, and where it
        /// comes from elsewhere in <paramref name="system" />, the setting giving it or the expression it is worked out from.
        /// </summary>
        public TimerPage(SprocketEditor editor, AutomationSystem system, Duration start, OutcomeColumn aim, Action<Duration, string, Expression> done)
            : base(editor)
        {
            _system = system;
            _start = start;
            _aim = aim;
            aim.MovesOn = delegate
            {
                if (_finish != null && CanPrimary)
                    _finish.Execute();
            };
            _done = done;
        }

        /// <inheritdoc />
        public override string Title => Editor.Texts.PickHowOftenQuestion;

        /// <inheritdoc />
        public override bool Asks => true;

        /// <inheritdoc />
        public override string PrimaryText => Editor.Texts.ChromeDone;

        /// <inheritdoc />
        public override bool CanPrimary => (_rate == null || _rate.Duration.HasValue || _rate.Setting.Length != 0 || _rate.Held.IsExpression) && _aim.Chosen;

        /// <inheritdoc />
        public override string PrimaryAbout => "";

        /// <inheritdoc />
        public override string PrimaryWaits => Editor.Texts.Codex.PickDoneFirst;

        /// <inheritdoc />
        public override bool ScrollsItself => true;

        /// <summary>The strip the pick is drawn in.</summary>
        public PickStrip Strip => _strip;

        /// <summary>The panel the rate is given in, once the page is built.</summary>
        public DurationPanel Rate => _rate;

        /// <summary>The panel a new setting giving the rate is asked for in, while it is open.</summary>
        public ValuesQuestion Making => _making;

        /// <inheritdoc />
        public override void Primary()
        {
            if (_rate == null)
            {
                _done(_start, "", null);
                return;
            }

            var held = _rate.Held;
            Editor.MakeWithNext(this, _system);
            _done(_rate.Duration ?? _start, _rate.Setting, held.IsExpression ? held.Tree : null);
        }

        /// <inheritdoc />
        /// <remarks>A rate given is handed on as Done would; none given has nothing to hand on.</remarks>
        public override void StoreUnfinished()
        {
            if (CanPrimary)
                Primary();
        }

        /// <inheritdoc />
        public override void Build()
        {
            if (_strip == null)
            {
                _strip = new PickStrip(Editor.Texts);
                _finish = Editor.Act(CommandKind.Primary, Primary);

                _rates = new StageColumn(_strip.Width, false, null, Editor.Texts);
                _rates.Title = Editor.Texts.PickHowOften;
                _rate = new DurationPanel(Editor.Texts, Editor.Input, _start) { Cautions = true, Sourced = _system != null };
                _rate.Switched += Editor.Prefer;
                _rate.Sourcing += Source;
                _rate.Expressing += () => Build(_rate.Held);
                _rate.Submitted += delegate
                {
                    if (_finish != null && CanPrimary)
                        _finish.Execute();
                };
                _rates.Options.Add(_rate);

                _does = new StageColumn(_strip.Width, false, null, Editor.Texts);
                _does.Title = Editor.Texts.PickWhatItDoes;
            }

            if (_strip.Stages.Count == 0)
            {
                _strip.Add(_rates);
                _strip.Add(_does);
            }

            _strip.ShowsArguments = false;

            _rates.ShowEmpty();
            _aim.Fill(_does);

            _strip.Show();
        }

        /// <inheritdoc />
        public override void Refresh()
        {
            _strip.Tick();
            _making?.Hang();
        }

        /// <summary>The strip of the pick.</summary>
        protected override Element CreateView()
        {
            return _strip;
        }

        /// <summary>
        /// Asks under <paramref name="mark" /> where the rate comes from, as a wait's duration is asked: a duration of its own, a setting
        /// holding a duration or a new one, another state holding a duration, or an expression.
        /// </summary>
        void Source(Element mark)
        {
            if (Editor.Current != this)
                return;

            SettingSources.Offer(Editor, _system, type => type == "duration", _rate.Setting, _rate.Choose,
                () => _making = SettingSources.New(Editor, _system, "duration", Literal.Of(_rate.Duration ?? _start), () => mark,
                    made => _rate.Choose(made, SettingSources.Default(Editor, _system, made)), () => _making = null),
                () => Build(_rate.Setting.Length != 0 ? Literal.Setting(_rate.Setting) : Literal.Of(_rate.Duration ?? _start)), _rate.Held.IsExpression,
                SettingSources.Holding(_system, "duration"), SettingSources.Taken(_rate.Held), state => Hold(Literal.Worked(new StateOperand(state))),
                () => _making = SettingSources.NewState(Editor, _system, "duration", Literal.Of(_rate.Duration ?? _start), () => mark,
                    state => Hold(Literal.Worked(new StateOperand(state))), () => _making = null));
        }

        /// <summary>Opens the page the rate is built on as an expression, from <paramref name="start" />, and has the rate be what it is done with.</summary>
        void Build(Literal start)
        {
            Editor.Push(new ExpressionPage(Editor, _system, "duration", "", start, Hold));
        }

        /// <summary>Has the rate be <paramref name="built" />: an expression held in the duration's place, a setting, or a duration of its own.</summary>
        void Hold(Literal built)
        {
            if (built.IsExpression)
                _rate.Hold(built, ExpressionShown.Pieces(Editor, _system, built.Tree));
            else if (built.IsSetting)
                _rate.Choose(built.Text, SettingSources.Default(Editor, _system, built.Text));
            else
                _rate.Put(built.Duration);
        }
    }
}
