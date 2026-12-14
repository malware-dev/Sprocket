using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Model;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Fields
{
    /// <summary>Which type of setting may stand in for a value a field asks for.</summary>
    public static class SettingTypes
    {
        /// <summary>
        /// The type a setting standing in for what <paramref name="field" /> asks for holds, as the language names it: <c>flag</c>,
        /// <c>text</c>, <c>integer</c>, <c>real</c>, <c>duration</c>, a declared type or a host's type of choices, such as
        /// <c>sprocket.door_status</c>; or null where no setting can.
        /// </summary>
        /// <remarks>
        /// A value of several parts, such as a color's channels, a host's words of no type, or choices of a type no setting holds,
        /// such as what a stuck step does, has no setting of its type, except two
        /// words meaning on and off, which hold a flag, and a switch offering the game's toggle beside on and off, which a flag sets
        /// on or off.
        /// </remarks>
        public static string Of(Field field)
        {
            if (field.HoldsOnOff || Flips(field))
                return "flag";

            if (field.Holds != null)
                return field.Holds;

            if (field.Choices != null)
            {
                var named = HostNamespaces.FullName(field.Choices);
                return HostNamespaces.FindType(named) != null ? named : null;
            }

            if (field.Covers != 1 || field.TakesSlots || field.Edits == FieldEditor.Chosen && field.Words != null && field.Words.Count > 0)
                return null;

            switch (field.Entry)
            {
                case FieldInput.Integer:
                    return "integer";
                case FieldInput.Real:
                    return "real";
                case FieldInput.Text:
                    return "text";
            }

            return null;
        }

        /// <summary>Whether <paramref name="field" /> is a switch offering on, off and the game's toggle.</summary>
        static bool Flips(Field field)
        {
            return field.Edits == FieldEditor.Chosen && field.Words != null && field.Words.Count == 3 && field.Words.Contains(EntityAction.Toggle)
                && field.Words.Contains(Literal.Of(true).Said) && field.Words.Contains(Literal.Of(false).Said);
        }

        /// <summary>Whether a setting holding <paramref name="type" /> may stand in for what <paramref name="field" /> asks for: one of its type, an integer for a real, or any value for text, which converts it.</summary>
        public static bool Fits(Field field, string type)
        {
            var wanted = Of(field);
            return wanted != null && Fits(wanted, type);
        }

        /// <summary>Whether a value of the type <paramref name="type" /> may stand where the type <paramref name="wanted" /> is asked for: one of its type, an integer for a real, or any value for text, which converts it.</summary>
        public static bool Fits(string wanted, string type)
        {
            return State.Suits(wanted, type);
        }
    }
}
