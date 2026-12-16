using Sprocket.Host.SpaceEngineers.Features.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Running;
using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using System;
using System.Collections.Generic;
using Lumel;
using Lumel.Input;
using Lumel.Text;

namespace Sprocket.Host.SpaceEngineers.Features.States
{
    /// <summary>
    /// What one of a logic system's states can be set to or compared with, as words to choose between: its type's choices, or
    /// on and off for a flag, then the other states that hold the same.
    /// </summary>
    public static class StateValueQuestion
    {
        /// <summary>
        /// The fields the selector asks a step setting <paramref name="state" /> for where <paramref name="tests" /> is false: the
        /// value it is set to, which may stand empty until it is given, since Done waits for it. A test of it asks first how it compares.
        /// <paramref name="made" /> is a type being made for it, not yet the system's.
        /// </summary>
        public static List<Field> Fields(Texts texts, AutomationSystem system, State state, bool tests, DeclaredType made = null)
        {
            var fields = tests ? ComparisonQuestion.StateFields(state.IsOrdered) : new List<Field>();
            if (state.IsBuiltIn)
            {
                var typed = SettingPanel.DefaultField(texts, system, null, state.Type, null, texts.PickStateValue, true);
                typed.About = texts.Codex.PickStateTypedValueAbout;
                typed.Of = state.Name;
                typed.OfMark = MarkImages.State;
                fields.Add(typed);
                return fields;
            }

            var words = Words(system, state, made);
            // A host's type shows its choices as a player reads them.
            var value = Field.Among(texts.PickStateValue, HostTypeWords.Is(state.Type) ? HostTypeWords.Choices(state.Type) : words, words);
            value.About = texts.Codex.PickStateFixedValueAbout;
            value.Of = state.Name;
            value.OfMark = MarkImages.State;
            value.Entry = FieldInput.Name;
            value.Default = "";
            fields.Add(value);
            return fields;
        }

        /// <summary>
        /// The values <paramref name="state" /> can be given or compared with, in the order they are written; <paramref name="made" />
        /// is a type being made for it, not yet the system's.
        /// </summary>
        public static List<string> Words(AutomationSystem system, State state, DeclaredType made = null)
        {
            return Choices(system, state, made);
        }

        /// <summary>
        /// The other states of <paramref name="system" /> whose value <paramref name="state" /> can hold, as
        /// <see cref="SettingTypes.Fits(string, string)" /> fits a value to a type, in the order they are written.
        /// </summary>
        public static List<string> Others(AutomationSystem system, State state)
        {
            var others = new List<string>();
            foreach (var other in system.States)
            {
                if (other != state && SettingTypes.Fits(TypeOf(state), TypeOf(other)))
                    others.Add(other.Name);
            }

            return others;
        }

        // The type the language names state's values by.
        static string TypeOf(State state) => state.IsFlag ? "flag" : state.Type;

        /// <summary>
        /// The value <paramref name="word" />, one of the words of <paramref name="state" />, gives; false where it is none of
        /// them. <paramref name="made" /> is a type being made for it, not yet the system's.
        /// </summary>
        public static bool Read(AutomationSystem system, State state, string word, out Literal value, DeclaredType made = null)
        {
            value = default(Literal);
            if (state.IsBuiltIn)
            {
                if (string.IsNullOrEmpty(word) && state.Kind != ValueKind.Text)
                    return false;

                value = SettingPanel.Held(state.Type, SettingSources.Read(state.Type, word ?? ""));
                if (State.Takes(state.Kind, value.Kind))
                {
                    value = StateValues.Held(state, value);
                    return true;
                }

                value = default(Literal);
                return false;
            }

            var at = Choices(system, state, made).IndexOf(word);
            if (at < 0)
                return false;

            value = state.IsFlag ? Literal.Of(at == 0) : Literal.Name(word);
            return true;
        }

        /// <summary>
        /// The part of a sentence saying the value the state <paramref name="named" /> of <paramref name="system" /> is given or
        /// compared with, pressed to <paramref name="opens" />, its link to <paramref name="sources" />: <paramref name="value" />, an
        /// expression among them, or the state <paramref name="other" /> where it is not empty.
        /// </summary>
        public static SentenceSlot Part(AutomationSystem system, string named, Literal value, string other, ICommand opens, ICommand sources, ArgumentRole role)
        {
            if (!string.IsNullOrEmpty(other))
                return new SystemStateSlot(other, opens, role) { Sources = sources };

            var state = system?.FindState(named);
            var words = state == null ? new List<string>() : Words(system, state);
            return new ArgumentsSlot(new[] { value }, new[] { Field.Among(named, words, words) }, opens, role) { Sources = sources };
        }

