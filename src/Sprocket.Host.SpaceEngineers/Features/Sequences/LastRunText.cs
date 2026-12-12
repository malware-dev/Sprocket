using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Running;
using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using System.Globalization;

namespace Sprocket.Host.SpaceEngineers.Features.Sequences
{
    /// <summary>The bar's words for how the last run of a sequence ended and what it skipped.</summary>
    public sealed class LastRunText
    {
        readonly Sequence _sequence;
        int _busy;
        int _off;
        RunRefusal _why;
        Sequence _held;
        string _skips = "";
        string _calledOff;
        StopCause _stoppedBy;
        int _stoppedAt;
        int _stoppedFrom;

        /// <summary>The words about the runs of <paramref name="sequence" />.</summary>
        public LastRunText(Sequence sequence)
        {
            _sequence = sequence;
        }

        /// <summary>Has the skips joined again the next time they are asked for.</summary>
        public void Forget()
        {
            _busy = -1;
        }

        /// <summary>What stopped the last run and where, in one line.</summary>
        /// <remarks>Called every tick while it is the status; makes a new line only when the stop changes.</remarks>
        public string CalledOff(Texts texts, SequenceRunner state)
        {
            if (state.StoppedBy == _stoppedBy && state.StoppedAt == _stoppedAt && state.StoppedFrom == _stoppedFrom
                && _calledOff != null)
            {
                return _calledOff;
            }

            _stoppedBy = state.StoppedBy;
            _stoppedAt = state.StoppedAt;
            _stoppedFrom = state.StoppedFrom;
            _calledOff = SequenceText.CalledOff(texts, _sequence, state);
            return _calledOff;
        }

        /// <summary>
        /// What was asked for and did not happen, and why not, as Markdown in one line: <paramref name="busy" /> starts missed
        /// while it ran, naming <paramref name="held" /> where the last was held by it, then <paramref name="off" /> starts
        /// refused, the last for <paramref name="why" />.
        /// </summary>
        /// <remarks>Called every tick; makes a new line only when a count, the reason or the holder changes.</remarks>
        public string Skips(Texts texts, int busy, int off, RunRefusal why, Sequence held)
        {
            if (busy == _busy && off == _off && why == _why && held == _held)
                return _skips;

            _busy = busy;
            _off = off;
            _why = why;
            _held = held;

            var missed = "";
            if (busy > 0)
            {
                missed = busy == 1
                    ? NamedText.Words(texts.SequenceSkippedBusyOne)
                    : NamedText.Fill(texts.SequenceSkippedBusy, NamedText.Value("busy", busy.ToString(CultureInfo.InvariantCulture)));
                if (held != null)
                    missed += ", " + NamedText.Fill(texts.SequenceHeldBy, NamedText.Name("name", MarkImages.Sequence, SequenceText.Called(texts, held)));
            }

            if (off == 0)
                _skips = missed;
            else if (busy == 0)
                _skips = Refused(texts, off, why, texts.SequenceRefusedOne, texts.SequenceRefused, texts.SequenceRefusedOnePlain, texts.SequenceRefusedPlain);
            else
                _skips = missed + ", " + Refused(texts, off, why, texts.SequenceAlsoRefusedOne, texts.SequenceAlsoRefused,
                    texts.SequenceAlsoRefusedOnePlain, texts.SequenceAlsoRefusedPlain);

            return _skips;
        }

        /// <summary>
        /// <paramref name="off" /> starts refused, in <paramref name="one" /> or <paramref name="many" /> with the reason
        /// <paramref name="why" /> gives, or in <paramref name="onePlain" /> or <paramref name="manyPlain" /> where it gives none.
        /// </summary>
        static string Refused(Texts texts, int off, RunRefusal why, string one, string many, string onePlain, string manyPlain)
        {
            var count = NamedText.Value("off", off.ToString(CultureInfo.InvariantCulture));
            var reason = While(texts, why);
            if (reason == null)
                return off == 1 ? NamedText.Words(onePlain) : NamedText.Fill(manyPlain, count);

            var said = NamedText.Inner("why", NamedText.Words(reason));
            return off == 1 ? NamedText.Fill(one, said) : NamedText.Fill(many, count, said);
        }

        /// <summary>The words for what kept a sequence from starting for <paramref name="why" />, or null where no reason is known.</summary>
        static string While(Texts texts, RunRefusal why)
        {
            switch (why)
            {
                case RunRefusal.SystemOff:
                    return texts.SequenceWhileSystemOff;
                case RunRefusal.InstallationOff:
                    return texts.SequenceWhileInstallationOff;
                case RunRefusal.Unpowered:
                    return texts.SequenceWhileUnpowered;
                case RunRefusal.EmptySlot:
                    return texts.SequenceWhileSlotEmpty;
                case RunRefusal.Uninstalled:
                    return texts.SequenceWhileModMissing;
                default:
                    return null;
            }
        }
    }
}
