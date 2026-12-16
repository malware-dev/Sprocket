using Sprocket.Host.SpaceEngineers.Features.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Game.Players;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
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
    public class ValuesQuestion : PartQuestion
    {
        readonly AutomationSystem _system;
        readonly FieldSet _form;
        readonly Label _why;
        readonly Label _hint;
        readonly VStack _hintRoom;
        readonly VStack _panel;
        bool _settled;
        readonly Button _useDefault;
        Action _defaulted;
        readonly Action<List<Literal>, bool> _answered;
        bool _single;

        /// <summary>
        /// A panel asking for <paramref name="fields" />, opening on <paramref name="given" />, hung from what
        /// <paramref name="part" /> finds, and <paramref name="answered" /> with the values it closes on and whether it was put
        /// away; <paramref name="arranged" />, where given, places elements among the values before they are shown.
        /// </summary>
        public ValuesQuestion(SprocketEditor editor, AutomationSystem system, IList<Field> fields, IList<Literal> given, Func<Element> part,
            Action<List<Literal>, bool> answered, Action<FieldSet> arranged = null)
            : base(editor)
        {
            _system = system;
            _answered = answered;
            _single = fields.Count == 1;

            var texts = editor.Texts;
            var filled = new List<string>();
            ColorChannels.Shown(given, fields, filled);
            _form = new FieldSet();
            if (system != null)
                _form.Sourced = field => SettingTypes.Of(field) != null;

            arranged?.Invoke(_form);
            _form.Show(fields, filled, Offered(editor, fields), texts);
            Given(fields, given);
            _form.Sourcing += (at, mark) =>
            {
                Settle();
                Source(at, mark);
            };
            _form.Expressing += at =>
            {
                Settle();
                SettingSources.Rebuild(Editor, _system, _form, at, Built);
            };
            _form.Submitted += Done;
            _form.Edited += () =>
            {
                Settle();
                Explain(_form.Wrong);
            };

            Hangs(new Popup
            {
                Style = Styles.Panel,
                Content = new VStack
                {
                    Placement = MaxSize.Width(Sizes.Popup),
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
                }.As(out _panel)
            }, part, true);
        }

        /// <summary>Holds the panel at the width it opened at, so nothing said or changed in it afterward resizes it.</summary>
        void Settle()
        {
            if (_settled || _panel.Bounds.Width <= 0f)
                return;

            _settled = true;
            _panel.Placement = FixedSize.Width(_panel.Bounds.Width);
        }

        /// <summary>
        /// Whether any of <paramref name="fields" />, holding <paramref name="given" />, is given on a screen of its own: slots, chosen
        /// on a selector, or text written over several lines that no setting gives. Values like those are given in the selector, not
        /// in a panel.
        /// </summary>
        public static bool Chooses(IList<Field> fields, IList<Literal> given)
        {
            var at = 0;
            foreach (var field in fields)
            {
                if (field.TakesSlots || field.Edits == FieldEditor.Lines && !(at < given.Count && given[at].IsSetting))
                    return true;

                at += field.Covers;
            }

            return false;
        }

        /// <summary>
        /// Where <paramref name="fields" /> ask for one value that <paramref name="given" /> holds as a setting or a state alone, offers
        /// the others of its type under the part just pressed, <paramref name="give" /> given the value chosen and a new one's panel
        /// hung from <paramref name="part" /> and handed to <paramref name="making" />; answers whether it did.
        /// </summary>
        public static bool Sourced(SprocketEditor editor, AutomationSystem system, IList<Field> fields, IList<Literal> given, Func<Element> part,
            Action<List<Literal>> give, Action<ValuesQuestion> making)
        {
            if (fields.Count != 1 || fields[0].Covers != 1 || given.Count == 0)
                return false;

            return SettingSources.Choose(editor, system, SettingTypes.Of(fields[0]), given[0], Plain(fields[0]), part, value => give(new List<Literal> { value }), making);
        }

        /// <summary>
        /// The press of the part saying <paramref name="values" /> for <paramref name="field" />, one of <paramref name="fields" />
        /// holding <paramref name="given" />, where they are one setting or one state alone among several values: the others of its
        /// type offered under it, <paramref name="give" /> given every value with the one chosen in its place. Null otherwise.
        /// </summary>
        public static Action Choosing(SprocketEditor editor, AutomationSystem system, IList<Field> fields, IList<Literal> given, Field field,
            IList<Literal> values, Func<Element> part, Action<List<Literal>> give, Action<ValuesQuestion> making)
        {
            if (values.Count != 1 || !values[0].IsSetting && SettingSources.Taken(values[0]).Length == 0)
                return null;

            return () => SettingSources.Choose(editor, system, SettingTypes.Of(field), values[0], Plain(field), part, value => give(In(fields, given, field, value)), making);
        }

        /// <summary>What a new setting or state in place of the value <paramref name="field" /> asks for starts at: the field's default, as one of its type.</summary>
        static Literal Plain(Field field) => SettingSources.Read(SettingTypes.Of(field), field.Default ?? "");

        /// <summary>The values of <paramref name="fields" />, <paramref name="given" /> with <paramref name="value" /> in the place of <paramref name="field" />.</summary>
        static List<Literal> In(IList<Field> fields, IList<Literal> given, Field field, Literal value)
        {
            var values = new List<Literal>(given);
            var place = 0;
            foreach (var each in fields)
            {
                if (each.Name == field.Name)
                    break;

                place += each.Covers;
            }

            while (values.Count <= place)
                values.Add(Literal.Of(""));

            values[place] = value;
            return values;
        }

        /// <summary>
        /// Puts into <paramref name="kept" /> the <paramref name="fields" /> a panel gives, those <paramref name="asks" /> says it
        /// asks for, and into <paramref name="keptGiven" /> what they hold of <paramref name="given" />.
        /// </summary>
        public static void Apart(IList<Field> fields, IList<Literal> given, Func<Field, bool> asks, List<Field> kept, List<Literal> keptGiven)
        {
            var at = 0;
            foreach (var field in fields)
            {
                if (asks(field))
                {
                    kept.Add(field);
                    for (var c = 0; c < field.Covers && at + c < given.Count; c++)
                        keptGiven.Add(given[at + c]);
                }

                at += field.Covers;
            }
        }

        /// <summary>Whether a step's panel of values asks for <paramref name="field" />: neither slots, which parts of their own give, nor an advanced option.</summary>
        public static bool Values(Field field) => !field.TakesSlots && !field.IsAdvanced;

        /// <summary>Whether a step's panel of advanced options asks for <paramref name="field" />.</summary>
        public static bool Advanced(Field field) => field.IsAdvanced;

        /// <summary>
        /// The values of every one of <paramref name="fields" />: <paramref name="answered" /> for those <paramref name="asks" />
        /// says a panel asked for, and what <paramref name="given" /> holds for the rest; a value nothing gives is empty, and
        /// left out where only values nothing gives follow it.
        /// </summary>
        public static List<Literal> Together(IList<Field> fields, IList<Literal> given, Func<Field, bool> asks, IList<Literal> answered)
        {
            var values = new List<Literal>();
            var at = 0;
            var taken = 0;
            var said = 0;
            foreach (var field in fields)
            {
                for (var c = 0; c < field.Covers; c++)
                {
                    if (asks(field) ? taken < answered.Count : at + c < given.Count)
                        said = values.Count + 1;

                    if (!asks(field))
                        values.Add(at + c < given.Count ? given[at + c] : Literal.Of(""));
                    else
                        values.Add(taken < answered.Count ? answered[taken++] : Literal.Of(""));
                }

                at += field.Covers;
            }

            values.RemoveRange(said, values.Count - said);
            return values;
        }

        /// <summary>Whether <paramref name="fields" /> ask for one value, chosen among words, which a menu of those words gives rather than a panel.</summary>
        public static bool IsWordChoice(IList<Field> fields) => fields.Count == 1 && fields[0].Edits == FieldEditor.Chosen && fields[0].Words != null;

        /// <summary>
        /// Where <paramref name="fields" /> ask for one value, chosen among words, offers those words in a menu under the part
        /// pressed, the one <paramref name="given" /> holds marked, as a state's values are offered, and answers whether it did.
        /// <paramref name="chosen" /> is given another word chosen, written as a line of values, as the panel would answer.
        /// </summary>
        public static bool Offer(SprocketEditor editor, IList<Field> fields, IList<Literal> given, Action<string> chosen)
        {
            if (!IsWordChoice(fields))
                return false;

            var field = fields[0];
            var now = given.Count > 0 ? given[0] : default(Literal);
            var filled = new List<string>();
            ColorChannels.Shown(given, fields, filled);
            var holds = filled.Count == 0 || now.IsSetting || now.IsExpression ? "" : field.Shown(filled[0]);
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

        /// <summary>Whether <paramref name="values" />, said by one part, are one expression other than a state alone, which the page it is built on changes.</summary>
        public static bool IsBuilt(IList<Literal> values) => values.Count == 1 && values[0].IsExpression && !(values[0].Tree is StateOperand);

        /// <summary>
        /// Opens the panel giving <paramref name="fields" />, opening on <paramref name="given" />, hung from <paramref name="part" />
        /// and handed to <paramref name="making" />, and at once the page the expression the value <paramref name="field" /> asks
        /// for holds is changed on; the panel answers <paramref name="answered" /> once the expression is put back in it.
        /// </summary>
        public static void Rebuild(SprocketEditor editor, AutomationSystem system, IList<Field> fields, IList<Literal> given, Field field, Func<Element> part,
            Action<List<Literal>, bool> answered, Action<ValuesQuestion> making)
        {
            var panel = new ValuesQuestion(editor, system, fields, given, part, answered);
            making(panel);
            panel.Hang();
            var at = At(fields, field);
            if (at >= 0)
                SettingSources.Rebuild(editor, system, panel.Form, at, panel.Done);
        }

        // The place among fields of the one named as field is, or -1, found by name since a field is a value copied as it is laid out.
        static int At(IList<Field> fields, Field field)
        {
            for (var i = 0; i < fields.Count; i++)
            {
                if (fields[i].Name == field.Name)
                    return i;
            }

            return -1;
        }

        /// <summary>
        /// Asks under the part pressed where the value <paramref name="field" /> asks for comes from, the source it has now marked:
        /// a fixed value, or a setting, a state or an expression. Where <paramref name="fields" /> are a choice of words alone, the
        /// menu answers <paramref name="answered" /> with the value chosen, a fixed value offering the words; otherwise the panel giving them is handed to <paramref name="making" />, hung from <paramref name="part" />, and
        /// asks from the mark of <paramref name="field" />.
        /// </summary>
        public static void Source(SprocketEditor editor, AutomationSystem system, IList<Field> fields, IList<Literal> given, Field field, Func<Element> part,
            Action<List<Literal>, bool> answered, Action<ValuesQuestion> making)
        {
            if (!IsWordChoice(fields))
            {
                var panel = new ValuesQuestion(editor, system, fields, given, part, answered);
                making(panel);
                panel.Hang();
                var at = At(fields, field);
                if (at >= 0)
                    panel.Form.MarkOf(at)?.Command?.Execute();
                return;
            }

            var type = SettingTypes.Of(field);
            var now = given.Count > 0 ? given[0] : default(Literal);
            var setting = now.IsSetting ? now.Text : "";
            Action<Literal> sourced = value => answered(new List<Literal> { value }, false);
            // A flag starts as nothing of its own where the value is no flag, such as a switch's toggle.
            var start = now.IsSetting || type == "flag" && now.Kind != ValueKind.Flag ? default(Literal) : now;
            SettingSources.Offer(editor, system, kind => SettingTypes.Fits(type, kind), setting,
                (chose, said) =>
                {
                    if (chose.Length == 0)
                        Offer(editor, fields, given, word => answered(FieldSet.Read(word, fields), false));
                    else if (chose != setting)
                        sourced(Literal.Setting(chose));
                },
                () => making(SettingSources.New(editor, system, type, start, part, made => sourced(Literal.Setting(made)), delegate { })),
                () => editor.Push(new ExpressionPage(editor, system, type, field.Of ?? field.Title(editor.Texts), given.Count == 0 ? (Literal?)null : now, sourced)),
                now.IsExpression, SettingSources.Holding(system, type), SettingSources.Taken(now), state => sourced(Literal.Worked(new StateOperand(state))),
                () => making(SettingSources.NewState(editor, system, type, start, part, state => sourced(Literal.Worked(new StateOperand(state))), delegate { })));
        }

        /// <summary>
        /// Where <paramref name="fields" /> ask for one value that <paramref name="given" /> holds as an expression of
        /// <paramref name="system" /> other than a state alone, or as text written over several lines, opens the page it is changed on, the expression page
        /// or the page text is written on, gives <paramref name="give" /> the value it closes on, and answers whether it did.
        /// </summary>
        public static bool Opens(SprocketEditor editor, AutomationSystem system, IList<Field> fields, IList<Literal> given, Action<List<Literal>> give)
        {
            if (fields.Count != 1 || fields[0].Covers != 1)
                return false;

            var field = fields[0];
            var now = given.Count > 0 ? given[0] : default(Literal);
            var title = field.Title(editor.Texts);
            // A state alone is held in the panel, as a setting is, its mark offering the other sources.
            if (now.IsExpression && SettingSources.Taken(now).Length == 0)
            {
                var type = SettingTypes.Of(field);
                if (system == null || type == null)
                    return false;

                editor.Push(new ExpressionPage(editor, system, type, field.Of ?? title, now, built => give(new List<Literal> { built }), mark: field.OfMark));
                return true;
            }

            if (field.Edits != FieldEditor.Lines || now.IsSetting)
                return false;

            editor.Push(new TextPage(editor, SentenceText.Capitalised(title), now.Text, field.Longest, text => give(new List<Literal> { Literal.Of(text) })));
            return true;
        }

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

        /// <summary>The form the values are given in.</summary>
        public FieldSet Form => _form;

        /// <summary>Why the values will not do as they stand, or empty.</summary>
        public string Why => _why.Text;

        /// <inheritdoc />
        protected override void Shown()
        {
            _form.Take(Editor.Input);
        }

        /// <inheritdoc />
        protected override void Answer(bool cancelled)
        {
            _answered(_form.Values, cancelled);
        }

        /// <inheritdoc />
        /// <remarks>Each value still to be given, or that will not do, is <c>missing</c>.</remarks>
        protected override void AnswerUnfinished()
        {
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
                _form.Take(Editor.Input);
                return;
            }

            Accept();
        }

        /// <summary>Shows a chip in place of each of <paramref name="fields" /> that <paramref name="given" /> gives a setting.</summary>
        void Given(IList<Field> fields, IList<Literal> given)
        {
            SettingSources.Given(Editor, _form, _system, fields, given);
        }

        /// <summary>
        /// Asks under the mark of the value at <paramref name="at" /> where the value comes from: a fixed value, one of the system's
        /// settings that hold what it takes, or a new setting, made in a panel hung from <paramref name="mark" />, or one of
        /// <see cref="States" />.
        /// </summary>
        void Source(int at, Element mark)
        {
            SettingSources.Source(Editor, _system, _form, at, mark, made => Making = made, Built, States);
        }

        /// <summary>The states whose value the one value asked can be, offered where the value comes from; null where none is.</summary>
        public IList<string> States { get; set; }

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
