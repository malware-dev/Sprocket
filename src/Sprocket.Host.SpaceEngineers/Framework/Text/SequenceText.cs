using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Game.Wiring;
using Sprocket.Host.SpaceEngineers.Framework.Language.Format.Repairs;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Running;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Shell;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using System;
using System.Collections.Generic;
using System.Globalization;
using Lumel.Text;

namespace Sprocket.Host.SpaceEngineers.Framework.Text
{
    /// <summary>
    /// The words for a sequence where a person can only read it: a list row, a heading, a caption.
    /// </summary>
    public static class SequenceText
    {
        // The program's own word for a sequence nobody has named.
        const string Written = "Sequence ";


        /// <summary>
        /// What a trigger does: run a sequence or stop one.
        /// </summary>
        /// <remarks>
        /// Its blocks are named as <paramref name="through" /> fills them, or as written where that is null.
        /// </remarks>
        public static string Runs(Bindings bindings, AutomationSystem system, Trigger trigger, SystemInstance through)
        {
            Sequence sequence = system?.FindSequence(trigger.Runs);
            if (sequence == null)
                return trigger.Stops ? "stops a sequence that was deleted" : "runs a sequence that was deleted";

            return (trigger.Stops ? "stops " : "runs ") + (sequence.HasName ? sequence.Name : Written + sequence.Number);
        }


        /// <summary>
        /// The whole first line: "When the hangar door finishes opening".
        /// </summary>
        /// <remarks>
        /// Its blocks are found through <paramref name="bindings" /> as <paramref name="through" /> fills the slots, or as written
        /// where that is null, and named by those blocks, or by the slots' own names where <paramref name="slotted" />, as a row
        /// names them.
        /// </remarks>
        public static string Trigger(Automation program, Bindings bindings, AutomationSystem system, Trigger trigger,
            SystemInstance through, bool slotted = false, Func<Expression, string> shown = null)
        {
            var moment = trigger as MomentTrigger;
            if (moment != null && moment.Sources.Count > 0)
            {
                var when = moment as WhenTrigger;
                var sources = SystemInstance.Through(through, moment.Sources);
                var named = slotted ? moment.Sources : null;
                if (when != null && !Watched(bindings, when, sources))
                    return $"When {Compared(bindings, when, sources, named, shown)}";

                var all = when != null && when.Quantifier == Quantifier.All;
                var happening = Happening(bindings, Vocabulary.EventOf(program, bindings, system, moment, through), sources);
                return $"When {Named(bindings, sources, all, named)} {(all && sources.Count > 1 ? SentenceText.Plural(happening) : happening)}";
            }

            var expressed = trigger as ExpressionTrigger;
            if (expressed != null)
                return $"When {Shown(expressed.Condition, shown)}";

            var every = trigger as EveryTrigger;
            if (every != null)
                return every.IntervalExpression != null ? $"Every {Shown(every.IntervalExpression, shown)}" : $"Every {DurationText(every.Interval, every.IntervalSetting, through, true)}";

            // A signal trigger naming nothing is answered from the construct's toolbars, so the line says so.
            return trigger is SignalTrigger ? "When something on this construct starts it" : SentenceText.Empty;
        }


        /// <summary>The words for the moment <paramref name="key" /> names on <paramref name="sources" />, or an unfilled gap.</summary>
        static string Happening(Bindings bindings, MemberKey key, IList<string> sources)
        {
            var happening = Vocabulary.Find(Vocabulary.EventsFor(bindings, sources), key);
            return happening == null ? SentenceText.Empty : happening.Text;
        }


        /// <summary>What to call a sequence nobody has renamed: "Sequence 3".</summary>
        public static string DefaultName(Texts texts, int number)
        {
            return Template.Fill(texts.SequenceNumbered, "number", number.ToString(CultureInfo.InvariantCulture));
        }


        /// <summary>The name a new sequence of <paramref name="system" /> is given: "Sequence 4", the first number free, counting on from the sequences there are.</summary>
        public static string NewName(Texts texts, AutomationSystem system)
        {
            var sequences = system.Sequences;
            return NumberedName.Free(texts.SequenceNumbered, sequences.Count, wanted =>
            {
                foreach (var sequence in sequences)
                {
                    if (sequence.Name == wanted)
                        return true;
                }

                return false;
            });
        }