        /// <summary>
        /// Offers the values the state <paramref name="named" /> of <paramref name="system" /> can hold in a menu under the part
        /// pressed, <paramref name="value" /> marked where <paramref name="other" /> is empty. <paramref name="chosen" /> is given a
        /// value chosen other than the one it has; <paramref name="picks" /> opens the selector where the state is not the system's.
        /// A state holding a number, a text or a duration is given its value in a panel instead, opening on what it is set to or
        /// compared with, handed to <paramref name="asking" /> to hang, as a new setting's panel is. A value that is an expression
        /// opens the page it is built on.
        /// </summary>
        public static void Offer(SprocketEditor editor, AutomationSystem system, string named, Literal value, string other, Func<Element> part,
            Action<Literal> chosen, Action picks, Action<PartQuestion> asking)
        {
            var state = system?.FindState(named);
            if (state == null)
            {
                picks();
                return;
            }

            var taken = string.IsNullOrEmpty(other);
            // A value missing is given as any other: it is no expression to build on.
            var missing = taken && value.IsExpression && value.Tree is MissingOperand;
            if (missing)
                value = default(Literal);
            else if (taken && value.IsExpression)
            {
                Build(editor, system, state, value, chosen);
                return;
            }

            if (SettingSources.Choose(editor, system, state.IsFlag ? "flag" : state.Type, taken ? value : Of(other), First(system, state), part, chosen, made => asking(made)))
                return;

            if (state.Type == "duration")
            {
                asking(Timed(editor, system, state, value, other, missing, part, chosen));
                return;
            }

            if (state.IsBuiltIn)
            {
                asking(Given(editor, system, state, taken ? value : Of(other), part, chosen, Others(system, state)));
                return;
            }

            var under = part?.Invoke();
            if (under != null)
                editor.AskUnder("", under);
            else
                editor.AskHere("");
            foreach (var word in Words(system, state))
            {
                Literal now;
                Read(system, state, word, out now);
                var marked = taken && !missing && now.Said == value.Said;
                editor.Answer(word, delegate
                {
                    if (!marked)
                        chosen(now);
                }, marked);
            }
        }

        /// <summary>
        /// Asks under the part pressed where the value the state <paramref name="named" /> of <paramref name="system" /> is given or
        /// compared with comes from, the source it has now marked: a fixed value, offered as the state's own values are,
        /// then in a blueprint a setting, the value of another state, and an expression. <paramref name="chosen" /> is given the
        /// source chosen, the value of another state as the expression reading it alone; <paramref name="picks" /> opens the selector
        /// where the state is not the system's. A state holding a number, a text or a duration asks from the mark of its panel, handed
        /// to <paramref name="asking" /> to hang.
        /// </summary>
        public static void Sources(SprocketEditor editor, AutomationSystem system, string named, Literal value, string other, Func<Element> part,
            Action<Literal> chosen, Action picks, Action<PartQuestion> asking)
        {
            var state = system?.FindState(named);
            if (state == null)
            {
                picks();
                return;
            }

            var taken = string.IsNullOrEmpty(other);
            if (state.Type == "duration")
            {
                var timed = Timed(editor, system, state, value, other, taken && value.IsExpression && value.Tree is MissingOperand, part, chosen);
                asking(timed);
                timed.Panel.AskSource();
                return;
            }

            if (state.IsBuiltIn)
            {
                var panel = Given(editor, system, state, taken ? value : Of(other), part, chosen, Others(system, state));
                asking(panel);
                panel.Form.MarkOf(0)?.Command?.Execute();
                return;
            }

            var type = state.IsFlag ? "flag" : state.Type;
            var setting = taken && value.IsSetting ? value.Text : "";
            Literal first;
            Read(system, state, Words(system, state)[0], out first);
            var start = taken && !value.IsExpression && !value.IsSetting ? value : first;
            SettingSources.Offer(editor, system, kind => SettingTypes.Fits(type, kind), setting,
                (chose, said) =>
                {
                    if (chose.Length == 0)
                        Offer(editor, system, named, taken && !value.IsExpression && !value.IsSetting ? value : Literal.Worked(new MissingOperand()), "", part, chosen, picks, asking);
                    else if (chose != setting)
                        chosen(Literal.Setting(chose));
                },
                () => asking(SettingSources.New(editor, system, type, start, part, made => chosen(Literal.Setting(made)), delegate { })),
                () => Build(editor, system, state, taken ? value : (Literal?)null, chosen), !taken || value.IsExpression,
                Others(system, state), other ?? "", name => chosen(Of(name)),
                () => asking(SettingSources.NewState(editor, system, type, start, part, name => chosen(Of(name)), delegate { })));
        }

