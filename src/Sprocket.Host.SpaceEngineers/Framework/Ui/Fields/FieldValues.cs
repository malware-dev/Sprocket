using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using System;
using System.Collections.Generic;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Fields
{
    /// <summary>What a list of fields asks for and the values given for them: which a panel asks, and putting its answers back among the rest.</summary>
    public static class FieldValues
    {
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

        /// <summary>Whether <paramref name="values" />, said by one part, are one expression other than a state alone, which the page it is built on changes.</summary>
        public static bool IsBuilt(IList<Literal> values) => values.Count == 1 && values[0].IsExpression && !(values[0].Tree is StateOperand);
    }
}
