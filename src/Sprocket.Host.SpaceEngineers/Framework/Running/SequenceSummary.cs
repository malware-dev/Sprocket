using Sprocket.Host.SpaceEngineers.Framework.Game.Grids;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Game.Wiring;
using Sprocket.Host.SpaceEngineers.Framework.Language.Format.Repairs;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using System.Collections.Generic;

namespace Sprocket.Host.SpaceEngineers.Framework.Running
{
    /// <summary>
    /// What is true of a sequence right now, for every place one is listed.
    /// </summary>
    public static class SequenceSummary
    {
        /// <summary>Whether <paramref name="sequence" /> names the variable or slot <paramref name="name" />, in what starts it or in a step.</summary>
        public static bool References(Sequence sequence, string name)
        {
            return Automation.References(sequence, name);
        }

        /// <summary>
        /// The state to show for a sequence on a screen that is not about one of its system.
        /// </summary>
        /// <remarks>Whichever installation is running it, and the first otherwise.</remarks>
        public static SequenceRunner Live(AutomationRunner runner, Sequence sequence)
        {
            var system = sequence.System;
            if (system == null)
                return runner.Get(sequence);

            var instances = system.Uses;
            for (var i = 0; i < instances.Count; i++)
            {
                var one = runner.Get(sequence, instances[i]);
                if (one != null && one.IsRunning)
                    return one;
            }

            return runner.Get(sequence);
        }

        /// <summary>
        /// What is wrong with what starts this sequence, if anything.
        /// </summary>
        /// <remarks>
        /// No trigger at all is trouble only once nothing calls it either, and a trigger with nothing in it only once the
        /// sequence has steps.
        /// </remarks>
        static SequenceFault StartTrouble(GridWorld world, Bindings bindings, Sequence sequence, SystemInstance through)
        {
            var system = sequence.System;
            if (system == null)
                return SequenceFault.None;

            var passed = SequenceFault.None;
            var starts = 0;
            var triggers = system.Triggers;
            for (var i = 0; i < triggers.Count; i++)
            {
                if (!triggers[i].IsAbout(sequence))
                    continue;

                // A trigger that stops it is wired like one that starts it, so it is checked below all the same, and
                // starts nothing.
                if (!triggers[i].Stops)
                    starts++;

                SequenceFault fault;
                if (Decides(bindings, sequence, triggers[i], through, ref passed, out fault))
                    return fault;
            }

            // Nothing starts it at all: a warning rather than a fault, and nothing to say while it has no steps.
            if (starts == 0)
            {
                return sequence.Steps.Count > 0 && !system.Called(sequence.Number)
                    ? new SequenceFault(SequenceProblem.NothingStarts, SequenceFault.Trigger)
                    : SequenceFault.None;
            }

            if (world.Unstartable.CanStart(sequence, through))
                return passed;

            var why = world.Unstartable.Why(sequence, through);
            return why == null ? SequenceFault.Unstarted(Unwired.Unknown, null) : SequenceFault.Unstarted(why.Why, why.Block);
        }