        /// <summary>What a sequence is called: its name, or its number where it has none.</summary>
        public static string Called(Texts texts, Sequence sequence)
        {
            return sequence.HasName ? sequence.Name : DefaultName(texts, sequence.Number);
        }


        /// <summary>What <paramref name="status" /> is said as, in <paramref name="texts" />.</summary>
        public static string Status(Texts texts, SequenceStatus status)
        {
            if (status == SequenceStatus.Off)
                return texts.SequenceOff;
            if (status == SequenceStatus.Running)
                return texts.SequenceRunning;
            if (status == SequenceStatus.RunningWaiting)
                return texts.SequenceRunningWaiting;
            if (status == SequenceStatus.Stopped)
                return texts.SequenceStopped;

            // One word for idle and for never run: only a run in progress is written to the save, so
            // after a load the two cannot be told apart.
            return texts.SequenceReady;
        }


        /// <summary>
        /// What the one button that starts and stops a sequence promises while the sequence is not running, facing the way that starts it.
        /// </summary>
        public static string Starts(Texts texts)
        {
            return texts.Codex.SequenceRunNow;
        }

        /// <summary>Why the button that starts <paramref name="sequence" /> on <paramref name="instance" /> cannot be pressed: the switch that is off, or null where both are on.</summary>
        public static string RunLocked(Texts texts, Sequence sequence, SystemInstance instance)
        {
            if (sequence.CanRun(instance))
                return null;

            return sequence.System != null && !sequence.System.Enabled ? texts.Codex.SequenceRunSystemOff : texts.Codex.SequenceRunInstallationOff;
        }

        /// <summary>What the one button that starts and stops a sequence promises while the sequence is running, facing the way that stops it.</summary>
        public static string Stops(Texts texts)
        {
            return texts.Codex.SequenceStopNow;
        }

        /// <summary>The row that opens the field, which says what pressing it is for.</summary>
        public static string Giving()
        {
            return "Say what to give it";
        }

        /// <summary>What stopped the last run of <paramref name="sequence" />, and at which step: "stopped at step 4 by Cycle Out".</summary>
        public static string CalledOff(Texts texts, Sequence sequence, SequenceRunner state)
        {
            var step = Row(sequence, state.StoppedAt).ToString(CultureInfo.InvariantCulture);
            if (state.StoppedBy == StopCause.Hand)
                return NamedText.Fill(texts.SequenceStoppedByHand, NamedText.Value("step", step));

            if (state.StoppedBy == StopCause.Trigger)
                return NamedText.Fill(texts.SequenceStoppedByTrigger, NamedText.Value("step", step));

            if (state.StoppedBy == StopCause.Switch)
                return NamedText.Fill(texts.SequenceStoppedBySwitch, NamedText.Value("step", step));

            var system = sequence.System;
            var from = system?.FindSequence(state.StoppedFrom);
            return NamedText.Fill(texts.SequenceStoppedBySequence, NamedText.Value("step", step),
                NamedText.Name("sequence", MarkImages.Sequence, from == null ? DefaultName(texts, state.StoppedFrom) : Called(texts, from)));
        }

