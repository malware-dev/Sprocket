using Sprocket.Host.SpaceEngineers.Features.Expressions;
using Sprocket.Host.SpaceEngineers.Features.States;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using System;
using System.Collections.Generic;
using Lumel;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>Where a value comes from: the menu under its mark, and the panel a new setting for it is asked in.</summary>
    public static class SettingSources
    {
        /// <summary>
        /// Asks under the mark just pressed where a value comes from: a fixed value, then, where <paramref name="system" /> is a
        /// blueprint, a setting, in a menu of its own holding each of its settings <paramref name="fits" /> takes under the setting
        /// mark and, after a line, a new setting; the one it comes from, <paramref name="now" />, marked. <paramref name="chosen" /> is
        /// given the setting chosen and its default as said, or two empty texts for a fixed value, and <paramref name="fresh" /> is
        /// carried out for a new one. Where <paramref name="expression" /> is given, an expression is offered last, which it is
        /// carried out for, and marked where <paramref name="expressed" /> says one gives the value now; a value that has to be a
        /// constant is given none. Where <paramref name="states" /> are given, the value of one of them is offered before the
        /// expression, in a menu of its own, <paramref name="stated" /> carried out for the one chosen and the one the value is now,
        /// <paramref name="state" />, marked.
        /// </summary>
        public static void Offer(SprocketEditor editor, AutomationSystem system, Func<string, bool> fits, string now, Action<string, string> chosen,
            Action fresh, Action expression = null, bool expressed = false, IList<string> states = null, string state = "", Action<string> stated = null, Action freshState = null)
        {
            editor.AskHere("");
            editor.Answer(editor.Texts.ValueFixed, () => chosen("", ""), now.Length == 0 && !expressed);
            Others(editor, system, fits, now, chosen, fresh, expression, expressed, states, state, stated, freshState);
        }

        /// <summary>
        /// Adds to the standing question each source of a value other than a fixed one, as <see cref="Offer" /> offers them: in a
        /// blueprint the settings <paramref name="fits" /> takes, <paramref name="now" /> marked, and a new one; the value of one of
        /// <paramref name="states" />, <paramref name="state" /> marked; and an expression where <paramref name="expression" /> is
        /// given, marked where <paramref name="expressed" />.
        /// </summary>
        public static void Others(SprocketEditor editor, AutomationSystem system, Func<string, bool> fits, string now, Action<string, string> chosen,
            Action fresh, Action expression, bool expressed, IList<string> states, string state, Action<string> stated, Action freshState = null)
        {
            var texts = editor.Texts;
            if (states != null)
            {
                states = new List<string>(states);
                foreach (var made in editor.Current.StatesMade)
                {
                    if (fits(made.IsFlag ? "flag" : made.Type) && !states.Contains(made.Name))
                        states.Add(made.Name);
                }
            }

            if (system.IsBlueprint)
            {
                var settings = editor.AnswerOpening(texts.ValueSetting);
                var parts = new List<Part>(system.Parts);
                parts.AddRange(editor.Current.SettingsMade);
                foreach (var part in parts)
                {
                    if (!part.IsSetting || !fits(part.Setting))
                        continue;

                    var name = part.Id;
                    var said = Default(editor, system, name);
                    editor.AnswerName(settings, name, Symbols.Setting, () => chosen(name, said), name == now);
                }

                if (settings.Within.Count > 0)
                    editor.AnswerRule(settings);

                editor.Answer(settings, texts.ValueNewSetting, fresh, false);
            }

            if (states != null && (states.Count > 0 || freshState != null))
                States(editor, states, state, stated, freshState);

            if (expression != null)
                editor.Answer(texts.ValueExpression, texts.Codex.ValueExpressionAbout, expression,expressed && state.Length == 0);
        }

        /// <summary>
        /// What gives a value that <paramref name="setting" /> gives where it is not empty, and <paramref name="expression" />
        /// otherwise: the setting, the expression, or an empty value of its own where neither is given.
        /// </summary>
        public static Literal Given(string setting, Expression expression)
        {
            return !string.IsNullOrEmpty(setting) ? Literal.Setting(setting) : expression != null ? Literal.Worked(expression) : default(Literal);
        }

        /// <summary>
        /// Where <paramref name="now" /> is given by a setting or by a state alone, offers under the part just pressed the others of
        /// <paramref name="system" /> that hold <paramref name="type" />, the one giving it marked, and after a line a new one, made in
        /// a panel hung from <paramref name="part" />, starting at <paramref name="start" />, and handed to <paramref name="making" />; <paramref name="chosen" /> is given the
        /// value of the one chosen other than it. Answers whether it offered them; a value of its own or an expression is not offered.
        /// </summary>
        public static bool Choose(SprocketEditor editor, AutomationSystem system, string type, Literal now, Literal start, Func<Element> part,
            Action<Literal> chosen, Action<ValuesQuestion> making)
        {
            var setting = now.IsSetting ? now.Text : "";
            var state = Taken(now);
            if (system == null || type == null || setting.Length == 0 && state.Length == 0)
                return false;

            var texts = editor.Texts;
            editor.AskHere("");
            if (setting.Length > 0)
            {
                var parts = new List<Part>(system.Parts);
                parts.AddRange(editor.Current.SettingsMade);
                foreach (var each in parts)
                {
                    if (!each.IsSetting || !SettingTypes.Fits(type, each.Setting))
                        continue;

                    var name = each.Id;
                    editor.AnswerName(name, Symbols.Setting, delegate
                    {
                        if (name != setting)
                            chosen(Literal.Setting(name));
                    }, name == setting);
                }

                editor.AnswerRule();
                editor.Answer(texts.ValueNewSetting, () => making(New(editor, system, type, start, part, made => chosen(Literal.Setting(made)), delegate { })), false);
                return true;
            }

            var states = Holding(system, type);
            foreach (var made in editor.Current.StatesMade)
            {
                if (SettingTypes.Fits(type, made.IsFlag ? "flag" : made.Type) && !states.Contains(made.Name))
                    states.Add(made.Name);
            }

            foreach (var name in states)
            {
                var taken = name;
                editor.AnswerName(taken, Symbols.State, delegate
                {
                    if (taken != state)
                        chosen(Literal.Worked(new StateOperand(taken)));
                }, taken == state);
            }

            editor.AnswerRule();
            editor.Answer(texts.ValueNewState,
                () => making(NewState(editor, system, type, start, part, name => chosen(Literal.Worked(new StateOperand(name))), delegate { })), false);
            return true;
        }

        /// <summary>The states of <paramref name="system" /> whose value may stand where a value of <paramref name="type" /> is asked for, in the order they are written.</summary>
        public static List<string> Holding(AutomationSystem system, string type)
        {
            var states = new List<string>();
            if (type == null)
                return states;

            foreach (var state in system.States)
            {
                if (SettingTypes.Fits(type, state.IsFlag ? "flag" : state.Type))
                    states.Add(state.Name);
            }

            return states;
        }

        /// <summary>
        /// Adds to the standing question the value of another state, in a menu of its own holding each of <paramref name="states" />
        /// under the state mark, <paramref name="now" /> marked; <paramref name="chosen" /> is given the one chosen other than it.
        /// </summary>
        public static void States(SprocketEditor editor, IList<string> states, string now, Action<string> chosen, Action fresh = null)
        {
            var opening = editor.AnswerOpening(editor.Texts.ValueState);
            foreach (var name in states)
            {
                var taken = name;
                editor.AnswerName(opening, taken, Symbols.State, delegate
                {
                    if (taken != now)
                        chosen(taken);
                }, taken == now);
            }

            if (fresh == null)
                return;

            if (opening.Within.Count > 0)
                editor.AnswerRule(opening);

            editor.Answer(opening, editor.Texts.ValueNewState, fresh, false);
        }

        /// <summary>
        /// Opens under <paramref name="mark" /> the panel a new state of <paramref name="system" /> holding <paramref name="type" /> is made in,
        /// starting as <paramref name="start" />, and gives it to <paramref name="system" /> as a setting made there is given; <paramref name="stated" />
        /// is given its name, and <paramref name="closed" /> is carried out as the panel closes.
        /// </summary>
        public static ValuesQuestion NewState(SprocketEditor editor, AutomationSystem system, string type, Literal start, Func<Element> mark,
            Action<string> stated, Action closed)
        {
            return NewStatePanel.Open(editor, system, type, start, mark, state =>
            {
                editor.MakeState(system, state);
                stated(state.Name);
            }, closed);
        }

        /// <summary>The state whose value <paramref name="value" /> is, where it is an expression reading that state alone; empty otherwise.</summary>
        public static string Taken(Literal value)
        {
            var read = value.IsExpression ? value.Tree as StateOperand : null;
            return read == null ? "" : read.Name;
        }

        /// <summary>
        /// Asks under <paramref name="mark" />, the mark of the value at <paramref name="at" /> in <paramref name="form" />, where the
        /// value comes from among <paramref name="system" />'s settings; a new setting's panel is handed to <paramref name="making" />,
        /// and null once it closes, and <paramref name="built" /> is carried out once an expression built for it is put in the form; the
        /// value of one of <paramref name="states" />, or of each state holding what it takes where none are given, is offered too, held as the field holds an expression.
        /// </summary>
        public static void Source(SprocketEditor editor, AutomationSystem system, FieldSet form, int at, Element mark, Action<ValuesQuestion> making,
            Action built = null, IList<string> states = null)
        {
            var field = form.Field(at);
            var type = SettingTypes.Of(field);
            var shaped = SettingEditor.Of(field);
            states = states ?? Holding(system, type);
            Offer(editor, system, kind => SettingTypes.Fits(field, kind), form.SettingAt(at),
                (setting, said) => form.Choose(at, setting, said),
                () => making(New(editor, system, shaped != null ? shaped.Name : type, Plain(form, at, type), () => mark,
                    made => form.Choose(at, made, Default(editor, system, made)), () => making(null))),
                type == null ? null : (Action)(() => Build(editor, system, form, at, type, built)), form.HeldAt(at).IsExpression,
                states, Taken(form.HeldAt(at)), name => Put(editor, system, form, at, Literal.Worked(new StateOperand(name))),
                type == null ? null : (Action)(() => making(NewState(editor, system, type, Plain(form, at, type), () => mark,
                    name => Put(editor, system, form, at, Literal.Worked(new StateOperand(name))), () => making(null)))));
        }

        // The value at at in form as one of type, as it stands without a setting: what its field holds, or the field's default where
        // a setting gives it, since the field then says the setting's name.
        static Literal Plain(FieldSet form, int at, string type)
        {
            return Read(type, form.SettingAt(at).Length > 0 ? form.Field(at).Default ?? "" : form.ValueAt(at));
        }

        /// <summary>Opens the page the expression giving the value at <paramref name="at" /> in <paramref name="form" /> is changed on, as an expression of <paramref name="system" />, carrying out <paramref name="built" /> once it is put back in the form.</summary>
        public static void Rebuild(SprocketEditor editor, AutomationSystem system, FieldSet form, int at, Action built = null)
        {
            var type = SettingTypes.Of(form.Field(at));
            if (type != null)
                Build(editor, system, form, at, type, built);
        }

        /// <summary>Opens the page the value at <paramref name="at" /> in <paramref name="form" />, of <paramref name="type" />, is built on as an expression of <paramref name="system" />, carrying out <paramref name="built" /> once it is put in the form.</summary>
        public static void Build(SprocketEditor editor, AutomationSystem system, FieldSet form, int at, string type, Action built = null, State made = null)
        {
            var held = form.HeldAt(at);
            var setting = form.SettingAt(at);
            var start = held.IsExpression ? held : setting.Length > 0 ? Literal.Setting(setting)
                : form.ValueAt(at).Trim().Length == 0 ? (Literal?)null : Read(type, form.ValueAt(at));
            editor.Push(new ExpressionPage(editor, system, type, form.Field(at).Of ?? form.LabelOf(at), start, value =>
            {
                Put(editor, system, form, at, value);
                built?.Invoke();
            }, mark: form.Field(at).OfMark, made: made));
        }

        /// <summary>Has the value at <paramref name="at" /> in <paramref name="form" /> be <paramref name="built" />: an expression held, a setting chosen, or a value of its own.</summary>
        public static void Put(SprocketEditor editor, AutomationSystem system, FieldSet form, int at, Literal built)
        {
            if (built.IsExpression)
            {
                form.Choose(at, "", "");
                form.Hold(at, built, ExpressionShown.Of(editor, system, built.Tree), ExpressionShown.Pieces(editor, system, built.Tree));
            }
            else if (built.IsSetting)
            {
                form.Choose(at, built.Text, Default(editor, system, built.Text));
            }
            else
            {
                form.Write(at, built.Said);
            }
        }

        /// <summary>
        /// Shows in <paramref name="form" /> a chip in place of each of <paramref name="fields" /> that <paramref name="given" /> gives
        /// one of <paramref name="system" />'s settings, where there is a system, and holds each expression it gives.
        /// </summary>
        public static void Given(SprocketEditor editor, FieldSet form, AutomationSystem system, IList<Field> fields, IList<Literal> given)
        {
            var at = 0;
            for (var i = 0; i < fields.Count; i++)
            {
                if (system != null && at < given.Count && given[at].IsSetting)
                    form.Choose(i, given[at].Text, Default(editor, system, given[at].Text));
                else if (at < given.Count && given[at].IsExpression && system == null)
                    form.Hold(i, given[at], given[at].Tree.Written);
                else if (at < given.Count && given[at].IsExpression)
                    form.Hold(i, given[at], ExpressionShown.Of(editor, system, given[at].Tree), ExpressionShown.Pieces(editor, system, given[at].Tree));

                at += fields[i].Covers;
            }
        }

        /// <summary>
        /// A panel, hung from what <paramref name="mark" /> finds, asking for a new setting of <paramref name="system" /> holding
        /// <paramref name="kind" />, a type or an editor's name: its name and its default, starting at <paramref name="start" />, where
        /// a default left empty makes every installation choose it. Made as one change, its name is given to <paramref name="made" />;
        /// <paramref name="closed" /> is called as the panel closes either way.
        /// </summary>
        /// <remarks>Its holder hangs it every tick, as any panel.</remarks>
        public static ValuesQuestion New(SprocketEditor editor, AutomationSystem system, string kind, Literal start, Func<Element> mark,
            Action<string> made, Action closed)
        {
            return SettingPanel.New(editor, system, kind, start, mark, (part, none) =>
            {
                editor.MakeSetting(system, part);
                made(part.Id);
            }, closed);
        }

        /// <summary>
        /// The default of the setting <paramref name="setting" /> of <paramref name="system" />, or of one made for it on the page
        /// <paramref name="editor" /> shows, as a person reads it, or empty where it has none.
        /// </summary>
        public static string Default(SprocketEditor editor, AutomationSystem system, string setting)
        {
            var part = editor == null ? system?.FindPart(setting) : editor.SettingNamed(system, setting);
            return part != null && part.HasDefault ? SettingEditor.Said(part, part.Default) : "";
        }

        /// <summary>What a value a person typed reads as, as one of <paramref name="type" />, a duration from its seconds, or a value of its own where it reads as none.</summary>
        public static Literal Read(string type, string said)
        {
            if (type == "text")
                return Literal.Of(said);

            var values = new List<Literal>();
            ValueLine.Read(said, values);
            if (type == "duration")
                return SettingPanel.Held(type, values.Count == 1 ? values[0] : Literal.Of(0L));

            // A flag starts off where what was said is no flag, such as a switch's toggle.
            if (type == "flag")
                return values.Count == 1 && values[0].Kind == ValueKind.Flag ? values[0] : Literal.Of(false);

            return values.Count == 1 ? values[0] : Literal.Of(0L);
        }
    }
}