        /// <summary>
        /// Whether <paramref name="trigger" />, one of what starts <paramref name="sequence" />, decides what is wrong with what starts it on
        /// <paramref name="through" />, as <paramref name="fault" />; a block it watches that never answers is kept in
        /// <paramref name="passed" /> where that holds none yet.
        /// </summary>
        static bool Decides(Bindings bindings, Sequence sequence, Trigger trigger, SystemInstance through, ref SequenceFault passed,
            out SequenceFault fault)
        {
            var system = sequence.System;

            // One in a namespace the host lacks never fires, and waits for the namespace without trouble.
            if (Awaits(trigger))
            {
                fault = SequenceFault.None;
                return false;
            }

            // A part not given yet is unfinished work, which never fires.
            if (MissingParts.In(trigger))
            {
                fault = new SequenceFault(SequenceProblem.Unfilled, SequenceFault.Trigger, BlockTrouble.None, "");
                return true;
            }

            // A signal part left unanswered is said by Empty; whether the slots it is given answer is the
            // construct's to say below. One that names no part yet is somebody still building it.
            var required = trigger as SignalTrigger;
            if (required != null)
            {
                // A block that never sends the change Sprocket watches for can never start it, which is said rather than
                // waited on forever.
                if (required.IsWatched)
                {
                    var sending = SystemInstance.Through(through, required.Sources);
                    foreach (var source in sending)
                    {
                        GridEntity block = bindings.Entity(source);
                        if (block != null && block.Kind.FindEvent(required.Key)?.IsRaised != true && Probe.Watching(block, required.Key) == null)
                        {
                            fault = SequenceFault.Unstarted(Unwired.NoMoment, block.Name);
                            return true;
                        }
                    }
                }

                if (required.Sources.Count > 0)
                {
                    fault = SequenceFault.None;
                    return false;
                }

                fault = sequence.Steps.Count == 0
                    ? SequenceFault.None
                    : SequenceFault.Unstarted(Unwired.NoBlock, null);
                return true;
            }

            var moment = trigger as MomentTrigger;
            if (moment == null)
            {
                fault = SequenceFault.None;
                return false;
            }

            // Nothing named and no moment either is a whole sentence, and which block starts it is the host's to answer.
            if (moment.Sources.Count == 0 && string.IsNullOrEmpty(moment.EventId))
            {
                fault = SequenceFault.None;
                return false;
            }

            if (moment.Sources.Count == 0 || string.IsNullOrEmpty(moment.EventId))
            {
                if (sequence.Steps.Count == 0)
                {
                    fault = SequenceFault.None;
                    return true;
                }

                if (moment.Sources.Count == 0)
                {
                    fault = SequenceFault.Unstarted(Unwired.NoBlock, null);
                    return true;
                }

                var named = SystemInstance.Through(through, moment.Sources);
                var entity = named.Count == 0 ? null : bindings.Entity(named[0]);
                fault = SequenceFault.Unstarted(Unwired.NoMoment, entity?.Name);
                return true;
            }

            // A block whose member can never be read as the when compares it can never start it, which is said rather
            // than waited on forever.
            var when = moment as WhenTrigger;
            if (when == null)
            {
                fault = SequenceFault.None;
                return false;
            }

            var watched = SystemInstance.Through(through, when.Sources);
            foreach (var source in watched)
            {
                GridEntity block = bindings.Entity(source);
                if (block != null && when.Ambiguous(block.Kind.Actions))
                {
                    fault = new SequenceFault(SequenceProblem.Ambiguous, SequenceFault.Trigger, BlockTrouble.None, when.EventId);
                    return true;
                }

                var asked = block == null ? null : when.Names(block.Kind.Actions)?.OwnValue;
                var left = asked?.Missing(when.Arguments.Count);
                if (left != null)
                {
                    fault = new SequenceFault(SequenceProblem.Unfilled, SequenceFault.Trigger, BlockTrouble.None, left);
                    return true;
                }

                var shared = block == null ? null : Shared(when.Names(block.Kind.Actions), when.Arguments, when.Value);
                if (shared != null)
                {
                    fault = new SequenceFault(SequenceProblem.Ambiguous, SequenceFault.Trigger, BlockTrouble.None, shared);
                    return true;
                }

                // What an expression comes to is known only as the watcher looks, so its kind is what is checked, with the expressions.
                var worked = Literal.HoldsExpression(when.Arguments);
                var refused = worked ? null : asked?.Refused(SystemInstance.Settled(through, when.Arguments));
                if (refused != null)
                {
                    fault = new SequenceFault(SequenceProblem.Mistyped, SequenceFault.Trigger, BlockTrouble.None, refused);
                    return true;
                }

                Literal? compared = Settled(through, when.Value);
                if (when.Value.IsExpression)
                {
                    ValueKind? kind;
                    when.Value.Tree.TypeOf(new ExpressionTypes(system, through, bindings), out kind);
                    compared = ExpressionTypes.Sample(kind);
                }

                if (!worked && compared != null && block != null && Probe.Of(block, when.Key, SystemInstance.Settled(through, when.Arguments),
                        when.Quantifier, when.Relation, compared.Value) == null)
                {
                    fault = SequenceFault.Unstarted(Unwired.NoMoment, block.Name);
                    return true;
                }

                if (asked != null && !worked && !asked.Answers(block.Block, SystemInstance.Settled(through, when.Arguments)) && !passed.Exists)
                    passed = new SequenceFault(SequenceProblem.PassedOver, SequenceFault.Trigger, BlockTrouble.None, block.Name);
            }

            fault = SequenceFault.None;
            return false;
        }

        /// <summary>Whether <paramref name="trigger" /> watches a signal or a member in a namespace the host lacks, and so never fires until the host has it.</summary>
        static bool Awaits(Trigger trigger)
        {
            var signal = trigger as SignalTrigger;
            var when = trigger as WhenTrigger;
            var provider = signal != null ? signal.Provider : when != null ? when.Provider : "";
            return provider.Length > 0 && !HostNamespaces.Has(provider);
        }

        /// <summary>Ticks since it last ran, or -1 if it never has.</summary>
        public static int TicksSinceRun(SequenceRunner state, int tick)
        {
            if (state == null || state.LastFiredTick < 0)
                return -1;
            return tick - state.LastFiredTick;
        }

        /// <summary>What <paramref name="sequence" /> is doing, as <paramref name="state" /> says it runs and its switch allows.</summary>
        public static SequenceStatus Status(Sequence sequence, SequenceRunner state)
        {
            // What is happening outranks what is allowed: a switched-off sequence run by hand is running.
            if (state != null && state.IsRunning)
                return state.IsWaiting ? SequenceStatus.RunningWaiting : SequenceStatus.Running;

            if (!sequence.CanRun(null))
                return SequenceStatus.Off;

            if (state == null)
                return SequenceStatus.NeverRun;

            if (state.StoppedBy != StopCause.None)
                return SequenceStatus.Stopped;

            return state.LastFiredTick < 0 ? SequenceStatus.NeverRun : SequenceStatus.Waiting;
        }