        /// <summary>What is wrong with <paramref name="sequence" />, letting whatever is at fault speak for itself where it can.</summary>
        public static string Problem(Texts texts, SequenceFault fault, Sequence sequence)
        {
            var system = sequence?.System;
            if (fault.Problem == SequenceProblem.EmptySlot)
                return NamedText.Fill(texts.ProblemEmptySlot, NamedText.Name("slot", SlotMark(system, fault.Which), fault.Which));

            if (fault.AwaitsNamespace)
                return NamedText.Fill(texts.ProblemUninstalled, NamedText.Value("namespace", fault.Which));

            if (fault.Problem == SequenceProblem.NeverTriggered)
                return Unstarted(texts, fault.Unwired, fault.Which);

            if (fault.Problem == SequenceProblem.Unable && !string.IsNullOrEmpty(fault.Which))
                return NamedText.Fill(texts.ProblemBlockOff, NamedText.Name("block", MarkImages.Block, fault.Which));

            if (fault.Problem == SequenceProblem.Stalled && !string.IsNullOrEmpty(fault.Which))
                return NamedText.Fill(texts.ProblemBlockStalled, NamedText.Name("block", MarkImages.Block, fault.Which));

            if (fault.Problem == SequenceProblem.AwaitingAnswer && !string.IsNullOrEmpty(fault.Which))
                return NamedText.Fill(texts.ProblemBlockAwaitingAnswer, NamedText.Name("block", MarkImages.Block, fault.Which));

            if (fault.Problem == SequenceProblem.Unanswered)
                return NamedText.Fill(texts.ProblemUnanswered, NamedText.Name("block", MarkImages.Block, fault.Which ?? ""));

            if (fault.Problem == SequenceProblem.Unstarted)
                return NamedText.Fill(fault.Step == SequenceFault.Trigger ? texts.ProblemTriggerUnstarted : texts.ProblemUnstarted, NamedText.Name("state", MarkImages.State, fault.Which));

            if (fault.Problem == SequenceProblem.Unfilled && !string.IsNullOrEmpty(fault.Which))
                return NamedText.Fill(fault.Step == SequenceFault.Trigger ? texts.ProblemTriggerOptionMissing : texts.ProblemOptionMissing, NamedText.Value("name", fault.Which));

            if (fault.Problem == SequenceProblem.Ambiguous)
                return NamedText.Fill(texts.ProblemAmbiguous, NamedText.Value("name", fault.Which));

            if (fault.Problem == SequenceProblem.Mistyped && !string.IsNullOrEmpty(fault.Which))
                return NamedText.Fill(fault.Step == SequenceFault.Trigger ? texts.ProblemTriggerOptionWrong : texts.ProblemOptionWrong, NamedText.Value("name", fault.Which));

            if (fault.Problem == SequenceProblem.PassedOver)
                return NamedText.Fill(texts.ProblemPassedOver, NamedText.Name("block", MarkImages.Block, fault.Which));

            if (fault.Problem == SequenceProblem.MissingFacet)
                return NamedText.Fill(texts.ProblemMissingScreen, NamedText.Name("block", MarkImages.Block, fault.Which));

            // An abort says what its player wrote, and only where nothing was written that it ended the run.
            if (fault.Problem == SequenceProblem.Aborted || fault.Problem == SequenceProblem.AbortedWarning || fault.Problem == SequenceProblem.AbortedProblem)
                return NamedText.Words(string.IsNullOrEmpty(fault.Which) ? texts.ProblemAborted : fault.Which);

            var repair = ProgramRepairs.Of(fault.Problem);
            if (repair != null)
                return repair.Warning(texts, fault);

            if (fault.Problem == SequenceProblem.MissingSource && !string.IsNullOrEmpty(fault.Which))
                return NamedText.Fill(texts.ProblemSourceLost, NamedText.Name("block", MarkImages.Block, fault.Which));

            if ((fault.Problem == SequenceProblem.MissingTarget || fault.Problem == SequenceProblem.MissingGate) && !string.IsNullOrEmpty(fault.Which))
                return NamedText.Fill(texts.ProblemBlockLost, NamedText.Name("block", MarkImages.Block, fault.Which));

            return fault.Because.Exists ? TroubleText.Of(texts, fault.Because, fault.Which) : NamedText.Words(Problem(texts, fault.Problem));
        }

        /// <summary>What is wrong with <paramref name="sequence" /> and where, for a line about the whole of its logic system.</summary>
        public static string Failing(Texts texts, SequenceFault fault, Sequence sequence)
        {
            return Failing(texts, fault, sequence.HasName ? sequence.Name : "", Row(sequence, fault.Step));
        }

        /// <summary>
        /// What is wrong and where, for a line about the whole of a logic system: in the sequence called
        /// <paramref name="sequence" />, or one with no name where it is empty, at the step whose row is <paramref name="row" />,
        /// or none where it is 0.
        /// </summary>
        public static string Failing(Texts texts, SequenceFault fault, string sequence, int row)
        {
            var problem = Problem(texts, fault, null);

            var step = row.ToString(CultureInfo.InvariantCulture);
            if (!string.IsNullOrEmpty(sequence))
            {
                return row > 0
                    ? NamedText.Fill(texts.ProblemAtNamedStep, NamedText.Value("step", step), NamedText.Inner("problem", problem),
                        NamedText.Name("sequence", MarkImages.Sequence, sequence))
                    : NamedText.Fill(texts.ProblemInSequence, NamedText.Inner("problem", problem), NamedText.Name("sequence", MarkImages.Sequence, sequence));
            }

            return row > 0 ? NamedText.Fill(texts.ProblemAtStep, NamedText.Value("step", step), NamedText.Inner("problem", problem)) : problem;
        }

