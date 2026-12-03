using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using System;

namespace Sprocket.Host.SpaceEngineers.Features.Sequences
{
    /// <summary>The menu a sequence a step or a trigger runs or stops is chosen in, under the part pressed.</summary>
    public static class SequenceMenu
    {
        /// <summary>
        /// Offers the sequences of <paramref name="system" /> other than <paramref name="skipped" />, <paramref name="current" />
        /// marked: to stop where <paramref name="stops" /> says so, saying so where there is none; to run otherwise, after a new
        /// sequence and a line. <paramref name="chosen" /> is given the number of another one chosen, and <paramref name="fresh" />
        /// is carried out where a new sequence is.
        /// </summary>
        public static void Offer(SprocketEditor editor, AutomationSystem system, Sequence skipped, bool stops, int current, Action<int> chosen, Action fresh)
        {
            var texts = editor.Texts;
            var sequences = system.Sequences;
            var others = skipped == null ? sequences.Count : sequences.Count - 1;
            editor.AskHere(stops && others < 1 ? texts.SequenceStopNone : "");
            if (!stops)
            {
                editor.Answer(texts.PickNewSequence, fresh);
                if (others > 0)
                    editor.AnswerRule();
            }

            for (var i = 0; i < sequences.Count; i++)
            {
                var other = sequences[i];
                if (other == skipped)
                    continue;

                var number = other.Number;
                editor.AnswerName(SequenceText.Called(texts, other), Symbols.Sequence, delegate
                {
                    if (number != current)
                        chosen(number);
                }, number == current);
            }
        }
    }
}