        /// <summary>
        /// Asks in the panel a duration is given in, hung from what <paramref name="part" /> finds, for the duration the state
        /// <paramref name="state" /> of <paramref name="system" /> is set to or compared with, opening on <paramref name="now" />, on the
        /// setting it is, on the starting value of the state <paramref name="other" /> it takes, or empty where it is
        /// <paramref name="missing" />; <paramref name="chosen" /> is given the duration, setting, state or expression chosen.
        /// </summary>
        static DurationQuestion Timed(SprocketEditor editor, AutomationSystem system, State state, Literal now, string other, bool missing,
            Func<Element> part, Action<Literal> chosen)
        {
            var start = now.Kind == ValueKind.Duration ? now.Duration : state.Start.Kind == ValueKind.Duration ? state.Start.Duration : Duration.OfSeconds(1);
            if (!string.IsNullOrEmpty(other))
                start = StateOperand.Starting(system, new StateOperand(other), start);

            // The panel's own marks carry out the last two answers, so the question is made by the time either runs.
            // ReSharper disable AccessToModifiedClosure, PossibleNullReferenceException
            DurationQuestion question = null;
            question = new DurationQuestion(editor, system, start, now.IsSetting ? now.Text : "", false, part,
                (duration, setting, cancelled) =>
                {
                    if (cancelled)
                        return;
                    if (!string.IsNullOrEmpty(setting))
                        chosen(Literal.Setting(setting));
                    else if (duration.HasValue)
                        chosen(Literal.Of(duration.Value));
                },
                () =>
                {
                    question.Finish(true);
                    Build(editor, system, state, missing ? (Literal?)null : now, chosen);
                },
                name =>
                {
                    question.Finish(true);
                    chosen(Of(name));
                }, Others(system, state));
            // ReSharper restore AccessToModifiedClosure, PossibleNullReferenceException
            if (missing)
                question.Panel.Clear();
            question.Hang();
            return question;
        }

        /// <summary>The value of the state <paramref name="other" />, as the expression reading it alone.</summary>
        public static Literal Of(string other) => Literal.Worked(new StateOperand(other));

        /// <summary>The first value <paramref name="state" /> of <paramref name="system" /> offers, or a plain value of its type where it offers no words.</summary>
        static Literal First(AutomationSystem system, State state)
        {
            var words = Words(system, state);
            var type = state.IsFlag ? "flag" : state.Type;
            Literal first;
            return words.Count > 0 && Read(system, state, words[0], out first) ? first : SettingSources.Read(type, "");
        }

        /// <summary>Opens the page the value of <paramref name="state" /> is built on as an expression, from <paramref name="start" /> where there is one, and gives <paramref name="chosen" /> what it is done with.</summary>
        static void Build(SprocketEditor editor, AutomationSystem system, State state, Literal? start, Action<Literal> chosen)
        {
            editor.Push(new ExpressionPage(editor, system, state.IsFlag ? "flag" : state.Type, state.Name, start, chosen, mark: MarkImages.State));
        }

        /// <summary>
        /// A panel, hung from what <paramref name="part" /> finds, giving <paramref name="state" />, which holds a number, a text or
        /// a duration, a value in one field of its type, opening on <paramref name="now" />, its mark offering the settings that
        /// fit where <paramref name="sourced" />, and the value of each of <paramref name="others" />, where given; <paramref name="chosen" />
        /// is given the value it closes on, the value of another state as the expression reading it alone.
        /// </summary>
        /// <remarks>Its holder hangs it every tick, as any panel.</remarks>
        public static ValuesQuestion Given(SprocketEditor editor, AutomationSystem system, State state, Literal now, Func<Element> part,
            Action<Literal> chosen, IList<string> others, bool sourced = true)
        {
            var texts = editor.Texts;
            var fields = new[] { SettingPanel.DefaultField(texts, system, null, state.Type, null, texts.PickStateValue, false) };
            fields[0].About = texts.Codex.PickStateTypedValueAbout;
            fields[0].Of = state.Name;
            fields[0].OfMark = MarkImages.State;
            var question = new ValuesQuestion(editor, sourced ? system : null, fields, new[] { SettingPanel.Shown(state.Type, now) }, part, (values, cancelled) =>
            {
                if (cancelled)
                    return;
                if (values.Count > 0)
                    chosen(values[0].IsSetting || values[0].IsExpression ? values[0] : SettingPanel.Held(state.Type, values[0]));
            });
            question.States = others;
            question.Hang();
            return question;
        }