        /// <summary>Why nothing can start a sequence, naming the block whose button it is where that is known.</summary>
        static string Unstarted(Texts texts, Unwired why, string block)
        {
            if (why == Unwired.NoBlock)
                return NamedText.Words(texts.ProblemNoBlock);
            if (why == Unwired.NoMoment)
                return string.IsNullOrEmpty(block)
                    ? NamedText.Words(texts.ProblemNoMoment)
                    : NamedText.Fill(texts.ProblemNoMomentOf, NamedText.Name("block", MarkImages.Block, block));
            if (string.IsNullOrEmpty(block))
                return NamedText.Words(texts.ProblemNeverTriggered);
            if (why == Unwired.Cleared || why == Unwired.Taken)
                return NamedText.Fill(texts.ProblemButtonChanged, NamedText.Name("block", MarkImages.Block, block));

            return NamedText.Fill(texts.ProblemUnset, NamedText.Name("block", MarkImages.Block, block));
        }

        /// <summary>How <paramref name="fault" /> is marked where it is shown.</summary>
        public static NoticeLevel Level(SequenceFault fault)
        {
            return fault.IsNote ? NoticeLevel.Info : fault.IsWarning ? NoticeLevel.Warning : NoticeLevel.Problem;
        }

        /// <summary>Whether <paramref name="halt" /> stopped a run because a block was lost.</summary>
        public static bool Lost(Halt halt)
        {
            return halt != null && !halt.Because.Exists && !string.IsNullOrEmpty(halt.Block)
                && (halt.Problem == SequenceProblem.MissingTarget || halt.Problem == SequenceProblem.MissingGate
                    || halt.Problem == SequenceProblem.MissingSource);
        }

        /// <summary>Why Sprocket switched off <paramref name="system" />, or one of it, as <paramref name="halt" /> recorded it, and that a lost block is back where <paramref name="restored" />.</summary>
        public static string Stopped(Texts texts, Halt halt, AutomationSystem system, bool restored)
        {
            var sequence = halt == null ? null : system?.FindSequence(halt.Sequence);
            return Stopped(texts, halt, sequence != null && sequence.HasName ? sequence.Name : "", halt == null ? 0 : Row(sequence, halt.Step),
                restored, system);
        }

        /// <summary>
        /// Why Sprocket switched a logic system off, or one of it, as <paramref name="halt" /> recorded it: in the sequence
        /// called <paramref name="sequence" />, or one with no name where it is empty, at the step whose row is
        /// <paramref name="row" />, or none where it is 0, and that a lost block is back where <paramref name="restored" />; a
        /// slot of <paramref name="system" />, where it is given, is named with the mark of what it holds.
        /// </summary>
        public static string Stopped(Texts texts, Halt halt, string sequence, int row, bool restored, AutomationSystem system = null)
        {
            if (halt == null || halt.Problem == SequenceProblem.None)
                return NamedText.Words(texts.StoppedUnknown);

            var step = row.ToString(CultureInfo.InvariantCulture);
            var reason = restored && Lost(halt)
                ? NamedText.Fill(texts.StoppedBlockRestored, NamedText.Name("block", MarkImages.Block, halt.Block))
                : halt.Because.Exists
                    ? TroubleText.Of(texts, halt.Because, halt.Block)
                    : Because(texts, halt.Problem, halt.Block, system);

            if (string.IsNullOrEmpty(sequence))
                return row > 0
                    ? NamedText.Fill(texts.StoppedAtStep, NamedText.Value("step", step), NamedText.Inner("reason", reason))
                    : NamedText.Fill(texts.StoppedPlain, NamedText.Inner("reason", reason));

            var named = NamedText.Name("sequence", MarkImages.Sequence, sequence);
            return row > 0
                ? NamedText.Fill(texts.StoppedAtStepOf, NamedText.Value("step", step), NamedText.Inner("reason", reason), named)
                : NamedText.Fill(texts.StoppedIn, NamedText.Inner("reason", reason), named);
        }

