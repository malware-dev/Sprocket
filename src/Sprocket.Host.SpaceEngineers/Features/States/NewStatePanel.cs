using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Shell;
using System;
using Lumel;

namespace Sprocket.Host.SpaceEngineers.Features.States
{
    /// <summary>The panel a state is made in where a value is given, asking its name and the value it starts as, of the kind the value is.</summary>
    public static class NewStatePanel
    {
        /// <summary>
        /// A panel, hung from what <paramref name="mark" /> finds, making a state of <paramref name="system" /> that holds
        /// <paramref name="type" />, a setting type or a declared type's name, and starts as <paramref name="start" />;
        /// <paramref name="made" /> is given it, and <paramref name="closed" /> is carried out as the panel closes either way.
        /// </summary>
        public static ValuesQuestion Open(SprocketEditor editor, AutomationSystem system, string type, Literal start, Func<Element> mark,
            Action<State> made, Action closed)
        {
            var texts = editor.Texts;
            var name = Field.Called(texts.StateName);
            name.Entry = FieldInput.Text;
            name.Needed = true;
            name.About = texts.Codex.PickStateNameAbout;
            name.Refusing = said => Taken(editor, system, NameRules.Clean(said)) ? texts.PickStateNameTaken : "";
            var starts = SettingPanel.DefaultField(texts, system, null, type, null, texts.StateStarts, type == "text");
            starts.About = texts.Codex.StateStartsAbout;
            if (!Fits(type, start))
                start = Zero(system, type);

            var free = NumberedName.Free(texts.StateStateNumbered, system.States.Count + editor.Current.StatesMade.Count, taken => Taken(editor, system, taken));
            var question = new ValuesQuestion(editor, null, new[] { name, starts }, new[] { Literal.Of(free), SettingPanel.Shown(type, start) }, mark,
                (values, cancelled) =>
                {
                    closed();
                    if (cancelled || values.Count < 2)
                        return;

                    var called = values[0].Text.Trim();
                    made(new State(called.Length == 0 || Taken(editor, system, called) ? free : called, type == "flag" ? "" : type, SettingPanel.Held(type, values[1])));
                });
            question.Hang();
            return question;
        }

        /// <summary>Whether <paramref name="start" /> is a value of <paramref name="type" />, a setting type or a declared type's name.</summary>
        static bool Fits(string type, Literal start)
        {
            switch (type)
            {
                case "flag":
                    return start.Kind == ValueKind.Flag;
                case "integer":
                case "real":
                    return start.Kind == ValueKind.Integer || start.Kind == ValueKind.Real;
                case "text":
                    return start.Kind == ValueKind.Text;
                case "duration":
                    return start.Kind == ValueKind.Duration;
                default:
                    return start.Kind == ValueKind.Name && !string.IsNullOrEmpty(start.Text);
            }
        }

        /// <summary>The value a state holding <paramref name="type" /> starts as where nothing of its kind is given: off, the first choice, or what a state made new starts at.</summary>
        static Literal Zero(AutomationSystem system, string type)
        {
            var declared = system.FindType(type);
            if (declared != null && declared.Choices.Count > 0)
                return Literal.Name(declared.Choices[0]);

            return type == "flag" ? Literal.Of(false) : StateValueQuestion.Initial(type);
        }

        /// <summary>Whether a state, a type, a slot or a setting of <paramref name="system" />, or a state made on the page shown, is called <paramref name="name" />, in any case.</summary>
        static bool Taken(SprocketEditor editor, AutomationSystem system, string name)
        {
            if (system.HasStateInAnyCase(name) || system.HasTypeInAnyCase(name) || system.FindPartInAnyCase(name) != null || StateReader.IsBuiltInInAnyCase(name))
                return true;

            foreach (var state in editor.Current.StatesMade)
            {
                if (string.Equals(state.Name, name, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }
    }
}