        /// <summary>How a player reads the type <paramref name="type" /> a state holds: on or off, a kind of value, a declared type's name, or a host's type of choices by its word.</summary>
        public static string Holding(Texts texts, string type)
        {
            switch (type ?? "")
            {
                case "": return texts.StateFlag;
                case "integer": return texts.SettingKindInteger;
                case "real": return texts.SettingKindReal;
                case "text": return texts.SettingKindText;
                case "duration": return texts.SettingKindDuration;
            }

            return HostTypeWords.Is(type) ? HostTypeWords.Said(texts, type) : type;
        }

        /// <summary>The value a state made to hold the built-in <paramref name="type" /> starts at: nought, an empty text, or a second.</summary>
        public static Literal Initial(string type)
        {
            switch (type)
            {
                case "integer": return Literal.Of(0L);
                case "real": return Literal.Of(0.0);
                case "duration": return Literal.Of(Duration.OfSeconds(1));
            }

            return Literal.Of("");
        }

        /// <summary>A flag starting off, which a state made new starts as.</summary>
        public static StateStart Off => new StateStart(Literal.Of(false).Said, Literal.Of(false), "");

        /// <summary>
        /// Every value a state of <paramref name="system" /> can start at: on and off, then each type's choices, then those of
        /// <paramref name="made" />, a type being made and not yet the system's; only the values of the type
        /// <paramref name="only" /> where it is not null, empty for on and off alone, which may be a host's type.
        /// </summary>
        /// <remarks>Where every type's values are offered, a choice is said with its type where another value is said the same.</remarks>
        public static List<StateStart> Starts(Texts texts, AutomationSystem system, string only, DeclaredType made = null)
        {
            var types = new List<DeclaredType>(system.Types);
            if (made != null)
                types.Add(made);

            var starts = new List<StateStart>();
            if (string.IsNullOrEmpty(only))
            {
                starts.Add(new StateStart(Literal.Of(true).Said, Literal.Of(true), ""));
                starts.Add(Off);
                if (only != null)
                    return starts;
            }

            // A host's type is offered only where it is asked for, its choices as a player reads them.
            var host = HostTypeWords.Is(only) ? HostNamespaces.FindType(only) : null;
            for (var i = 0; host != null && i < host.Choices.Length; i++)
                starts.Add(new StateStart(host.Shown(i), Literal.Name(host.Choices[i]), only));

            foreach (var type in types)
            {
                if (only != null && type.Name != only)
                    continue;

                foreach (var choice in type.Choices)
                {
                    var word = only == null && Shared(types, type, choice) ? Template.Fill(Template.Fill(texts.PickChoiceOfType, "choice", choice), "type", type.Name) : choice;
                    starts.Add(new StateStart(word, Literal.Name(choice), type.Name));
                }
            }

            return starts;
        }

        /// <summary>Whether <paramref name="choice" /> of <paramref name="type" /> is said the same as a value of another of <paramref name="types" />, or as a flag.</summary>
        static bool Shared(IList<DeclaredType> types, DeclaredType type, string choice)
        {
            if (choice == Literal.Of(true).Said || choice == Literal.Of(false).Said)
                return true;

            foreach (var other in types)
            {
                if (other != type && other.Has(choice))
                    return true;
            }

            return false;
        }

        /// <summary>The values <paramref name="state" /> holds: on and off for a flag, its type's choices otherwise, a declared or a host's type, the type <paramref name="made" /> where it is that one.</summary>
        static List<string> Choices(AutomationSystem system, State state, DeclaredType made = null)
        {
            if (state.IsFlag)
                return new List<string> { Literal.Of(true).Said, Literal.Of(false).Said };

            var choices = made != null && made.Name == state.Type ? made.Choices : system.ChoicesOf(state.Type);
            return choices == null ? new List<string>() : new List<string>(choices);
        }
    }
}