        /// <summary>Why a run stopped for <paramref name="problem" />, naming <paramref name="block" />, a block, slot, state or message, where the problem has one.</summary>
        static string Because(Texts texts, SequenceProblem problem, string block, AutomationSystem system)
        {
            if (!string.IsNullOrEmpty(block) && problem == SequenceProblem.EmptySlot)
                return NamedText.Fill(texts.StoppedEmptySlot, NamedText.Name("slot", SlotMark(system, block), block));
            if (!string.IsNullOrEmpty(block) && problem == SequenceProblem.NeverTriggered)
                return NamedText.Fill(texts.StoppedButtonFailed, NamedText.Name("block", MarkImages.Block, block));
            if (!string.IsNullOrEmpty(block) && (problem == SequenceProblem.MissingTarget || problem == SequenceProblem.MissingGate
                    || problem == SequenceProblem.MissingSource))
                return NamedText.Fill(texts.StoppedBlockGone, NamedText.Name("block", MarkImages.Block, block));
            if (!string.IsNullOrEmpty(block) && problem == SequenceProblem.Adrift)
                return NamedText.Fill(texts.StoppedBlockReplaced, NamedText.Name("block", MarkImages.Block, block));
            if (!string.IsNullOrEmpty(block) && problem == SequenceProblem.Unfilled)
                return NamedText.Fill(texts.StoppedOptionMissing, NamedText.Value("name", block));
            if (problem == SequenceProblem.Unstarted)
                return NamedText.Fill(texts.StoppedUnstarted, NamedText.Name("state", MarkImages.State, block ?? ""));
            if (problem == SequenceProblem.Ambiguous)
                return NamedText.Fill(texts.StoppedAmbiguous, NamedText.Value("name", block));
            if (!string.IsNullOrEmpty(block) && problem == SequenceProblem.Mistyped)
                return NamedText.Fill(texts.StoppedOptionWrong, NamedText.Value("name", block));
            if (problem == SequenceProblem.MissingFacet)
                return NamedText.Fill(texts.StoppedMissingScreen, NamedText.Name("block", MarkImages.Block, block));
            if (problem == SequenceProblem.AbortedProblem)
                return NamedText.Words(string.IsNullOrEmpty(block) ? texts.StoppedAborted : block);

            if (problem == SequenceProblem.NeverTriggered)
                return NamedText.Words(texts.StoppedNeverTriggered);
            if (problem == SequenceProblem.MissingSource)
                return NamedText.Words(texts.StoppedMissingSource);
            if (problem == SequenceProblem.MissingTarget)
                return NamedText.Words(texts.StoppedMissingTarget);
            if (problem == SequenceProblem.MissingGate)
                return NamedText.Words(texts.StoppedMissingGate);
            if (problem == SequenceProblem.Unoffered)
                return NamedText.Words(texts.StoppedUnoffered);
            if (problem == SequenceProblem.Unfilled)
                return NamedText.Words(texts.StoppedUnfilled);
            if (problem == SequenceProblem.Mistyped)
                return NamedText.Words(texts.StoppedMistyped);
            if (problem == SequenceProblem.Circular)
                return NamedText.Words(texts.StoppedCircular);
            if (!string.IsNullOrEmpty(block) && problem == SequenceProblem.Unable)
                return NamedText.Fill(texts.StoppedBlockOff, NamedText.Name("block", MarkImages.Block, block));
            if (problem == SequenceProblem.Unable)
                return NamedText.Words(texts.StoppedUnable);
            if (problem == SequenceProblem.Adrift)
                return NamedText.Words(texts.StoppedAdrift);
            if (problem == SequenceProblem.NothingToAverage)
                return NamedText.Words(texts.StoppedNothingToAverage);
            if (problem == SequenceProblem.DividedByZero)
                return NamedText.Words(texts.StoppedDividedByZero);
            if (problem == SequenceProblem.NoValue)
                return NamedText.Words(texts.StoppedNoValue);
            if (problem == SequenceProblem.NoAnswer)
                return NamedText.Words(texts.StoppedNoAnswer);
            if (problem == SequenceProblem.ManyBlocks)
                return NamedText.Words(texts.StoppedManyBlocks);
            if (problem == SequenceProblem.Overflowed)
                return NamedText.Words(texts.StoppedOverflowed);
            if (problem == SequenceProblem.NoNumber)
                return NamedText.Words(texts.StoppedNoNumber);

            return NamedText.Words(texts.StoppedFailed);
        }

        /// <summary>The mark of what the slot <paramref name="slot" /> of <paramref name="system" /> holds: a setting's, or a block's; none where the system is not known.</summary>
        public static string SlotMark(AutomationSystem system, string slot)
        {
            var part = system?.FindPart(slot ?? "");
            if (part == null)
                return null;

            return part.IsSetting ? MarkImages.Setting : MarkImages.Block;
        }