        /// <summary>What is known to be wrong with a sequence on one of its system, as its runner holds it, or none.</summary>
        /// <remarks>A lookup: the faults are found where they happen, and nothing is worked out here.</remarks>
        public static SequenceFault Fault(SequenceRunner state)
        {
            return state?.Fault ?? SequenceFault.None;
        }

        /// <summary>What the program says is wrong with a sequence on <paramref name="through" />, or none.</summary>
        /// <remarks>Asked when the program or its wiring changes, and on no tick.</remarks>
        public static SequenceFault Checked(GridWorld world, Bindings bindings, Sequence sequence, SystemInstance through)
        {
            SequenceFault empty = Empty(sequence, through);
            if (empty.Exists)
                return empty;

            SequenceFault circular = Circular(sequence);
            if (circular.Exists)
                return circular;

            SequenceFault uninstalled = Uninstalled(sequence);
            if (uninstalled.Exists)
                return uninstalled;

            SequenceFault unoffered = Unoffered(bindings, sequence, through);
            if (unoffered.Exists)
                return unoffered;

            SequenceFault missing = MissingFacet(bindings, sequence, through);
            if (missing.Exists)
                return missing;

            SequenceFault unfilled = Unfilled(bindings, sequence, through);
            if (unfilled.Exists)
                return unfilled;

            SequenceFault ambiguous = Ambiguous(bindings, sequence, through);
            if (ambiguous.Exists)
                return ambiguous;

            SequenceFault mistyped = Mistyped(bindings, sequence, through);
            if (mistyped.Exists)
                return mistyped;

            SequenceFault worked = ExpressionChecks.Checked(bindings, sequence, through);
            if (worked.Exists)
                return worked;

            // Last, because it is about the sequence as a whole rather than about something it names; a warning about a step
            // is said ahead of one about the whole, a fault behind none.
            SequenceFault start = StartTrouble(world, bindings, sequence, through);
            if (start.Exists && !start.IsWarning)
                return start;

            SequenceFault passedOver = PassedOver(bindings, sequence, through);
            if (passedOver.Exists)
                return passedOver;

            SequenceFault idle = Idle(bindings, sequence, through);
            if (idle.Exists)
                return idle;

            SequenceFault repair = ProgramRepairs.Find(bindings, sequence, through);
            return repair.Exists ? repair : start;
        }

        /// <summary>The first await with nothing to wait for, no step since the await before it taking time, or none.</summary>
        /// <remarks>An await after an if has nothing to wait for only where no way through the if gives it anything.</remarks>
        static SequenceFault Idle(Bindings bindings, Sequence sequence, SystemInstance through)
        {
            var steps = sequence.Steps;
            var pending = false;
            var before = new List<bool>();
            var after = new List<bool>();
            for (var i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                if (step is If && step.IsOff)
                {
                    i = sequence.EndOf(i);
                    continue;
                }

                if (step is If)
                {
                    before.Add(pending);
                    after.Add(false);
                    continue;
                }

                var top = before.Count - 1;
                if (step is Else && top >= 0)
                {
                    after[top] = after[top] || pending;
                    pending = before[top];
                    continue;
                }

                if (step is EndIf && top >= 0)
                {
                    pending = pending || after[top] || before[top];
                    before.RemoveAt(top);
                    after.RemoveAt(top);
                    continue;
                }

                if (step.IsOff)
                    continue;

                if (step is Await)
                {
                    if (!pending)
                        return new SequenceFault(SequenceProblem.NothingToAwait, i);

                    pending = false;
                    continue;
                }

                var run = step as Run;
                var act = step as Act;
                if (run != null && !run.Stops || act != null && Lasts(bindings, act, through))
                    pending = true;
            }

            return SequenceFault.None;
        }

        /// <summary>Whether what the step does to any of its blocks takes time to finish.</summary>
        static bool Lasts(Bindings bindings, Act act, SystemInstance through)
        {
            var targets = SystemInstance.Through(through, act.Targets);
            foreach (var target in targets)
            {
                GridEntity entity = bindings.Entity(target);
                if (entity == null)
                    continue;

                EntityAction doing = act.Names(entity.Kind.Actions);
                if (doing != null && doing.Lasts)
                    return true;
            }

            return false;
        }

