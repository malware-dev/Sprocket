using Sprocket.Host.SpaceEngineers.Features.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using System;
using Lumel;
using Lumel.Controls;
using Lumel.Input;
using Lumel.Layout;
using Lumel.Windows;

namespace Sprocket.Host.SpaceEngineers.Features.Sequences
{
    /// <summary>What an abort says and the level it shows at, given in a panel hung from the part of its sentence that says them.</summary>
    /// <remarks>
    /// Answered once, as it closes: Done or Enter answers with what the panel says, and Escape or a press anywhere else
    /// answers that it was put away.
    /// </remarks>
    public class AbortQuestion : PartQuestion
    {
        readonly FieldSet _form;
        readonly Action<string, string, Expression, AbortLevel, bool> _answered;
        readonly AutomationSystem _system;

        /// <summary>
        /// A panel opening on what <paramref name="abort" />, a step of <paramref name="system" />, says, hung from what
        /// <paramref name="part" /> finds, and <paramref name="answered" /> with the message, the setting saying it, the level it
        /// closes on and whether it was put away.
        /// </summary>
        /// <remarks>A text setting may say the message only where <paramref name="system" /> is a blueprint; a state or an expression may in any.</remarks>
        public AbortQuestion(SprocketEditor editor, AutomationSystem system, Abort abort, Func<Element> part,
            Action<string, string, Expression, AbortLevel, bool> answered)
            : base(editor)
        {
            _answered = answered;
            _system = system;

            var texts = editor.Texts;
            var level = SentenceText.AbortLevelField(texts.AbortLevel);
            level.About = texts.Codex.SequenceAbortLevelAbout;
            var message = SentenceText.AbortMessageField(texts.AbortMessage);

            _form = new FieldSet();
            if (system != null)
                _form.Sourced = field => field.Name == message.Name;

            _form.Show(new[] { message, level }, new[] { abort.Message, SentenceText.AbortLevels[(int)abort.Level] }, null, texts);
            if (abort.Setting.Length > 0)
                _form.Choose(0, abort.Setting, SettingSources.Default(editor, system, abort.Setting));
            if (abort.Expression != null)
                _form.Hold(0, Literal.Worked(abort.Expression), system == null ? abort.Expression.Written : ExpressionShown.Of(editor, system, abort.Expression),
                    system == null ? null : ExpressionShown.Pieces(editor, system, abort.Expression));

            _form.Sourcing += (at, mark) => SettingSources.Offer(editor, system, type => SettingTypes.Fits("text", type), _form.SettingAt(at),
                (setting, said) => _form.Choose(at, setting, said),
                () => Making = SettingSources.New(editor, system, "text", Literal.Of(_form.ValueAt(at)), () => mark,
                    made => _form.Choose(at, made, SettingSources.Default(editor, system, made)), () => Making = null),
                () => SettingSources.Build(editor, system, _form, at, "text"), _form.HeldAt(at).IsExpression,
                SettingSources.Holding(system, "text"), SettingSources.Taken(_form.HeldAt(at)),
                name => SettingSources.Put(editor, system, _form, at, Literal.Worked(new StateOperand(name))),
                () => Making = SettingSources.NewState(editor, system, "text", Literal.Of(_form.ValueAt(at)), () => mark,
                    name => SettingSources.Put(editor, system, _form, at, Literal.Worked(new StateOperand(name))), () => Making = null));
            _form.Expressing += at => SettingSources.Build(editor, system, _form, at, "text");
            _form.Submitted += Accept;

            Hangs(new Popup
            {
                Style = Styles.Panel,
                Content = new VStack
                {
                    Placement = FixedSize.Width(Sizes.Popup),
                    Base = { Spacing = Gaps.Items },
                    Children =
                    {
                        _form,
                        new Button
                        {
                            Style = Styles.Primary,
                            Text = texts.ChromeDone,
                            Align = Align.Right,
                            Command = new RelayCommand(Accept)
                        }
                    }
                }
            }, part, true);
        }

        /// <summary>Opens the page the expression its message holds is changed on, answering once it is put back.</summary>
        public void Rebuild()
        {
            SettingSources.Build(Editor, _system, _form, 0, "text", Accept);
        }

        /// <summary>The form the message and level are given in.</summary>
        public FieldSet Form => _form;

        /// <inheritdoc />
        protected override void Shown()
        {
            _form.Take(Editor.Input);
        }

        /// <inheritdoc />
        protected override void Answer(bool cancelled)
        {
            var held = _form.HeldAt(0);
            _answered(_form.Fields[0].Text, _form.SettingAt(0), held.IsExpression ? held.Tree : null, SentenceText.AbortLevelOf(_form.Fields[1].Text), cancelled);
        }

        /// <inheritdoc />
        protected override void AnswerUnfinished()
        {
            Answer(false);
        }
    }
}