        /// <summary>The number a step's row shows, or 0 where there is none.</summary>
        /// <remarks>
        /// Counted as the sequence's screen numbers its rows, where the line closing an if has no number.
        /// </remarks>
        public static int Row(Sequence sequence, int step)
        {
            if (sequence == null || step < 0 || step >= sequence.Steps.Count)
                return 0;

            if (sequence.Steps[step] is EndIf)
                return 0;

            var row = 0;
            for (var i = 0; i <= step; i++)
            {
                var line = sequence.Steps[i];
                if (!(line is EndIf))
                    row++;
            }

            return row;
        }

        /// <summary>What <paramref name="problem" /> is said as, in <paramref name="texts" />.</summary>
        public static string Problem(Texts texts, SequenceProblem problem)
        {
            if (problem == SequenceProblem.MissingSource)
                return texts.ProblemMissingSource;
            if (problem == SequenceProblem.MissingTarget)
                return texts.ProblemMissingTarget;
            if (problem == SequenceProblem.NeverTriggered)
                return texts.ProblemNeverTriggered;
            if (problem == SequenceProblem.NothingStarts)
                return texts.ProblemNothingStarts;
            if (problem == SequenceProblem.NothingToAwait)
                return texts.ProblemNothingToAwait;
            if (problem == SequenceProblem.MissingGate)
                return texts.ProblemMissingGate;
            if (problem == SequenceProblem.Unoffered)
                return texts.ProblemUnoffered;
            if (problem == SequenceProblem.Unfilled || problem == SequenceProblem.Unstarted)
                return texts.ProblemUnfilled;
            if (problem == SequenceProblem.Mistyped)
                return texts.ProblemMistyped;
            if (problem == SequenceProblem.Stuck)
                return texts.ProblemStuck;
            if (problem == SequenceProblem.Failed)
                return texts.ProblemFailed;
            if (problem == SequenceProblem.Conflicted)
                return texts.ProblemConflicted;
            if (problem == SequenceProblem.Circular)
                return texts.ProblemCircular;
            if (problem == SequenceProblem.Unable)
                return texts.ProblemUnable;
            if (problem == SequenceProblem.Stalled)
                return texts.ProblemStalled;
            if (problem == SequenceProblem.AwaitingAnswer)
                return texts.ProblemAwaitingAnswer;
            if (problem == SequenceProblem.NothingToAverage)
                return texts.ProblemNothingToAverage;
            if (problem == SequenceProblem.DividedByZero)
                return texts.ProblemDividedByZero;
            if (problem == SequenceProblem.NoValue)
                return texts.ProblemNoValue;
            if (problem == SequenceProblem.NoAnswer)
                return texts.ProblemNoAnswer;
            if (problem == SequenceProblem.ManyBlocks)
                return texts.ProblemManyBlocks;
            if (problem == SequenceProblem.Overflowed)
                return texts.ProblemOverflowed;
            if (problem == SequenceProblem.NoNumber)
                return texts.ProblemNoNumber;

            return "";
        }


        /// <summary>
        /// A duration a step or trigger takes, as a <paramref name="rate" /> after "every" or on its own:
        /// <paramref name="duration" />, or where it takes the setting <paramref name="setting" />, the duration
        /// <paramref name="through" /> gives it, and the setting's name where it gives none.
        /// </summary>
        static string DurationText(Duration duration, string setting, SystemInstance through, bool rate)
        {
            Literal given;
            if (setting.Length > 0)
            {
                if (through == null || !through.Gives(setting, out given) || given.Kind != ValueKind.Duration)
                    return setting;

                duration = given.Duration;
            }

            return rate ? TimeText.Rate(duration) : TimeText.Duration(duration);
        }