        /// <summary>The first block that what starts a sequence watches, and then its steps name, on <paramref name="through" /> that is gone, or may have been swapped for another, or none.</summary>
        /// <remarks>A slot left empty is skipped.</remarks>
        public static SequenceFault Looked(Bindings bindings, Sequence sequence, SystemInstance through)
        {
            var system = sequence.System;
            var adrift = SequenceFault.None;

            // What a trigger watches is otherwise said only by its poller, which a switched-off system has none of.
            var triggers = system == null ? null : system.Triggers;
            for (var i = 0; triggers != null && i < triggers.Count; i++)
            {
                if (!triggers[i].IsAbout(sequence))
                    continue;

                var lost = Lost(bindings, system, through, triggers[i], ref adrift);
                if (lost.Exists)
                    return lost;
            }

            for (var i = 0; i < sequence.Steps.Count; i++)
            {
                var step = sequence.Steps[i];
                var problem = step is Act ? SequenceProblem.MissingTarget : SequenceProblem.MissingGate;
                var lists = new List<IList<string>>();
                step.NameLists(lists);
                foreach (var names in lists)
                {
                    var lost = Lost(bindings, system, through, names, problem, i, ref adrift);
                    if (lost.Exists)
                        return lost;
                }
            }

            // Only once nothing is outright missing, because being gone is the worse news and a line can only say one thing.
            return adrift;
        }

        /// <summary>
        /// The first block <paramref name="trigger" /> watches on <paramref name="through" />, or an expression of it reads, that is
        /// gone, or none; the first that may have been swapped is kept in <paramref name="adrift" /> where it holds none yet.
        /// </summary>
        static SequenceFault Lost(Bindings bindings, AutomationSystem system, SystemInstance through, Trigger trigger, ref SequenceFault adrift)
        {
            var moment = trigger as MomentTrigger;
            if (moment != null)
            {
                var lost = Lost(bindings, system, through, moment.Sources, SequenceProblem.MissingSource, SequenceFault.Trigger, ref adrift);
                if (lost.Exists)
                    return lost;
            }

            // What an expression of the trigger reads is watched too.
            var read = new List<IList<string>>();
            trigger.ReadLists(read);
            foreach (var names in read)
            {
                var gone = Lost(bindings, system, through, names, SequenceProblem.MissingSource, SequenceFault.Trigger, ref adrift);
                if (gone.Exists)
                    return gone;
            }

            return SequenceFault.None;
        }

        /// <summary>
        /// What is wrong with what starts <paramref name="sequence" /> on <paramref name="through" /> that <paramref name="trigger" />
        /// alone is found to have, or none.
        /// </summary>
        /// <remarks>Asked when a screen shows the triggers again after the program, its wiring or a run's fault changes, and on no tick.</remarks>
        public static SequenceFault Starting(Bindings bindings, Sequence sequence, Trigger trigger, SystemInstance through)
        {
            var passed = SequenceFault.None;
            SequenceFault fault;
            if (Decides(bindings, sequence, trigger, through, ref passed, out fault) && fault.Exists)
                return fault;

            var adrift = SequenceFault.None;
            var lost = Lost(bindings, sequence.System, through, trigger, ref adrift);
            if (lost.Exists)
                return lost;

            var worked = ExpressionChecks.Checked(bindings, sequence, trigger, through);
            return worked.Exists ? worked : passed;
        }

        /// <summary>
        /// The first block <paramref name="slots" /> come to on <paramref name="through" /> that is gone, said as
        /// <paramref name="problem" /> at <paramref name="step" />, or none; the first that may have been swapped is kept in
        /// <paramref name="adrift" /> where it holds none yet.
        /// </summary>
        static SequenceFault Lost(Bindings bindings, AutomationSystem system, SystemInstance through, IList<string> slots,
            SequenceProblem problem, int step, ref SequenceFault adrift)
        {
            for (var s = 0; s < slots.Count; s++)
            {
                var slot = slots[s];
                var part = system?.FindPart(slot);
                var filled = through?.FilledWith(slot);
                if (part != null && through != null && (filled == null || filled.Count == 0))
                    continue;

                var count = filled?.Count ?? 1;
                for (var n = 0; n < count; n++)
                {
                    var name = filled == null ? slot : filled[n];
                    var points = bindings.State(name);
                    if (points == RefState.Lost && (part == null || !part.Optional))
                        return new SequenceFault(problem, step, BlockTrouble.None, name);
                    if (points == RefState.Adrift && !adrift.Exists)
                        adrift = new SequenceFault(SequenceProblem.Adrift, step, BlockTrouble.None, name);
                }
            }

            return SequenceFault.None;
        }

        /// <summary>Whether what <paramref name="trigger" /> starts, the sequence it runs, waits for a slot <paramref name="through" /> leaves empty, or for a namespace the host lacks.</summary>
        /// <remarks>Asked when the program is checked, and on no tick.</remarks>
        public static bool Waits(AutomationSystem system, Trigger trigger, SystemInstance through)
        {
            var started = trigger.Does == null ? null : system.FindSequence(trigger.Does.Number);
            return started != null && (Empty(started, through).Exists || Uninstalled(started).Exists);
        }

