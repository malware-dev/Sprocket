using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using System;
using System.Collections.Generic;
using Lumel;
using Lumel.Controls;
using Lumel.Input;
using Lumel.Layout;
using Lumel.Windows;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>A duration being given in a panel, hung from the part of a sentence it is the duration of whenever that part is on a screen.</summary>
    /// <remarks>
    /// Answered once, as it closes: Done or Enter answers with what the panel says, and Escape or a press anywhere else
    /// answers that it was put away.
    /// </remarks>
    public class DurationQuestion : PartQuestion
    {
        readonly DurationPanel _panel;
        readonly Action<Duration?, string, bool> _answered;

        /// <summary>
        /// The duration a fixed one given in place of the setting <paramref name="setting" /> of <paramref name="system" /> starts
        /// from: the setting's default where it holds a duration, <paramref name="start" /> otherwise.
        /// </summary>
        public static Duration Starting(AutomationSystem system, string setting, Duration start)
        {
            var held = string.IsNullOrEmpty(setting) ? null : system?.FindPart(setting);
            return held != null && held.HasDefault && held.Default.Kind == ValueKind.Duration ? held.Default.Duration : start;
        }

        /// <summary>
        /// A panel opening on <paramref name="start" />, or on the setting <paramref name="setting" /> of <paramref name="system" /> where
        /// it is not empty, cautioning about cost where it is a <paramref name="rate" />, hung from what <paramref name="chip" /> finds,
        /// and <paramref name="answered" /> with the duration and the setting it closes on and whether it was put away; where <paramref name="expression" /> is given, the link mark offers an expression, which it is carried out for,
        /// and where <paramref name="stated" /> is given, the value of each of <paramref name="states" />, or of each state of <paramref name="system" /> holding a duration where
        /// that is null, which it is given the name of.
        /// </summary>
        /// <remarks>A setting may give the duration only where <paramref name="system" /> is a blueprint; a state or an expression may in any.</remarks>
        public DurationQuestion(SprocketEditor editor, AutomationSystem system, Duration start, string setting, bool rate, Func<Element> chip,
            Action<Duration?, string, bool> answered, Action expression = null, Action<string> stated = null, IList<string> states = null)
            : base(editor)
        {
            _answered = answered;

            start = Starting(system, setting, start);
            _panel = new DurationPanel(editor.Texts, editor.Input, start) { Cautions = rate, Sourced = system != null };
            if (!string.IsNullOrEmpty(setting) && _panel.Sourced)
                _panel.Choose(setting, SettingSources.Default(editor, system, setting));

            _panel.Sourcing += mark => SettingSources.Offer(editor, system, type => type == "duration", _panel.Setting, _panel.Choose,
                () => Making = SettingSources.New(editor, system, "duration", Literal.Of(_panel.Duration ?? Duration.OfSeconds(1)), () => mark,
                    made => _panel.Choose(made, SettingSources.Default(editor, system, made)), () => Making = null), expression, false,
                stated == null ? null : states ?? SettingSources.Holding(system, "duration"), "", stated,
                stated == null ? null : (Action)(() => Making = SettingSources.NewState(editor, system, "duration", Literal.Of(_panel.Duration ?? Duration.OfSeconds(1)),
                    () => mark, stated, () => Making = null)));
            _panel.Submitted += Accept;
            _panel.Cancelled += () => Finish(true);
            _panel.Switched += editor.Prefer;

            Hangs(new Popup
            {
                Style = Styles.Panel,
                // Done laid over the panel's bottom right corner, on the line saying the duration in the other unit.
                Content = new ZStack
                {
                    Children =
                    {
                        _panel,
                        new Button
                        {
                            Style = Styles.Primary,
                            Text = editor.Texts.ChromeDone,
                            Align = Align.Right | Align.Bottom,
                            Command = new RelayCommand(Accept)
                        }
                    }
                }
            }, chip, false);
        }

        /// <summary>The panel the duration is given in.</summary>
        public DurationPanel Panel => _panel;

        /// <inheritdoc />
        protected override void Shown()
        {
            if (Editor.Input != null)
                Editor.Input.Focus(_panel.Box);

            _panel.Box.SelectAll();
        }

        /// <inheritdoc />
        protected override void Answer(bool cancelled)
        {
            _answered(_panel.Duration, _panel.Setting, cancelled);
        }

        /// <inheritdoc />
        /// <remarks>A duration that will not do as it stands is left as it was.</remarks>
        protected override void AnswerUnfinished()
        {
            _answered(_panel.Duration, _panel.Setting, false);
        }
    }
}