        /// <summary>One numbered line of the sequence, in the words its row reads in; the line closing an if says nothing.</summary>
        /// <remarks>
        /// Its blocks are found through <paramref name="bindings" /> as <paramref name="through" /> fills the slots, or as written
        /// where that is null, and named by those blocks, or by the slots' own names where <paramref name="slotted" />, as a row
        /// names them.
        /// </remarks>
        public static string Step(Bindings bindings, Sequence sequence, Step step, SystemInstance through, bool slotted = false,
            Func<Expression, string> shown = null)
        {
            var wait = step as Wait;
            if (wait != null)
                return wait.Expression != null ? $"{SentenceText.WaitWord} {Shown(wait.Expression, shown)}" : $"{SentenceText.WaitWord} {DurationText(wait.Duration, wait.Setting, through, false)}";

            var run = step as Model.Run;
            if (run != null)
            {
                var system = sequence.System;
                var called = system?.FindSequence(run.Number);
                return (run.Stops ? "stop " : "run ") + (called == null || !called.HasName
                    ? Written + run.Number
                    : called.Name);
            }

            var branch = step as Branch;
            if (branch != null)
            {
                if (branch.Test == null)
                    return "otherwise";

                var compared = branch.Test as Comparison;
                var host = branch.Test as HostTest;
                var worked = branch.Test as ExpressionTest;
                var tested = compared != null ? Tested(bindings, compared, through, slotted, shown)
                    : host != null ? SentenceText.Installed(host)
                    : worked != null ? Shown(worked.Condition, shown)
                    : Tested((StateTest)branch.Test);
                return (step is If ? "if " : "otherwise if ") + tested;
            }

            if (step is EndIf)
                return "";

            var abort = step as Abort;
            if (abort != null)
            {
                Literal given;
                var answered = abort.Setting.Length > 0 && through != null && through.Gives(abort.Setting, out given) && given.Kind == ValueKind.Text;
                var setting = answered ? "" : abort.Setting;
                return $"{SentenceText.AbortWord} {SentenceText.Given(ArgumentsSlot.Aborting(abort.MessageIn(through), setting, abort.Expression == null ? null : Shown(abort.Expression, shown), abort.Level, null))}";
            }

            var set = step as SetState;
            if (set != null)
                return $"{SentenceText.SetWord} {set.State} to {(set.Expression != null ? Shown(set.Expression, shown) : set.From.Length > 0 ? set.From : set.Value.Said)}";

            var act = step as Act;
            return act == null ? "wait for it to finish" : Action(bindings, act, through, slotted, shown);
        }

        /// <summary>A test of a state as its row reads: the state, how it is compared, and with what: "where is inside".</summary>
        static string Tested(StateTest test)
        {
            var with = test.Other.Length > 0 ? test.Other : test.Value.Said;
            return $"{test.State} {ComparisonQuestion.Said(test.Relation)} {with}";
        }

        /// <summary>A test as its row reads: the blocks, the value unless it is their status, and how it is compared with what.</summary>
        static string Tested(Bindings bindings, Comparison test, SystemInstance through, bool slotted, Func<Expression, string> shown)
        {
            var targets = SystemInstance.Through(through, test.Targets);
            var value = EntityAction.Value(Vocabulary.ActionsFor(bindings, targets), test.Key);
            var shape = TestShape.Of(test.Quantifier, value == null || !value.IsStatus, slotted || targets.Count > 1, slotted, ComparisonQuestion.Join(value, test.Arguments));
            var blocks = Named(bindings, targets, shape.JoinsAll, slotted ? test.Targets : null);
            if (value == null)
                return shape.Says(SentenceText.Empty, blocks);

            var fields = ComparisonQuestion.Fields(value, Vocabulary.EventsFor(bindings, targets), test.Arguments);
            var given = Given(new ArgumentsSlot(new[] { ComparisonQuestion.Of(test.Relation), test.Value }, fields, null,
                ArgumentRole.Checked, shape.IsPlural), shown);
            return $"{shape.Says(value.IsStatus ? null : SentenceText.Value(value), blocks, Taking(value, test.Arguments, shown))} {given}";
        }

        /// <summary>
        /// What <paramref name="when" /> compares on the blocks <paramref name="targets" />, as a sentence reads it: the blocks
        /// and the state they are read for, for a host's state, or the value on the blocks and what it is compared with.
        /// </summary>
        static string Compared(Bindings bindings, WhenTrigger when, IList<string> targets, IList<string> slots, Func<Expression, string> shown)
        {
            var blocks = Named(bindings, targets, when.Quantifier != Quantifier.Any, slots);
            bool inState;
            var state = Vocabulary.Change(Vocabulary.EventsFor(bindings, targets), when.Key, when.Relation, when.Value, out inState);
            if (state != null)
            {
                var said = inState ? state.State : state.Unstate;
                return $"{blocks} {(when.Quantifier == Quantifier.All && targets.Count > 1 ? SentenceText.Plural(said) : said)}";
            }

            var value = EntityAction.Value(Vocabulary.ActionsFor(bindings, targets), when.Key);
            var shape = TestShape.Of(when.Quantifier, true, slots != null || targets.Count > 1, slots != null, ComparisonQuestion.Join(value, when.Arguments));
            var read = Named(bindings, targets, shape.JoinsAll, slots);

            if (value == null)
                return shape.Says(SentenceText.Empty, read);

            var fields = new List<Field>();
            value.Fields(fields);
            ComparisonQuestion.Measure(value, fields, when.Arguments);
            return $"{shape.Says(SentenceText.Value(value), read, Taking(value, when.Arguments, shown))} {Compared(when.Relation)} {Given(new ArgumentsSlot(new[] { when.Value }, fields, null), shown)}";
        }