        /// <summary>The first slot, of what starts it and then what its steps act on, that <paramref name="through" /> leaves empty and may not, or none.</summary>
        static SequenceFault Empty(Sequence sequence, SystemInstance through)
        {
            var system = sequence.System;
            if (system == null || through == null)
                return SequenceFault.None;

            var triggers = system.Triggers;
            for (var i = 0; i < triggers.Count; i++)
            {
                if (!triggers[i].IsAbout(sequence))
                    continue;

                var moment = triggers[i] as MomentTrigger;
                var slot = moment == null ? null : EmptyOf(system, through, moment.Sources);
                if (slot != null)
                    return new SequenceFault(SequenceProblem.EmptySlot, SequenceFault.Trigger, BlockTrouble.None, slot);

                var read = new List<IList<string>>();
                triggers[i].ReadLists(read);
                foreach (var names in read)
                {
                    slot = EmptyOf(system, through, names);
                    if (slot != null)
                        return new SequenceFault(SequenceProblem.EmptySlot, SequenceFault.Trigger, BlockTrouble.None, slot);
                }
            }

            var settings = new List<string>();
            for (var i = 0; i < triggers.Count; i++)
            {
                if (!triggers[i].IsAbout(sequence))
                    continue;

                settings.Clear();
                SettingMentions.Named(triggers[i], settings);
                var unanswered = Unanswered(through, settings, SequenceFault.Trigger);
                if (unanswered.Exists)
                    return unanswered;
            }

            // A state whose starting value is not given yet, or starts at a setting left unanswered, holds only the sequences that
            // read it, at the first step or trigger that does.
            foreach (var state in system.States)
            {
                var unstarted = state.Start.IsExpression && MissingParts.Holds(state.Start.Tree);
                settings.Clear();
                SettingMentions.Started(state, settings);
                if (!unstarted && settings.Count == 0)
                    continue;

                var at = Reader(system, sequence, state.Name);
                if (at == NoReader)
                    continue;

                if (unstarted)
                    return new SequenceFault(SequenceProblem.Unstarted, at, BlockTrouble.None, state.Name);

                var unanswered = Unanswered(through, settings, at);
                if (unanswered.Exists)
                    return unanswered;
            }

            for (var i = 0; i < sequence.Steps.Count; i++)
            {
                var lists = new List<IList<string>>();
                sequence.Steps[i].NameLists(lists);
                foreach (var names in lists)
                {
                    var slot = EmptyOf(system, through, names);
                    if (slot != null)
                        return new SequenceFault(SequenceProblem.EmptySlot, i, BlockTrouble.None, slot);
                }

                settings.Clear();
                SettingMentions.Named(sequence.Steps[i], settings);
                var unanswered = Unanswered(through, settings, i);
                if (unanswered.Exists)
                    return unanswered;
            }

            return SequenceFault.None;
        }

        // What Reader answers where nothing in the sequence reads the state.
        const int NoReader = int.MinValue;

        /// <summary>
        /// Where <paramref name="sequence" /> first reads the state <paramref name="state" />: the step at that place, a trigger of
        /// <paramref name="system" /> starting it as <see cref="SequenceFault.Trigger" />, or <see cref="NoReader" /> where nothing does.
        /// </summary>
        static int Reader(AutomationSystem system, Sequence sequence, string state)
        {
            foreach (var trigger in system.Triggers)
            {
                if (trigger.IsAbout(sequence) && StateMentions.Reads(trigger, state))
                    return SequenceFault.Trigger;
            }

            for (var i = 0; i < sequence.Steps.Count; i++)
            {
                if (StateMentions.Reads(sequence.Steps[i], state))
                    return i;
            }

            return NoReader;
        }

        /// <summary>
        /// The first of <paramref name="settings" /> that <paramref name="through" /> gives no value, named by the step at
        /// <paramref name="at" />, or none.
        /// </summary>
        static SequenceFault Unanswered(SystemInstance through, List<string> settings, int at)
        {
            for (var i = 0; i < settings.Count; i++)
            {
                Literal value;
                if (!through.Gives(settings[i], out value))
                    return new SequenceFault(Unanswered(through, settings[i]), at, BlockTrouble.None, settings[i]);
            }

            return SequenceFault.None;
        }

        /// <summary>
        /// Why <paramref name="through" /> gives the setting <paramref name="setting" /> no value: a required setting it leaves
        /// unanswered is an empty slot, waited for, and a setting its system does not have is a value the step goes without.
        /// </summary>
        public static SequenceProblem Unanswered(SystemInstance through, string setting)
        {
            var part = through?.System?.FindPart(setting);
            return part != null && part.IsSetting ? SequenceProblem.EmptySlot : SequenceProblem.Unfilled;
        }

        /// <summary><paramref name="value" /> as <paramref name="through" /> has it, as <see cref="SystemInstance.Settled(SystemInstance, Literal, out Literal)" /> says.</summary>
        static Literal Settled(SystemInstance through, Literal value)
        {
            Literal settled;
            SystemInstance.Settled(through, value, out settled);
            return settled;
        }

