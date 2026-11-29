using Sprocket.Host.SpaceEngineers.Features.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Game.Players;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Writing;
using System;
using System.Collections.Generic;
using Lumel;
using Lumel.Controls;
using Lumel.Input;
using Lumel.Layout;
using Lumel.Text;
using Lumel.Windows;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>The values a part of a sentence says, given in a panel hung from that part whenever it is on a screen.</summary>
    /// <remarks>
    /// Answered once, as it closes: Done or Enter answers with what the panel says once every value takes what it holds, and
    /// Escape or a press anywhere else answers that it was put away.
    /// </remarks>
    public class ValuesQuestion : IPartPanel
    {
        readonly SprocketEditor _editor;
        readonly AutomationSystem _system;
        ValuesQuestion _making;
        readonly FieldSet _form;
        readonly Label _why;
        readonly Label _hint;
        readonly VStack _hintRoom;
        readonly Button _useDefault;
        Action _defaulted;
        readonly Popup _window;
        readonly Action<List<Literal>, bool> _answered;

        bool _done;
        bool _single;

        /// <summary>
        /// A panel asking for <paramref name="fields" />, opening on <paramref name="given" />, hung from what
        /// <paramref name="part" /> finds, and <paramref name="answered" /> with the values it closes on and whether it was put
        /// away; <paramref name="arranged" />, where given, places elements among the values before they are shown.
        /// </summary>
        public ValuesQuestion(SprocketEditor editor, AutomationSystem system, IList<Field> fields, IList<Literal> given, Func<Element> part,
            Action<List<Literal>, bool> answered, Action<FieldSet> arranged = null)
        {
            _editor = editor;
            _system = system;
            _answered = answered;
            Depth = editor.Depth;
            _single = fields.Count == 1;
            editor.Opened(this);

            var texts = editor.Texts;
            var filled = new List<string>();
            ColorChannels.Shown(given, fields, filled);
            _form = new FieldSet();
            if (system != null && system.IsBlueprint)
                _form.Sourced = field => SettingTypes.Of(field) != null;

            arranged?.Invoke(_form);
            _form.Show(fields, filled, Offered(editor, fields), texts);
            Given(fields, given);
            _form.Sourcing += Source;
            _form.Expressing += at => SettingSources.Rebuild(_editor, _system, _form, at, Built);
            _form.Submitted += Done;
            _form.Edited += () => Explain(_form.Wrong);

            _window = new Popup
            {
                Style = Styles.Panel,
                Content = new VStack
                {
                    Placement = FixedSize.Width(Sizes.Popup),
                    Base = { Spacing = Gaps.Items },
                    Children =
                    {
                        _form,
                        new Label { Style = Styles.Refusal, TextWrapping = TextWrapping.Wrap, IsVisible = false }.As(out _why),
                        new VStack { IsVisible = false, Children = { new Label { Style = Styles.Detail, TextWrapping = TextWrapping.Wrap }.As(out _hint) } }.As(out _hintRoom),
                        new HStack
                        {
                            Align = Align.Right,
                            Base = { Spacing = Gaps.Parts },
                            Children =
                            {
                                new Button { Style = Styles.Button, IsVisible = false, Command = new RelayCommand(UseDefault) }.As(out _useDefault),
                                new Button { Style = Styles.Primary, Text = texts.ChromeDone, Command = new RelayCommand(Done) }
                            }
                        }
                    }
                }
            };
            _window.FnAnchor = part;
            _window.Closed += Closing;
        }

        /// <summary>
        /// Answers as the popup closes, unless it closed because a page opened over the one it was asked on, such as the page a
        /// value is built on: then it waits, and hangs again once that page is back.
        /// </summary>
        void Closing(CloseReason reason)
        {
            if (reason == CloseReason.Closed && _editor.Depth > Depth)
                return;

            Finish(reason != CloseReason.Accepted);
        }

        /// <summary>
        /// Whether any of <paramref name="fields" /> is given on a screen of its own: slots, chosen on a selector, or text written
        /// over several lines. Values like those are given in the selector, not in a panel.
        /// </summary>
        public static bool Chooses(IList<Field> fields)
        {
            foreach (var field in fields)
            {
                if (field.TakesSlots || field.Edits == FieldEditor.Lines)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Where <paramref name="fields" /> ask for one value, chosen among words, offers those words in a menu under the part
        /// pressed, the one <paramref name="given" /> holds marked, as a state's values are offered, and answers whether it did.
        /// <paramref name="chosen" /> is given another word chosen, written as a line of values, as the panel would answer.
        /// </summary>
        public static bool Offer(SprocketEditor editor, IList<Field> fields, IList<Literal> given, Action<string> chosen)
        {
            if (fields.Count != 1 || fields[0].Edits != FieldEditor.Chosen || fields[0].Words == null)
                return false;

            var field = fields[0];
            var filled = new List<string>();
            ColorChannels.Shown(given, fields, filled);
            var holds = filled.Count == 0 ? "" : field.Shown(filled[0]);
            editor.AskHere("");
            for (var i = 0; i < field.Words.Count; i++)
            {
                var word = field.Words[i];
                var marked = word == holds;
                editor.Answer(word, delegate
                {
                    if (!marked)
                        chosen(field.Meaning(word));
                }, marked);
            }

            return true;
        }

        /// <summary>
        /// Where <paramref name="fields" /> ask for one value that <paramref name="given" /> holds as an expression of
        /// <paramref name="system" />, or as text written over several lines, opens the page it is changed on, the expression page
        /// or the page text is written on, gives <paramref name="give" /> the value it closes on, and answers whether it did.
        /// </summary>
        public static bool Opens(SprocketEditor editor, AutomationSystem system, IList<Field> fields, IList<Literal> given, Action<List<Literal>> give)
        {
            if (fields.Count != 1 || fields[0].Covers != 1)
                return false;

            var field = fields[0];
            var now = given.Count > 0 ? given[0] : default(Literal);
            var title = field.Title(editor.Texts);
            if (now.IsExpression)
            {
                var type = SettingTypes.Of(field);
                if (system == null || type == null)
                    return false;

                editor.Push(new ExpressionPage(editor, system, type, title, now, built => give(new List<Literal> { built })));
                return true;
            }

            if (field.Edits != FieldEditor.Lines || now.IsSetting)
                return false;

            editor.Push(new TextPage(editor, SentenceText.Capitalised(title), now.Text, field.Longest, text => give(new List<Literal> { Literal.Of(text) })));
            return true;
        }

        /// <summary>The panel a new setting for one of the values is asked in while it is open, or null.</summary>
        public ValuesQuestion Making => _making;

        /// <summary>Offers <paramref name="text" /> beside Done, which answers that nothing is chosen of its own and carries out <paramref name="chosen" />, or offers nothing where <paramref name="text" /> is null.</summary>
        public void Defaults(string text, Action chosen)
        {
            _defaulted = chosen;
            _useDefault.IsVisible = text != null;
            _useDefault.Text = text ?? "";
        }

        /// <summary>Says <paramref name="words" /> under the values, in a place that keeps its height whether it says anything or not, so the panel does not resize; nothing where null.</summary>
        public void Hint(string words, float height)
        {
            _hintRoom.IsVisible = true;
            _hintRoom.Placement = FixedSize.Height(height);
            _hint.Text = words ?? "";
        }

        /// <summary>The button that has the part give no value of its own, shown only where <see cref="Defaults" /> offers it.</summary>
        public Button UsesDefault => _useDefault;

        /// <summary>The popup the panel stands in.</summary>
        public Popup Window => _window;

        /// <summary>The form the values are given in.</summary>
        public FieldSet Form => _form;

        /// <summary>Why the values will not do as they stand, or empty.</summary>
        public string Why => _why.Text;

        /// <summary>Whether it is still waiting for its answer.</summary>
        public bool IsOpen => !_done;

        /// <summary>Hangs the panel from its part, once the part is on a screen, and follows the part made again; nothing once answered.</summary>
        /// <remarks>Called every tick: one look for the part.</remarks>
        public void Hang()
        {
            if (_done)
                return;

            _making?.Hang();
            var opening = !_window.IsOpen;
            _window.Hang();
            if (opening && _window.IsOpen)
                _form.Take(_editor.Input);
        }

        /// <inheritdoc />
        /// <remarks>Answers once, however often it is called.</remarks>
        public void Finish(bool cancelled)
        {
            if (_done)
                return;

            _done = true;
            _editor.Closed(this);
            _making?.Finish(true);
            _window.Close();
            _answered(_form.Values, cancelled);
        }

        /// <inheritdoc />
        public int Depth { get; }

        /// <inheritdoc />
        /// <remarks>Each value still to be given, or that will not do, is <c>missing</c>. Nothing once answered.</remarks>
        public void StoreUnfinished()
        {
            if (_done)
                return;

            _done = true;
            _editor.Closed(this);
            _making?.StoreUnfinished();
            _window.Close();
            _answered(_form.Unfinished, false);
        }

        /// <summary>Puts the panel away, answering that it was put away, and carries out what was offered by <see cref="Defaults" />.</summary>
        void UseDefault()
        {
            var chosen = _defaulted;
            Finish(true);
            chosen?.Invoke();
        }

        /// <summary>Answers with the values, once each holds what it takes; otherwise says why, and gives the keyboard to the first that fails.</summary>
        public void Done()
        {
            _form.Judge();
            Explain(_form.Wrong);
            if (_form.Wrong.Length > 0 || _form.Missing)
            {
                _form.Take(_editor.Input);
                return;
            }

            if (_window.IsOpen)
                _window.Accept();
            else
                Finish(false);
        }

        /// <summary>Shows a chip in place of each of <paramref name="fields" /> that <paramref name="given" /> gives a setting.</summary>
        void Given(IList<Field> fields, IList<Literal> given)
        {
            SettingSources.Given(_editor, _form, _system, fields, given);
        }

        /// <summary>
        /// Asks under the mark of the value at <paramref name="at" /> where the value comes from: a fixed value, one of the system's
        /// settings that hold what it takes, or a new setting, made in a panel hung from <paramref name="mark" />.
        /// </summary>
        void Source(int at, Element mark)
        {
            SettingSources.Source(_editor, _system, _form, at, mark, made => _making = made, Built);
        }

        /// <summary>Answers at once with an expression just built, where it is the one value asked: there is nothing left to give.</summary>
        void Built()
        {
            if (_single)
                Done();
        }

        /// <summary>The colors offered where any of <paramref name="fields" /> asks for one: those the player paints with, only ever read.</summary>
        static ColorOffer Offered(SprocketEditor editor, IList<Field> fields)
        {
            var colors = new List<Hsv>();
            foreach (var field in fields)
            {
                if (field.Edits != FieldEditor.Color)
                    continue;

                Player.Colors(colors);
                break;
            }

            return new ColorOffer(colors, editor.Viewer, editor.Preferred);
        }

        void Explain(string why)
        {
            _why.Text = why;
            _why.IsVisible = why.Length != 0;
        }
    }
}