        /// <summary>The <paramref name="arguments" /> <paramref name="value" /> is read with, as a sentence says them, or null where it takes none.</summary>
        static string Taking(EntityAction value, IList<Literal> arguments, Func<Expression, string> shown)
        {
            var parameters = ComparisonQuestion.Parameters(value);
            return !ComparisonQuestion.SaysAny(parameters, arguments) ? null : Given(new ArgumentsSlot(arguments, parameters, null), shown);
        }

        /// <summary>The blocks <paramref name="targets" />, or the slots <paramref name="slots" /> by their names where there are slots.</summary>
        static string Named(Bindings bindings, IList<string> targets, bool requiresAll, IList<string> slots)
        {
            return slots != null ? SentenceText.Slots(slots) : SentenceText.Named(bindings, targets, requiresAll);
        }

        /// <summary>Whether <paramref name="when" /> is a host's value coming to be what one of its signals says it becomes, which reads as that signal.</summary>
        static bool Watched(Bindings bindings, WhenTrigger when, IList<string> sources)
        {
            bool inState;
            return Vocabulary.Change(Vocabulary.EventsFor(bindings, sources), when.Key, when.Relation, when.Value, out inState) != null
                   && inState;
        }

        /// <summary>How a comparison reads between a value and what it is compared with.</summary>
        static string Compared(Relation relation)
        {
            switch (relation)
            {
                case Relation.IsNot: return "is not";
                case Relation.Above: return "is above";
                case Relation.AtLeast: return "is at least";
                case Relation.Below: return "is below";
                case Relation.AtMost: return "is at most";
            }

            return "is";
        }


        static string Action(Bindings bindings, Act step, SystemInstance through, bool slotted, Func<Expression, string> shown)
        {
            if (step.Targets.Count == 0)
                return SentenceText.Empty;

            var targets = SystemInstance.Through(through, step.Targets);
            EntityAction named = step.Names(Vocabulary.ActionsFor(bindings, targets));
            var blocks = Named(bindings, targets, true, slotted ? step.Targets : null);
            if (named == null)
                return $"{SentenceText.Empty} {blocks}";

            var fields = new List<Field>();
            named.Fields(fields);
            var ahead = new List<Literal>();
            var aheadFields = new List<Field>();
            var after = new List<Literal>();
            var afterFields = new List<Field>();
            ArgumentsSlot.Split(step.Arguments, fields, ahead, aheadFields, after, afterFields);
            var slot = new ArgumentsSlot(after, afterFields, null);
            var given = Given(slot, shown);

            var verb = step.Sets ? SentenceText.Switching(named, step.Arguments) : "";
            if (verb.Length != 0)
                return SentenceText.Switched(verb, SentenceText.Value(named), blocks);

            if (step.Sets)
                return SentenceText.Setting(SentenceText.Value(named), blocks, given);

            var leads = aheadFields.Count == 0 ? named.Text : $"{named.Text} {Given(new ArgumentsSlot(ahead, aheadFields, null), shown)}";
            if (named.Join.Length != 0)
                leads = $"{leads} {named.Join}";

            return step.Arguments.Count == 0 || slot.Quiet ? $"{leads} {blocks}" : $"{leads} {blocks} {given}";
        }

        /// <summary><paramref name="expression" /> as <paramref name="shown" /> shows it, or as the script writes it where that is null.</summary>
        static string Shown(Expression expression, Func<Expression, string> shown) => shown == null ? expression.Written : shown(expression);

        /// <summary>What <paramref name="slot" /> gives, its expressions as <paramref name="shown" /> shows them where that is not null.</summary>
        static string Given(ArgumentsSlot slot, Func<Expression, string> shown)
        {
            if (shown != null)
                slot.ShowExpressions(shown);

            return SentenceText.Given(slot);
        }
    }
}