        static string EmptyOf(AutomationSystem system, SystemInstance through, IList<string> names)
        {
            for (var i = 0; i < names.Count; i++)
            {
                var part = system.FindPart(names[i]);
                if (part == null || part.Optional)
                    continue;

                var filled = through.FilledWith(names[i]);
                if (filled == null || filled.Count == 0)
                    return names[i];
            }

            return null;
        }

        /// <summary>The test a <see cref="Branch" /> makes, or null for every other step and an <c>else</c>.</summary>
        static Comparison TestOf(Step step)
        {
            var branch = step as Branch;
            return branch?.Test as Comparison;
        }

        /// <summary>The first step that runs a sequence which, directly or through the sequences it runs, starts this one again, or none.</summary>
        /// <remarks>Only <c>run</c> counts, because a sequence may <c>stop</c> itself. Asked when the program is checked, and on no tick.</remarks>
        static SequenceFault Circular(Sequence sequence)
        {
            var system = sequence.System;
            if (system == null)
                return SequenceFault.None;

            var steps = sequence.Steps;
            for (var i = 0; i < steps.Count; i++)
            {
                var run = steps[i] as Run;
                if (run != null && !run.Stops && !run.IsOff && Reaches(system, run.Number, sequence.Number, new List<int>()))
                    return new SequenceFault(SequenceProblem.Circular, i);
            }

            return SequenceFault.None;
        }

        /// <summary>Whether sequence <paramref name="from" />, or any it runs, is sequence <paramref name="to" />.</summary>
        static bool Reaches(AutomationSystem system, int from, int to, List<int> seen)
        {
            if (from == to)
                return true;

            if (seen.Contains(from))
                return false;

            seen.Add(from);
            var called = system.FindSequence(from);
            var steps = called?.Steps;
            for (var i = 0; steps != null && i < steps.Count; i++)
            {
                var run = steps[i] as Run;
                if (run != null && !run.Stops && !run.IsOff && Reaches(system, run.Number, to, seen))
                    return true;
            }

            return false;
        }

        /// <summary>The first step that has not been given a value its action or function needs, or none.</summary>
        static SequenceFault Unfilled(Bindings bindings, Sequence sequence, SystemInstance through)
        {
            for (var i = 0; i < sequence.Steps.Count; i++)
            {
                // A part not given yet is unfinished work, which is never carried out.
                if (MissingParts.In(sequence.Steps[i]))
                    return new SequenceFault(SequenceProblem.Unfilled, i, BlockTrouble.None, "");

                var test = TestOf(sequence.Steps[i]);
                if (test != null)
                {
                    var read = SystemInstance.Through(through, test.Targets);
                    foreach (var source in read)
                    {
                        GridEntity entity = bindings.Entity(source);
                        var value = entity == null ? null : test.Names(entity.Kind.Actions);
                        var left = value == null || value.OwnValue == null ? null : value.OwnValue.Missing(test.Arguments.Count);
                        if (left != null)
                            return new SequenceFault(SequenceProblem.Unfilled, i, BlockTrouble.None, left);
                    }

                    continue;
                }

                var act = sequence.Steps[i] as Act;
                if (act == null || !act.HasAction)
                    continue;

                var targets = SystemInstance.Through(through, act.Targets);
                foreach (var target in targets)
                {
                    GridEntity entity = bindings.Entity(target);
                    if (entity == null)
                        continue;

                    EntityAction doing = act.Names(entity.Kind.Actions);
                    if (doing == null)
                        continue;

                    var missing = doing.Missing(act.Arguments.Count);
                    if (missing != null)
                        return new SequenceFault(SequenceProblem.Unfilled, i, BlockTrouble.None, missing);
                }
            }

            return SequenceFault.None;
        }

        /// <summary>The first step reading a block that can't answer what it asks, naming the block, or none.</summary>
        static SequenceFault PassedOver(Bindings bindings, Sequence sequence, SystemInstance through)
        {
            for (var i = 0; i < sequence.Steps.Count; i++)
            {
                var test = TestOf(sequence.Steps[i]);
                if (test == null || Literal.HoldsExpression(test.Arguments))
                    continue;

                foreach (var target in SystemInstance.Through(through, test.Targets))
                {
                    GridEntity entity = bindings.Entity(target);
                    var value = entity == null ? null : test.Names(entity.Kind.Actions);
                    if (value?.OwnValue != null && !value.OwnValue.Answers(entity.Block, SystemInstance.Settled(through, test.Arguments)))
                        return new SequenceFault(SequenceProblem.PassedOver, i, BlockTrouble.None, entity.Name);
                }
            }

            return SequenceFault.None;
        }

        /// <summary>The first step naming a setting, written alone, that its member on one of its blocks also takes as one of its words; or none.</summary>
        /// <remarks>A member's words are known only from its blocks, so this is where such a name is found to mean two things.</remarks>
        static SequenceFault Ambiguous(Bindings bindings, Sequence sequence, SystemInstance through)
        {
            for (var i = 0; i < sequence.Steps.Count; i++)
            {
                var test = TestOf(sequence.Steps[i]);
                var act = sequence.Steps[i] as Act;
                var targets = test != null ? test.Targets : act != null && act.HasAction ? act.Targets : null;
                if (targets == null)
                    continue;

                foreach (var target in SystemInstance.Through(through, targets))
                {
                    var entity = bindings.Entity(target);
                    if (entity == null)
                        continue;

                    var shared = test != null
                        ? Shared(test.Names(entity.Kind.Actions), test.Arguments, test.Value)
                        : Shared(act.Names(entity.Kind.Actions), act.Arguments, default(Literal));
                    if (shared != null)
                        return new SequenceFault(SequenceProblem.Ambiguous, i, BlockTrouble.None, shared);
                }
            }

            return SequenceFault.None;
        }

        /// <summary>
        /// The first setting written alone among <paramref name="given" />, or as <paramref name="compared" />, that
        /// <paramref name="member" /> also takes as one of its words, where it stands; or null where there is none.
        /// </summary>
        static string Shared(EntityAction member, IList<Literal> given, Literal compared)
        {
            if (member == null)
                return null;

            var fields = new List<Field>();
            member.Fields(fields);
            var covered = 0;
            for (var f = 0; f < fields.Count; f++)
            {
                for (var i = covered; i < covered + fields[f].Covers && i < given.Count; i++)
                {
                    if (Takes(fields[f], given[i]))
                        return given[i].Text;
                }

                covered += fields[f].Covers;
            }

            // What a value is compared with is one of the value's own words, where it is asked for nothing.
            return given.Count == 0 && fields.Count == 1 && Takes(fields[0], compared) ? compared.Text : null;
        }

        /// <summary>Whether <paramref name="value" /> is a setting written alone that <paramref name="field" /> also takes as one of its words.</summary>
        static bool Takes(Field field, Literal value)
        {
            if (!value.IsSetting || value.IsKinded)
                return false;

            var words = field.Means ?? field.Words;
            return words != null && words.Contains(value.Text);
        }

        /// <summary>The first step given a value its action takes as another kind, or none.</summary>
        static SequenceFault Mistyped(Bindings bindings, Sequence sequence, SystemInstance through)
        {
            var compared = new List<Literal>(1);
            for (var i = 0; i < sequence.Steps.Count; i++)
            {
                var test = TestOf(sequence.Steps[i]);
                if (test != null && (test.Value.IsExpression || Literal.HoldsExpression(test.Arguments)))
                    continue;

                if (test != null)
                {
                    compared.Clear();
                    compared.Add(Settled(through, test.Value));
                    var refused = TestRefused(bindings, test, through, compared);
                    if (refused != null)
                        return new SequenceFault(SequenceProblem.Mistyped, i, BlockTrouble.None, refused);

                    continue;
                }

                var act = sequence.Steps[i] as Act;
                if (act == null || !act.HasAction || act.Arguments.Count == 0 || Literal.HoldsExpression(act.Arguments))
                    continue;

                var targets = SystemInstance.Through(through, act.Targets);
                foreach (var target in targets)
                {
                    GridEntity entity = bindings.Entity(target);
                    if (entity == null)
                        continue;

                    EntityAction doing = act.Names(entity.Kind.Actions);
                    var refused = doing?.Refused(SystemInstance.Settled(through, act.Arguments), true, entity.Block);
                    if (refused != null)
                        return new SequenceFault(SequenceProblem.Mistyped, i, BlockTrouble.None, refused);
                }
            }

            return SequenceFault.None;
        }

        /// <summary>
        /// What a block a test reads a member on refuses of what the test gives it: the name of the argument at fault, empty where it
        /// is what the member is compared with or how, or null where every block takes it.
        /// </summary>
        static string TestRefused(Bindings bindings, Comparison test, SystemInstance through, IList<Literal> compared)
        {
            var targets = SystemInstance.Through(through, test.Targets);
            foreach (var target in targets)
            {
                GridEntity entity = bindings.Entity(target);
                if (entity == null)
                    continue;

                EntityAction value = test.Names(entity.Kind.Actions);
                if (value != null && !value.Takes(compared))
                    return "";

                var refused = value?.OwnValue?.Refused(SystemInstance.Settled(through, test.Arguments), entity.Block);
                if (refused != null)
                    return refused;

                var offered = value != null;
                if (offered && Probe.Of(entity, test.Key, SystemInstance.Settled(through, test.Arguments), test.Quantifier,
                        test.Relation, Settled(through, test.Value)) == null)
                    return "";
            }

            return null;
        }

        /// <summary>The first step with a block lacking the facet <paramref name="through" /> chose of it in a slot, naming that block; or none.</summary>
        static SequenceFault MissingFacet(Bindings bindings, Sequence sequence, SystemInstance through)
        {
            if (through == null)
                return SequenceFault.None;

            for (var i = 0; i < sequence.Steps.Count; i++)
            {
                var test = TestOf(sequence.Steps[i]);
                var act = sequence.Steps[i] as Act;
                var targets = test != null ? test.Targets : act?.Targets;
                if (targets == null)
                    continue;

                foreach (var name in SystemInstance.Through(through, targets))
                {
                    GridEntity entity = bindings.Entity(name);
                    if (entity == null)
                        continue;

                    var member = test != null ? test.Names(entity.Kind.Actions) : act.Names(entity.Kind.Actions);
                    if (member?.Type == null)
                        continue;

                    var number = through.FacetOf(targets, name);
                    if (number > 0 && member.Type.Find(entity.Kind, number) == null)
                        return new SequenceFault(SequenceProblem.MissingFacet, i, BlockTrouble.None, entity.Name);
                }
            }

            return SequenceFault.None;
        }

        /// <summary>
        /// The first step doing something in a namespace the host lacks, outside a branch taken only while the host has it, as
        /// a fault the sequence waits on; or none.
        /// </summary>
        /// <remarks>Asked when the program is checked and when its watches are matched, on no tick; it reads no block.</remarks>
        static SequenceFault Uninstalled(Sequence sequence)
        {
            HashSet<string> assumed = null;
            for (var i = 0; i < sequence.Steps.Count; i++)
            {
                var provider = ProviderOf(sequence.Steps[i]);
                if (provider.Length == 0)
                    provider = AwaitedBy(sequence.System, sequence.Steps[i]);

                if (provider.Length == 0 || HostNamespaces.Has(provider))
                    continue;

                if (assumed == null)
                    assumed = new HashSet<string>();

                HostTest.Assumed(sequence.Steps, i, assumed);
                if (!assumed.Contains(provider))
                    return SequenceFault.Uninstalled(i, provider);
            }

            return SequenceFault.None;
        }

        /// <summary>
        /// The namespace of the type of a state of <paramref name="system" /> that <paramref name="step" /> sets or reads, where the
        /// host lacks that namespace; or empty where the step touches no such state.
        /// </summary>
        static string AwaitedBy(AutomationSystem system, Step step)
        {
            if (system == null)
                return "";

            foreach (var state in system.States)
            {
                if (AutomationSystem.Awaits(state.Type) && ((step as SetState)?.State == state.Name || StateMentions.Reads(step, state.Name)))
                    return state.Type.Substring(0, state.Type.LastIndexOf('.'));
            }

            return "";
        }

        /// <summary>The namespace what <paramref name="step" /> reads or does is in, or empty where it names none or no member.</summary>
        static string ProviderOf(Step step)
        {
            var test = TestOf(step);
            if (test != null)
                return test.Provider;

            var act = step as Act;
            return act != null && act.HasAction ? act.Provider : "";
        }

        /// <summary>The first step whose blocks do not offer what it does, or offer more than one member its bare name could mean; or none.</summary>
        /// <remarks>
        /// Every block the step names has to offer it. A step in a namespace the host lacks is <see cref="Uninstalled" />'s
        /// to say, or is in a branch taken only while the host has it, which is never reached.
        /// </remarks>
        static SequenceFault Unoffered(Bindings bindings, Sequence sequence, SystemInstance through)
        {
            for (var i = 0; i < sequence.Steps.Count; i++)
            {
                var test = TestOf(sequence.Steps[i]);
                var act = sequence.Steps[i] as Act;
                var provider = ProviderOf(sequence.Steps[i]);
                if (provider.Length > 0 && !HostNamespaces.Has(provider))
                    continue;

                if (test != null)
                {
                    var read = SystemInstance.Through(through, test.Targets);
                    foreach (var source in read)
                    {
                        GridEntity entity = bindings.Entity(source);
                        if (entity != null && test.Ambiguous(entity.Kind.Actions))
                            return new SequenceFault(SequenceProblem.Ambiguous, i, BlockTrouble.None, test.MemberId);

                        if (entity != null && test.Names(entity.Kind.Actions) == null)
                            return new SequenceFault(SequenceProblem.Unoffered, i);
                    }

                    continue;
                }

                if (act == null || !act.HasAction)
                    continue;

                var targets = SystemInstance.Through(through, act.Targets);
                foreach (var target in targets)
                {
                    GridEntity entity = bindings.Entity(target);
                    if (entity != null && act.Ambiguous(entity.Kind.Actions))
                        return new SequenceFault(SequenceProblem.Ambiguous, i, BlockTrouble.None, act.ActionId);

                    if (entity != null && act.Names(entity.Kind.Actions) == null)
                        return new SequenceFault(SequenceProblem.Unoffered, i);
                }
            }

            return SequenceFault.None;
        }
    }
}
