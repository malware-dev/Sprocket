using Sprocket.Host.SpaceEngineers.Framework.Game.Grids;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Storage.Memory;
using Sprocket.ModSupport;
using System;
using System.Collections.Generic;
using Sandbox.ModAPI;

namespace Sprocket.Host.SpaceEngineers.Framework.Running
{
    /// <summary>
    /// Runs one sequence, and carries everything the editor needs to show what it is
    /// doing right now.
    /// </summary>
    public sealed class SequenceRunner
    {
        // Why the run is ending, told to the mods' actions it calls off; what ends it says so just before, and calling off forgets it; null where nothing has said.
        SprocketCancelCause? _cause;

        // Ticks between looks, at an await, for something that has sent its blocks the other way.
        const int Conflicts = 60;

        readonly Sequence _sequence;

        // Stored in what the world saves.
        readonly RunMemory _memory;

        readonly CompiledRun _workings;

        // The text each set step of a text state last converted a value to, made the first time one converts.
        Dictionary<SetState, JoinedText> _converted;

        readonly RunFaults _faults;

        /// <summary>
        /// One sequence, running for one of a system.
        /// </summary>
        /// <remarks>
        /// A null <paramref name="instance" /> means the slots are the blocks themselves. A run <paramref name="memory" />
        /// already holds takes up where it was, on the rota as well; a new one is given the next place.
        /// </remarks>
        public SequenceRunner(Sequence sequence, SystemInstance instance, AutomationRunner owner, RunMemory memory)
        {
            _sequence = sequence;
            _instance = instance;
            _owner = owner;
            _rota = owner.Rota;
            _memory = memory;
            _workings = new CompiledRun(sequence, instance, owner, memory, Heard);
            _on = CanRun;

            var kept = memory.Busy != null;
            if (!kept)
            {
                memory.Busy = new ShiftMemory { Place = _rota.Join() };
                memory.ConflictsAt = -Conflicts;
            }

            _busy = new Shift(memory.Busy, Continued);
            _faults = new RunFaults(sequence, instance, owner, memory, kept);

            if (!kept)
                return;

            _rota.Restore(_busy);

            // What the world remembered can be of the program before an edit; a run at a step it no longer has is ended.
            if (IsRunning && !Fits())
            {
                Finish();
                return;
            }

            // A run held for blocks that say when they get there listens to them from the first tick after the world loads,
            // whenever its own next look falls.
            if (IsRunning && _memory.Holding)
            {
                _listen = new Shift(0, Listen);
                _rota.At(_listen, int.MinValue);
            }

            if (!IsRunning || _busy.Listed)
                return;

            // Nothing in a session leaves a run going with nothing to move it; only what was written down can.
            GameLog.Say($"A run of \"{_sequence.Name}\" had nothing on the rota to move it, and was put back.");
            _rota.At(_busy, int.MinValue);
        }

        /// <summary>Whether every step the remembered run is at, or waits on, is a step of the sequence, and each it waits on an act.</summary>
        bool Fits()
        {
            var steps = _sequence.Steps;
            if (_memory.Step >= steps.Count && !_memory.AwaitsGroup)
                return false;

            foreach (var step in _memory.Outstanding)
            {
                if (step < 0 || step >= steps.Count || !(steps[step] is Act))
                    return false;
            }

            return true;
        }

        /// <summary>Works out the acts the run is held for, which listens to every block among them that says when it gets there.</summary>
        /// <remarks>Once, on the first tick after a run is taken up from what the world remembered; looks at nothing and moves nothing on.</remarks>
        void Listen(int tick)
        {
            _bindings = _owner.Current;
            foreach (var step in _memory.Outstanding)
            {
                if (((Act)_sequence.Steps[step]).HasAction)
                    _workings.Compile(step, _bindings);
            }
        }

        /// <summary>What it remembers, which the world's save writes.</summary>
        public RunMemory Memory => _memory;

        /// <summary>
        /// Starts another sequence of the same system, on the same one of it.
        /// </summary>
        /// <remarks>Set by whatever owns the runners; null until then.</remarks>
        public Action<int, bool> Calls { get; set; }

        readonly SystemInstance _instance;

        /// <summary>
        /// Whether this sequence may run for this one of its system.
        /// </summary>
        /// <remarks>Two switches, both of which have to be on: its system's and this instance's.</remarks>
        bool CanRun => _sequence.CanRun(_instance);

        // Whether it could run when last told of a switch, so switching it back on is told from any other pass.
        bool _on;

        Bindings _bindings;

        /// <summary>The sequence this runs.</summary>
        public Sequence Sequence => _sequence;

        /// <summary>Whether a run of it is under way.</summary>
        public bool IsRunning
        {
            get { return _memory.Running; }
            private set { _memory.Running = value; }
        }

        /// <summary>What stopped the last run from outside before it finished, or none.</summary>
        public StopCause StoppedBy
        {
            get { return (StopCause)_memory.StoppedBy; }
            private set
            {
                if (_memory.StoppedBy != (int)value)
                    _owner.Revise();

                _memory.StoppedBy = (int)value;
            }
        }

        /// <summary>The step the last run was at when something stopped it.</summary>
        public int StoppedAt
        {
            get { return _memory.StoppedAt; }
            private set { _memory.StoppedAt = value; }
        }

        /// <summary>The number of the sequence that stopped the last run, where <see cref="StoppedBy" /> is a sequence.</summary>
        public int StoppedFrom
        {
            get { return _memory.StoppedFrom; }
            private set { _memory.StoppedFrom = value; }
        }

        /// <summary>Which step is executing or waiting, or -1 when idle or waiting for its group, before its first step.</summary>
        public int CurrentStep => _memory.AwaitsGroup ? -1 : _memory.Step;

        /// <summary>True while the sequence is held at an await or a wait.</summary>
        public bool IsWaiting
        {
            get { return _memory.Waiting; }
            private set
            {
                if (_memory.Waiting != value)
                    _owner.Revise();

                _memory.Waiting = value;
            }
        }

        /// <summary>The one of its system this runs on, or null where the system has none.</summary>
        public SystemInstance Instance => _instance;

        /// <summary>What is known to be wrong with this sequence on the one of its system it runs on, or none.</summary>
        /// <remarks>Read, never worked out, and the worst news first.</remarks>
        public SequenceFault Fault => _faults.Fault;

        /// <summary>What is known to be wrong with this run, as each part of Sprocket finds it.</summary>
        public RunFaults Faults => _faults;

        readonly AutomationRunner _owner;
        readonly Rota _rota;

        readonly Shift _busy;

        // Once, after a held run is taken up from what the world remembered; null otherwise.
        readonly Shift _listen;


        /// <summary>
        /// What a block being waited on says has taken it out of this sequence's hands, at its step and naming it, or none;
        /// and keeps what one says stops it finishing.
        /// </summary>
        /// <remarks>
        /// Asked on a cadence of a run already held, and only of the blocks of the steps holding it; each answer costs the
        /// block a component lookup and a comparison.
        /// </remarks>
        SequenceFault Troubled()
        {
            var stuck = SequenceFault.None;
            foreach (var step in _memory.Outstanding)
            {
                var compiled = _workings.Compile(step, _bindings);
                foreach (var acted in compiled.Acts)
                {
                    var until = acted.Action.Until;
                    if (until == null)
                        continue;

                    // Switched off, unpowered or broken on the way: it gets no further until somebody sees to it.
                    var entity = acted.Entity;
                    var reached = until.Holds(entity.Block, acted.Seen);
                    if (!reached && entity.Stalls(acted.Action))
                    {
                        if (!stuck.Exists)
                            stuck = new SequenceFault(SequenceProblem.Stalled, step, BlockTrouble.None, entity.Name);

                        continue;
                    }

                    // Done what it was told short of the state, which only the block can say; the step is settled there.
                    if (!reached && acted.Bound.Done(entity.Block, acted.Seen))
                    {
                        acted.Done = true;
                        continue;
                    }

                    BlockTrouble said = acted.Bound.Trouble(entity.Block, acted.Seen);
                    if (said.Ends)
                    {
                        _faults.Hold(stuck);
                        return new SequenceFault(said.Fails ? SequenceProblem.Failed : SequenceProblem.Conflicted, step, said, entity.Name);
                    }

                    if (said.Exists && !stuck.Exists)
                        stuck = new SequenceFault(SequenceProblem.Stuck, step, said, entity.Name);
                }
            }

            _faults.Hold(stuck);
            return SequenceFault.None;
        }

        /// <summary>How much of a wait is left to spend, in ticks.</summary>
        /// <remarks>Written down when a world is saved, so a pause survives being reloaded.</remarks>
        public int WaitTicks
        {
            get
            {
                if (_memory.WaitUntil < 0)
                    return _memory.WaitTicks;

                // From the runner's clock, since nothing looks at a run between the start of a wait and its end.
                var left = _memory.WaitUntil - _owner.CurrentTick;
                return left > 0 ? left : 0;
            }
        }

        /// <summary>The tick the last run started on.</summary>
        public int LastFiredTick
        {
            get { return _memory.LastFired; }
            private set { _memory.LastFired = value; }
        }

        /// <summary>How many runs have started.</summary>
        public int FiredCount
        {
            get { return _memory.Fired; }
            private set { _memory.Fired = value; }
        }

        /// <summary>
        /// How often the trigger fired while the sequence was already running, since it was last switched on.
        /// </summary>
        /// <remarks>A trigger that fires while the sequence runs is skipped, never queued.</remarks>
        public int SkippedCount
        {
            get { return _memory.Skipped; }
            private set { _memory.Skipped = value; }
        }

        /// <summary>The tick the trigger last fired while the sequence was already running.</summary>
        public int LastSkippedTick
        {
            get { return _memory.LastSkipped; }
            private set { _memory.LastSkipped = value; }
        }

        /// <summary>
        /// How often something called this sequence while it was switched off, since it was last switched on.
        /// </summary>
        /// <remarks>Calls only: its own trigger firing while it is off is not counted.</remarks>
        public int RefusedCount
        {
            get { return _memory.Refused; }
            private set { _memory.Refused = value; }
        }

        /// <summary>Why the last call counted in <see cref="RefusedCount" /> was refused, or <see cref="RunRefusal.Unknown" /> where none is counted.</summary>
        public RunRefusal LastRefusal => (RunRefusal)_memory.RefusedFor;

        /// <summary>Stops the run where what it runs on has just been switched off, however it was started.</summary>
        /// <remarks>
        /// Told on the tick a switch is flipped, and on no other. Nothing moves on while the machine Sprocket runs on is
        /// unpowered or switched off, and what was running is kept rather than stopped; the run's own next look stops it
        /// once the machine is back.
        /// </remarks>
        public void Switched()
        {
            // Switched back on, it counts the starts it misses and refuses afresh, as the reason it was off goes too.
            var on = CanRun;
            if (on && !_on)
            {
                SkippedCount = 0;
                RefusedCount = 0;
                _memory.RefusedFor = (int)RunRefusal.Unknown;
            }

            _on = on;
            if (IsRunning && _owner.Live && !CanRun && !Cleaning)
                Interrupt(StopCause.Switch, 0);
        }

        /// <summary>Takes the run a step further: done when what it is waiting on is due.</summary>
        void Continued(int tick)
        {
            Enter(tick);
            if (!IsRunning)
                return;

            // Held, not stopped, and looked at again once the machine could have come back.
            if (!_owner.Live)
            {
                _rota.Every(_busy, Rota.Ten);
                return;
            }

            // Its catch and finally run on, switched off, to their end.
            if (!CanRun && !Cleaning)
            {
                Interrupt(StopCause.Switch, 0);
                return;
            }

            if (_memory.AwaitsGroup)
            {
                if (GroupBusy())
                {
                    Schedule();
                    return;
                }

                _memory.AwaitsGroup = false;
                IsWaiting = false;
                EnterStep();
            }

            Advance();
            Schedule();
        }

        void Enter(int tick)
        {
            _memory.Looked = tick;
            // Held for the tick rather than passed down, because every step of a tick wants it. Both entry points
            // set it, so nothing reads one left from a previous tick.
            _bindings = _owner.Current;
        }

        /// <summary>Puts the run's next look on the rota, for whatever it has stopped at.</summary>
        void Schedule()
        {
            if (!IsRunning)
            {
                _rota.Leave(_busy);
                return;
            }

            // The sequence it waits for wakes it as it ends; the slow look only covers a world loaded mid-wait.
            if (_memory.AwaitsGroup)
            {
                _rota.Every(_busy, Rota.Hundred);
                return;
            }

            if (_memory.Holding)
            {
                // Every block says when it gets there, so it is looked at then, and once in a hundred ticks in case it never says.
                if (Announced())
                {
                    _rota.Every(_busy, Rota.Hundred);
                    return;
                }

                // Looking at the blocks again and again until they have finished is a repeat, so the world's fastest update holds it.
                var period = new Hold(_memory.HoldSince, _memory.HoldExpected).Period(_memory.Looked);
                _rota.Every(_busy, Math.Max(period, _owner.FastestUpdate));
                return;
            }

            if (_memory.WaitUntil >= 0)
            {
                _rota.At(_busy, _memory.WaitUntil);
                return;
            }

            _rota.At(_busy, _memory.Looked + 1);
        }

        /// <summary>Takes this sequence off the rota for good, when it or its Sprocket no longer exists, leaving what it remembers as it was.</summary>
        /// <remarks>What it remembers may be another runner's now, as where a client's edit builds the Sprocket again, so letting go of the rota must not change it.</remarks>
        public void Retire()
        {
            _busy.Forget();
            _rota.Leave(_busy);
            if (_listen != null)
                _rota.Leave(_listen);

            _workings.Deafen();
        }

        /// <summary>Whether everything the run is held for is a block listened to for getting where it was told, and no sequence it started.</summary>
        /// <remarks>Reads what is worked out already, and asks the blocks nothing.</remarks>
        bool Announced()
        {
            if (_memory.Started.Count > 0)
                return false;

            foreach (var step in _memory.Outstanding)
            {
                if (!((Act)_sequence.Steps[step]).HasAction)
                    continue;

                var compiled = _workings.Compile(step, _bindings);
                foreach (var acted in compiled.Acts)
                {
                    if (acted.Action.Until != null && !acted.Heard)
                        return false;
                }
            }

            return true;
        }

        /// <summary>A block the run listens to says it may have got where it was told: a run held for it is looked at on the next tick.</summary>
        void Heard()
        {
            if (IsRunning && _memory.Holding)
                _rota.At(_busy, _owner.CurrentTick + 1);
        }

        /// <summary>Starts the sequence by name, from another sequence, a trigger or a button.</summary>
        /// <remarks>
        /// Refused, and counted, where the machine has no power, where the sequence is switched off, or where a slot it needs
        /// is empty, whoever asks.
        /// </remarks>
        public void Call(Bindings bindings, int tick, bool live = true,
            bool byHand = false)
        {
            _bindings = bindings;
            _memory.Looked = tick;

            // Power is refused whoever asks, a person at the screen included.
            if (!live)
            {
                Refuse(tick, RunRefusal.Unpowered);
                return;
            }

            if (!CanRun)
            {
                Refuse(tick, Off());
                return;
            }

            if (_faults.Found.Waits)
            {
                Refuse(tick, Waiting());
                return;
            }

            if (IsRunning)
            {
                SkippedCount++;
                LastSkippedTick = tick;
                _owner.Log?.Refused(this, tick, RunRefusal.Busy);
                HeldBy = null;
                return;
            }

            bool waits;
            if (Held(tick, out waits))
                return;

            _memory.ByHand = byHand;
            Start(tick, byHand ? RunStart.Hand : RunStart.Call, waits);
        }

        /// <summary>Counts a call refused for <paramref name="why" />, which is kept as the reason of the last.</summary>
        void Refuse(int tick, RunRefusal why)
        {
            RefusedCount++;
            _memory.RefusedFor = (int)why;
            _owner.Log?.Refused(this, tick, why);
        }

        /// <summary>Which switch keeps it from running: its logic system's where that is off, otherwise its installation's.</summary>
        RunRefusal Off()
        {
            return _sequence.System != null && !_sequence.System.Enabled ? RunRefusal.SystemOff : RunRefusal.InstallationOff;
        }

        /// <summary>What it waits for before it can run: a mod its steps need, or a slot filled.</summary>
        RunRefusal Waiting()
        {
            return _faults.Found.AwaitsNamespace ? RunRefusal.Uninstalled : RunRefusal.EmptySlot;
        }

        /// <summary>Whether the run under way was started by hand, from the editor's play button.</summary>
        public bool ByHand => _memory.ByHand;

        /// <summary>
        /// Starts the sequence because its trigger fired, where it may run and is not already running.
        /// </summary>
        /// <remarks>
        /// A switched-off sequence, or one waiting for a slot to be filled, lets its own trigger go by uncounted; one already
        /// running counts it as skipped.
        /// </remarks>
        public void Triggered(Bindings bindings, int tick)
        {
            _bindings = bindings;
            _memory.Looked = tick;

            if (!CanRun || _faults.Found.Waits)
            {
                _owner.Log?.Refused(this, tick, !CanRun ? Off() : Waiting());
                return;
            }

            if (IsRunning)
            {
                SkippedCount++;
                LastSkippedTick = tick;
                _owner.Log?.Refused(this, tick, RunRefusal.Busy);
                HeldBy = null;
                return;
            }

            bool waits;
            if (Held(tick, out waits))
                return;

            _memory.ByHand = false;
            Start(tick, RunStart.Trigger, waits);
        }

        /// <summary>
        /// Ends the run, and calls off what it had in flight; where it has a finally it has not reached, the run goes on there
        /// instead.
        /// </summary>
        public void Stop()
        {
            // A run still waiting for its group has done none of its steps, its finally included.
            if (AwaitsGroup)
            {
                End();
                return;
            }

            if (!Handle(false))
                End();
        }

        /// <summary>Ends the run where it fails: in its catch where it has one it has not reached, then its finally; or at once.</summary>
        void Fail()
        {
            // A failure the run meets itself; a stop or an abort has said why already.
            if (_cause == null)
                _cause = SprocketCancelCause.Failed;
            if (!Handle(true))
                End();
        }

        /// <summary>Ends the run at once, and calls off what it had in flight.</summary>
        void End()
        {
            Called();
            Finish();
            _owner.Forced.Release(this);
        }

        /// <summary>
        /// Whether the run is in its catch or finally, which run on to their end though what it runs on is switched off.
        /// </summary>
        /// <remarks>Walks the lines, so it is asked as something switches off or ends the run, never every tick.</remarks>
        public bool Cleaning => IsRunning && !_memory.AwaitsGroup && _memory.Step >= _sequence.HandlersAt;

        /// <summary>
        /// Takes the run, ending where it <paramref name="fails" /> or not, on into its catch, where it fails before reaching it,
        /// or else its finally, where it has not reached that; calls off what it had in flight first. False where there is
        /// neither to go to, and the run is to end.
        /// </summary>
        bool Handle(bool fails)
        {
            if (!IsRunning)
                return false;

            var at = _memory.Step;
            var finallyAt = _sequence.FinallyAt;
            if (finallyAt >= 0 && at > finallyAt)
                return false;

            var catchAt = _sequence.CatchAt;
            var caught = catchAt >= 0 && at > catchAt;
            int to;
            if (fails && catchAt >= 0 && !caught)
                to = catchAt + 1;
            else if (finallyAt >= 0)
                to = finallyAt + 1;
            else
                return false;

            Called();
            Release();
            _memory.Started.Clear();
            _memory.Holding = false;
            IsWaiting = false;
            Go(to);
            _owner.Log?.Handling(this, _owner.CurrentTick, to - 1);
            _rota.At(_busy, _owner.CurrentTick + 1);
            return true;
        }

        /// <summary>
        /// Ends the run from outside, as <see cref="Stop" /> does, and keeps what stopped it and at which step, where
        /// <paramref name="sequence" /> is the number of the sequence that did, where one did.
        /// </summary>
        /// <remarks>Kept until the sequence next runs, and only where it was running.</remarks>
        public void Interrupt(StopCause by, int sequence)
        {
            var running = IsRunning;
            var at = _memory.Step;
            _cause = by == StopCause.Switch ? SprocketCancelCause.SwitchedOff : SprocketCancelCause.Stopped;
            Stop();
            if (!running)
                return;

            _owner.Log?.Stopped(this, _owner.CurrentTick, at, by, sequence);
            StoppedBy = by;
            StoppedAt = at;
            StoppedFrom = sequence;
        }

        /// <summary>Ends a run that has done its last step, leaving what it started to carry on.</summary>
        /// <remarks>A last step with no wait after it leaves what it started still in flight when the run ends.</remarks>
        void Finish()
        {
            AnswerHeard();
            IsRunning = false;
            IsWaiting = false;
            _memory.ByHand = false;
            _memory.Step = -1;
            _memory.WaitTicks = 0;
            _memory.WaitUntil = -1;
            _memory.Holding = false;
            Release();
            _memory.Started.Clear();
            _rota.Leave(_busy);
            _memory.AwaitsGroup = false;
            Freed();
        }

        /// <summary>Tells every block still being waited on to call off what was started on it, saying why the run ends, and forgets why.</summary>
        void Called()
        {
            var cause = _cause ?? SprocketCancelCause.Stopped;
            _cause = null;
            if (_bindings == null)
                return;

            foreach (var step in _memory.Outstanding)
            {
                var act = (Act)_sequence.Steps[step];
                if (!act.HasAction || act.Sets)
                    continue;

                var compiled = _workings.Compile(step, _bindings);
                foreach (var acted in compiled.Acts)
                {
                    if (acted.Bound != null)
                        acted.Bound.Stop(acted.Entity.Block, cause);
                }
            }
        }

        /// <summary>
        /// Whether every block the act at <paramref name="step" /> acted on has got to what the action
        /// was reaching for.
        /// </summary>
        /// <remarks>
        /// An action that waits for nothing is done the instant it is invoked. A block that has said it is done with what it
        /// was told, short of what it waits for, is settled until the act is done again or the run ends.
        /// </remarks>
        bool Settled(int step)
        {
            var act = (Act)_sequence.Steps[step];
            if (!act.HasAction)
                return true;

            var compiled = _workings.Compile(step, _bindings);
            foreach (var acted in compiled.Acts)
            {
                var until = acted.Action.Until;
                if (until != null && !acted.Done && !until.Holds(acted.Entity.Block, acted.Seen))
                    return false;
            }

            return true;
        }

        /// <summary>Lets go of everything being waited on, forgetting what any block said it was done with.</summary>
        void Release()
        {
            _workings.Forget();

            _memory.Outstanding.Clear();
            _memory.Acts.Clear();
        }

        /// <summary>Waits on the act at <paramref name="step" />, keeping what is remembered of each of its blocks in what the world saves.</summary>
        void WaitOn(int step)
        {
            _memory.Outstanding.Add(step);
            _workings.Listed(_workings.Compile(step, _bindings));
        }

        /// <summary>
        /// Whether another sequence of this one's group runs in the same instance, which, in an exclusive group, skips this start,
        /// as a start while it runs is skipped, and keeps which sequence held it. In a preemptive group the other is stopped
        /// instead, and <paramref name="waits" /> says whether one still runs its finally, which this run waits for.
        /// </summary>
        /// <remarks>Asked only as a run is asked to start; walks the system's sequences only where this one is in a group.</remarks>
        bool Held(int tick, out bool waits)
        {
            waits = false;
            var name = _sequence.Group;
            var system = _sequence.System;
            if (name.Length == 0 || system == null)
                return false;

            var group = system.FindGroup(name);
            var preempts = group != null && group.Mode == GroupMode.Preemptive;
            var sequences = system.Sequences;
            for (var i = 0; i < sequences.Count; i++)
            {
                var other = sequences[i];
                if (other == _sequence || other.Group != name)
                    continue;

                var run = _owner.Get(other, _instance);
                if (run == null || !run.IsRunning)
                    continue;

                if (!preempts)
                {
                    SkippedCount++;
                    LastSkippedTick = tick;
                    HeldBy = other;
                    _owner.Log?.Refused(this, tick, RunRefusal.Held);
                    return true;
                }

                // A finally under way finishes: a stop would cut it short.
                if (!run.Cleaning)
                    run.Interrupt(StopCause.Sequence, _sequence.Number);

                if (run.IsRunning && !run.AwaitsGroup)
                    waits = true;
            }

            return false;
        }

        /// <summary>
        /// Whether the run was started in a preemptive group and waits for another sequence of it to finish its finally before
        /// its first step.
        /// </summary>
        public bool AwaitsGroup => IsRunning && _memory.AwaitsGroup;

        /// <summary>Whether a sequence of this one's group, other than this one, still runs in the same instance.</summary>
        /// <remarks>Asked as a run waiting for its group is woken, never every tick.</remarks>
        bool GroupBusy()
        {
            var name = _sequence.Group;
            var system = _sequence.System;
            if (name.Length == 0 || system == null)
                return false;

            var sequences = system.Sequences;
            for (var i = 0; i < sequences.Count; i++)
            {
                var other = sequences[i];
                if (other == _sequence || other.Group != name)
                    continue;

                var run = _owner.Get(other, _instance);
                if (run != null && run.IsRunning && !run.AwaitsGroup)
                    return true;
            }

            return false;
        }

        /// <summary>Wakes the runs of this one's group that wait for it, on the next tick, now that it has ended.</summary>
        void Freed()
        {
            var name = _sequence.Group;
            var system = _sequence.System;
            if (name.Length == 0 || system == null)
                return;

            var sequences = system.Sequences;
            for (var i = 0; i < sequences.Count; i++)
            {
                var other = sequences[i];
                if (other == _sequence || other.Group != name)
                    continue;

                var run = _owner.Get(other, _instance);
                if (run != null && run.AwaitsGroup)
                    run.Wake();
            }
        }

        /// <summary>Looks at the run on the next tick.</summary>
        void Wake()
        {
            _rota.At(_busy, _owner.CurrentTick + 1);
        }

        /// <summary>
        /// The sequence whose run skipped the last start of this one, with the same <c>exclusive</c> id, or null where the last
        /// start went ahead or was skipped for another reason; not stored in what the world saves.
        /// </summary>
        public Sequence HeldBy { get; private set; }

        void Start(int tick, RunStart how, bool waits)
        {
            HeldBy = null;
            _owner.Log?.Started(this, tick, how);
            LastFiredTick = tick;
            FiredCount++;
            IsRunning = true;

            // What stopped the last run is about the last run.
            _faults.Quit = SequenceFault.None;
            _faults.Met(SequenceFault.None);
            _faults.Hold(SequenceFault.None);
            StoppedBy = StopCause.None;
            _memory.Step = 0;
            _memory.AwaitsGroup = waits;
            if (waits)
            {
                IsWaiting = true;
                Schedule();
                return;
            }

            EnterStep();
            Advance();
            Schedule();
        }

        void EnterStep()
        {
            AnswerHeard();
            _memory.WaitTicks = 0;
            _memory.WaitUntil = -1;
            if (_memory.Step < 0 || _memory.Step >= _sequence.Steps.Count)
                return;

            _owner.Log?.Entered(this, _owner.CurrentTick, _memory.Step);
            var wait = _sequence.Steps[_memory.Step] as Wait;
            if (wait != null)
                _memory.WaitTicks = Waited(wait);
        }

        /// <summary>Works out the value the set step <paramref name="set" /> takes from its expression, into <paramref name="value" />, or why it has none; a value its state does not hold is mistyped.</summary>
        ExpressionFailure Stated(SetState set, out Literal? value)
        {
            Literal worked;
            value = null;
            var failure = _workings.Evaluate(set.Expression, _bindings, out worked);
            if (failure != ExpressionFailure.None)
                return failure;

            var state = _sequence.System.FindState(set.State);
            if (state == null)
                return ExpressionFailure.Mistyped;

            if (!StateValues.Fits(_sequence.System, state, worked))
                return ExpressionFailure.Mistyped;

            value = state.Kind == ValueKind.Text && worked.Kind != ValueKind.Text ? Converted(set, worked) : StateValues.Held(state, worked);
            return ExpressionFailure.None;
        }

        /// <summary>The value the set step <paramref name="set" /> copies from another state, converted to text where it sets a text state from one of another type; null otherwise.</summary>
        Literal? Copied(SetState set)
        {
            var system = _sequence.System;
            var state = system.FindState(set.State);
            if (state == null || state.Kind != ValueKind.Text)
                return null;

            var from = system.FindState(set.From);
            if (from == null || from.Kind == ValueKind.Text)
                return null;

            return Converted(set, _owner.States.Read(system, _instance, from));
        }

        /// <summary><paramref name="value" />, which the set step <paramref name="set" /> gives a text state, converted to text.</summary>
        /// <remarks>Asked each time the step is reached: the value it converted last time gives the text it gave, and makes no new one.</remarks>
        Literal Converted(SetState set, Literal value)
        {
            if (_converted == null)
                _converted = new Dictionary<SetState, JoinedText>();

            JoinedText last;
            if (!_converted.TryGetValue(set, out last))
            {
                last = new JoinedText();
                _converted.Add(set, last);
            }

            if (last.Text.Kind == ValueKind.Text && StateMentions.Same(value, last.Left))
                return last.Text;

            last.Left = value;
            last.Text = Literal.Of(value.AsText);
            return last.Text;
        }

        // Why the expression the wait just entered holds has no duration, said where the run next looks at the step.
        ExpressionFailure _unreckoned;

        /// <summary>How long <paramref name="wait" /> lasts, in ticks, working out the expression it holds; none where that has no duration.</summary>
        /// <remarks>Asked as the step is entered, never on a tick.</remarks>
        int Waited(Wait wait)
        {
            if (wait.Expression == null)
                return wait.TicksIn(_instance);

            Literal duration;
            var failure = _workings.Evaluate(wait.Expression, _bindings, out duration);
            if (failure == ExpressionFailure.None && duration.Kind != ValueKind.Duration)
                failure = ExpressionFailure.Mistyped;

            _unreckoned = failure;
            return failure == ExpressionFailure.None ? Math.Max(0, duration.Duration.Ticks) : 0;
        }

        /// <summary>
        /// Walks the steps until something holds the sequence up.
        /// </summary>
        /// <remarks>An act starts and the next line follows in the same tick, so acts overlap until an await.</remarks>
        void Advance()
        {
            // A block a step changes may announce it at once; what waits on it is answered once the steps are done.
            _rota.Occupy();
            try
            {
                Proceed();
            }
            finally
            {
                _rota.Free();
            }
        }

        /// <summary>Does the run's steps from the one it stands at, until one holds it, waits, or the run ends.</summary>
        void Proceed()
        {
            while (_memory.Step >= 0 && _memory.Step < _sequence.Steps.Count)
            {
                var step = _sequence.Steps[_memory.Step];

                // Switched off: kept, and never done, and an if switched off takes its branches with it.
                if (step.IsOff)
                {
                    if (step is If)
                        Go(_sequence.EndOf(_memory.Step) + 1);
                    else
                        Step();

                    continue;
                }

                // A part not given yet: unfinished work, never carried out, which ends the run here.
                if (_workings.Unfinished(_memory.Step, _bindings))
                {
                    IsWaiting = false;
                    Meet(new SequenceFault(SequenceProblem.Unfilled, _memory.Step, BlockTrouble.None, ""));
                    return;
                }

                var act = step as Act;
                if (act != null)
                {
                    // Held for a block's answer: its values are looked at again before the step is built, which waits for them.
                    if (_awaited != null && _workings.AwaitsAnswer(_memory.Step, _bindings))
                    {
                        AwaitAnswer();
                        return;
                    }

                    IsWaiting = false;

                    // A block the step needs that is gone, or may have been swapped, is found here; the working-out it rests
                    // on is done once per change.
                    var needed = act.HasAction ? _workings.Compile(_memory.Step, _bindings) : null;
                    if (needed != null && needed.Problem != SequenceProblem.None)
                    {
                        Meet(new SequenceFault(needed.Problem, _memory.Step, BlockTrouble.None, needed.Which));
                        return;
                    }

                    // What the step is given is worked out as it is reached, so a step reached again takes the values of the moment.
                    if (needed != null)
                    {
                        _workings.Refresh(_memory.Step, needed, _bindings);
                        if (needed.Failure != ExpressionFailure.None)
                        {
                            Meet(SequenceFault.Worked(needed.Failure, _memory.Step));
                            return;
                        }
                    }

                    // Asked of a block that is off, an action or a value is lost, so the run ends here and says so.
                    var unable = needed == null ? SequenceFault.None : Unable(needed);
                    if (unable.Exists)
                    {
                        Meet(unable);
                        return;
                    }

                    Execute(_memory.Step);
                    if (needed != null)
                        _owner.Log?.Acted(this, _memory.Looked, _memory.Step, needed);

                    // Refused on the spot: the run ends here and says which block.
                    var refused = Refused(_memory.Step);
                    if (refused.Exists)
                    {
                        Meet(refused);
                        return;
                    }

                    // Kept so an await below knows what it is waiting for; an instant action is nothing to wait on.
                    if (!Settled(_memory.Step))
                        WaitOn(_memory.Step);

                    Step();
                    continue;
                }

                var abort = step as Abort;
                if (abort != null)
                {
                    IsWaiting = false;
                    Aborted(abort);
                    return;
                }

                var run = step as Run;
                if (run != null)
                {
                    IsWaiting = false;

                    // Started and left to it, until an await below waits for it.
                    if (Calls != null)
                        Calls(run.Number, run.Stops);

                    if (!run.Stops)
                        _memory.Started.Add(run.Number);

                    // Stopped by that: by stopping itself, or by a sequence it ran; or the one it ran met trouble and
                    // switched the system off. The run ends here.
                    if (!IsRunning)
                        return;

                    if (!CanRun && !Cleaning)
                    {
                        Interrupt(StopCause.Switch, 0);
                        return;
                    }

                    Step();
                    continue;
                }

                var sets = step as SetState;
                if (sets != null)
                {
                    IsWaiting = false;

                    // Set in this step, and what it starts is started in it too, before the run goes on.
                    Literal? given = null;
                    if (sets.Expression != null)
                    {
                        var failure = Stated(sets, out given);
                        if (failure != ExpressionFailure.None)
                        {
                            Meet(SequenceFault.Worked(failure, _memory.Step));
                            return;
                        }
                    }
                    else if (sets.From.Length > 0)
                        given = Copied(sets);

                    _owner.Set(_sequence.System, _instance, sets, given);
                    if (!IsRunning)
                        return;

                    Step();
                    continue;
                }

                var opens = step as If;
                if (opens != null)
                {
                    IsWaiting = false;
                    if (!Branch(opens.Test))
                        return;

                    continue;
                }

                // Reached from the end of the branch before it, so that branch is done, and the run goes on after the
                // whole if.
                if (step is Else)
                {
                    Go(_sequence.EndOf(_memory.Step) + 1);
                    continue;
                }

                if (step is EndIf)
                {
                    Step();
                    continue;
                }

                // Reached from its own steps, which went well: the catch is passed over, to the finally or the end.
                if (step is Catch)
                {
                    var after = _sequence.FinallyAt;
                    if (after < 0)
                        break;

                    Go(after + 1);
                    continue;
                }

                if (step is Finally)
                {
                    Step();
                    continue;
                }

                if (step is Await)
                {
                    // A block gone while it is waited on ends the run here, as one gone when its step is reached. Looked
                    // at as the wait is reached, and from then on at the hold's pace.
                    var gone = Gone();
                    if (gone.Exists)
                    {
                        Meet(gone);
                        return;
                    }

                    if (!Finished())
                    {
                        if (!_memory.Holding)
                        {
                            _memory.HoldSince = _memory.Looked;
                            _memory.HoldExpected = Expected();
                            _memory.Holding = true;
                            _owner.Log?.Holding(this, _memory.Looked, _memory.Step, _memory);
                        }

                        // A block sent the other way by something else ends the run where it stands. Looked for once a
                        // second, since a conflict comes from a press or a trigger.
                        var quit = ConflictsDue() ? Troubled() : SequenceFault.None;
                        if (quit.Exists)
                        {
                            _faults.Quit = quit;
                            _owner.Log?.Faulted(this, _memory.Looked, quit);
                            Fail();
                            return;
                        }

                        IsWaiting = true;
                        return;
                    }

                    _owner.Log?.Held(this, _memory.Looked, _memory.Step, _memory.Holding ? _memory.HoldSince : _memory.Looked);
                    Release();
                    _memory.Started.Clear();
                    _memory.Holding = false;
                    _faults.Hold(SequenceFault.None);
                    IsWaiting = false;
                    Step();
                    continue;
                }

                if (_unreckoned != ExpressionFailure.None)
                {
                    var failure = _unreckoned;
                    _unreckoned = ExpressionFailure.None;
                    Meet(SequenceFault.Worked(failure, _memory.Step));
                    return;
                }

                if (_memory.WaitUntil < 0)
                {
                    // A tick of the game's, so a wait lasts as long as it says however often the runner is woken. Pinned
                    // when the step is first reached, since a run resumed from a save is entered before it knows the tick.
                    _memory.WaitUntil = _memory.Looked + _memory.WaitTicks;
                    _owner.Log?.Waiting(this, _memory.Looked, _memory.Step, _memory.WaitUntil);
                }

                if (_memory.Looked < _memory.WaitUntil)
                {
                    IsWaiting = true;
                    return;
                }

                IsWaiting = false;
                Step();
            }

            _owner.Log?.Finished(this, _memory.Looked);
            Finish();
        }

        void Step()
        {
            Go(_memory.Step + 1);
        }

        void Go(int step)
        {
            _memory.Step = step;
            EnterStep();
        }

        /// <summary>Whether <paramref name="test" /> holds on this installation's states.</summary>
        bool Holds(StateTest test)
        {
            return _owner.States.Holds(_sequence.System, _instance, test);
        }

        /// <summary>
        /// Goes into the first branch of the if at the current step whose test holds, or past the if where none does; false
        /// where a test cannot be read and the run has ended there.
        /// </summary>
        bool Branch(BranchTest test)
        {
            var at = _memory.Step;
            while (true)
            {
                bool holds;
                var compared = test as Comparison;
                if (compared != null)
                {
                    var tested = _workings.Test(at, compared, _bindings);
                    if (tested.Problem != SequenceProblem.None)
                    {
                        Meet(new SequenceFault(tested.Problem, at, BlockTrouble.None, tested.Which));
                        return false;
                    }

                    if (tested.Failure != ExpressionFailure.None)
                    {
                        Meet(SequenceFault.Worked(tested.Failure, at));
                        return false;
                    }

                    if (compared.Quantifier == Quantifier.Average && tested.Reads.Count == 0)
                    {
                        Meet(new SequenceFault(SequenceProblem.NothingToAverage, at));
                        return false;
                    }

                    if ((compared.Quantifier == Quantifier.Min || compared.Quantifier == Quantifier.Max) && tested.Reads.Count == 0)
                    {
                        Meet(new SequenceFault(SequenceProblem.NoValue, at));
                        return false;
                    }

                    var unanswered = Unanswered(tested);
                    if (unanswered != null)
                    {
                        _testUnanswered = unanswered.Entity;
                        Meet(SequenceFault.Worked(unanswered.Gauge.Read().AwaitsAnswer ? ExpressionFailure.AwaitsAnswer : ExpressionFailure.NoAnswer, at));
                        return false;
                    }

                    holds = Holds(tested, compared);
                    _owner.Log?.Tested(this, _memory.Looked, at, tested, holds);
                }
                else if (test is HostTest)
                {
                    holds = ((HostTest)test).Holds;
                }
                else if (test is ExpressionTest)
                {
                    Literal worked;
                    var failure = _workings.Evaluate(((ExpressionTest)test).Condition, _bindings, out worked);
                    if (failure == ExpressionFailure.None && worked.Kind != ValueKind.Flag)
                        failure = ExpressionFailure.Mistyped;

                    if (failure != ExpressionFailure.None)
                    {
                        Meet(SequenceFault.Worked(failure, at));
                        return false;
                    }

                    holds = worked.Flag;
                }
                else
                {
                    holds = Holds((StateTest)test);
                }

                if (holds)
                {
                    Go(at + 1);
                    return true;
                }

                at = _sequence.BranchAfter(at);
                var next = at < _sequence.Steps.Count ? _sequence.Steps[at] as Else : null;
                if (next == null || next.Test == null)
                {
                    Go(at + 1);
                    return true;
                }

                test = next.Test;
            }
        }

        /// <summary>The first block <paramref name="tested" /> reads that has no answer for its value, which fails the test, or null.</summary>
        static Probe Unanswered(CompiledTest tested)
        {
            for (var i = 0; i < tested.Reads.Count; i++)
            {
                var gauge = tested.Reads[i].Gauge;
                if (gauge != null && gauge.Read().Kind == ValueKind.NoAnswer)
                    return tested.Reads[i];
            }

            return null;
        }

        /// <summary>Whether <paramref name="test" /> holds on its blocks as they are now: on one of them, on all, or on their sum, average, lowest or highest.</summary>
        /// <remarks>
        /// Read once, when the run reaches the test; with no block to read, <c>all</c> holds, <c>any</c> does not and the sum
        /// is 0. An average, a lowest and a highest need at least one block read.
        /// </remarks>
        static bool Holds(CompiledTest tested, Comparison test)
        {
            if (Quantifiers.Totals(test.Quantifier))
            {
                var total = 0d;
                var lowest = double.MaxValue;
                var highest = double.MinValue;
                foreach (var read in tested.Reads)
                {
                    var number = read.Number();
                    total += number;
                    lowest = Math.Min(lowest, number);
                    highest = Math.Max(highest, number);
                }

                if (test.Quantifier == Quantifier.Average)
                    total /= tested.Reads.Count;
                else if (test.Quantifier == Quantifier.Min)
                    total = lowest;
                else if (test.Quantifier == Quantifier.Max)
                    total = highest;

                return Relations.Holds(Literal.Of(total), test.Relation, tested.Value);
            }

            var all = test.Quantifier == Quantifier.All;
            foreach (var read in tested.Reads)
            {
                var holds = read.Holds();
                if (holds != all)
                    return holds;
            }

            return all;
        }

        /// <summary>The first block of an act that is switched off, and so cannot do what it is asked; none where all can.</summary>
        SequenceFault Unable(CompiledAct compiled)
        {
            foreach (var acted in compiled.Acts)
            {
                // A block already where the step would take it has nothing to do, switched on or not.
                var until = acted.Action.Until;
                if (until != null && until.Holds(acted.Entity.Block, acted.Seen))
                    continue;

                if (acted.Entity.Refuses(acted.Action))
                    return new SequenceFault(SequenceProblem.Unable, _memory.Step, BlockTrouble.None, acted.Entity.Name);
            }

            return SequenceFault.None;
        }

        /// <summary>The first block still being waited for that is gone, or may have been swapped, or none.</summary>
        /// <remarks>A lookup per step waited on; what the step's blocks come to is worked out once per change.</remarks>
        SequenceFault Gone()
        {
            foreach (var step in _memory.Outstanding)
            {
                if (!((Act)_sequence.Steps[step]).HasAction)
                    continue;

                var compiled = _workings.Compile(step, _bindings);
                if (compiled.Problem != SequenceProblem.None)
                    return new SequenceFault(compiled.Problem, step, BlockTrouble.None, compiled.Which);
            }

            return SequenceFault.None;
        }

        /// <summary>
        /// Ends the run at <paramref name="abort" />, keeping its message as why: as a note or a warning, or as a problem, which
        /// also has what it runs on switched off. A note with no message ends it as a run that finished.
        /// </summary>
        void Aborted(Abort abort)
        {
            _cause = SprocketCancelCause.Aborted;
            var message = abort.MessageIn(_instance);
            if (abort.Expression != null)
            {
                Literal reason;
                var failure = _workings.Evaluate(abort.Expression, _bindings, out reason);
                if (failure != ExpressionFailure.None)
                {
                    Meet(SequenceFault.Worked(failure, _memory.Step));
                    return;
                }

                message = reason.AsText;
            }

            if (abort.Level == AbortLevel.Note && message.Length == 0)
            {
                Stop();
                return;
            }

            var problem = abort.Level == AbortLevel.Problem ? SequenceProblem.AbortedProblem
                : abort.Level == AbortLevel.Warning ? SequenceProblem.AbortedWarning
                : SequenceProblem.Aborted;
            var said = new SequenceFault(problem, _memory.Step, BlockTrouble.None, message);
            if (abort.Level == AbortLevel.Problem)
            {
                Meet(said);
                return;
            }

            // A warning is a failure, and a note an ending.
            _faults.Quit = said;
            if (abort.Level == AbortLevel.Warning)
                Fail();
            else
                Stop();
        }

        /// <summary>Ends the run at a step it cannot do, or takes it on into its catch or finally, keeping why, and has what it runs on switched off.</summary>
        void Meet(SequenceFault fault)
        {
            if (fault.Problem == SequenceProblem.AwaitingAnswer)
            {
                AwaitAnswer();
                return;
            }

            _testUnanswered = null;

            _faults.Met(fault);
            _owner.Log?.Faulted(this, _memory.Looked, fault);
            Fail();
            _owner.Faulted(_sequence, _instance, fault);
        }

        // How long a step that awaits a block's answer waits between looks: twice a second, as a person sees a change.
        const int AnswerLooks = 30;

        // The block a step held for an answer awaits, or null while no step is held for one.
        GridEntity _awaited;

        // The block of a test read the old way that had no answer, for the step held for it to name.
        GridEntity _testUnanswered;

        /// <summary>Holds the run at its step until the block it reads has an answer, looking again every <see cref="AnswerLooks" /> ticks and naming the block.</summary>
        /// <remarks>The step is taken again from the start at each look; the fault is made again only where the block changes.</remarks>
        void AwaitAnswer()
        {
            var by = _testUnanswered ?? _workings.Unanswered;
            _testUnanswered = null;
            if (by != _awaited || _awaited == null)
            {
                _awaited = by;
                _faults.Hold(new SequenceFault(SequenceProblem.AwaitingAnswer, _memory.Step, BlockTrouble.None, by?.Name));
            }

            _memory.WaitUntil = _memory.Looked + AnswerLooks;
            IsWaiting = true;
        }

        /// <summary>Lets go of a step held for a block's answer, as the run moves past it or ends.</summary>
        void AnswerHeard()
        {
            if (_awaited == null)
                return;

            _awaited = null;
            _faults.Hold(SequenceFault.None);
        }

        /// <summary>Whether conflicts are due to be looked for, once every <see cref="Conflicts" /> ticks, and notes that they are.</summary>
        bool ConflictsDue()
        {
            var last = _memory.ConflictsAt;
            if (_memory.Looked - last < Conflicts && _memory.Looked >= last)
                return false;

            _memory.ConflictsAt = _memory.Looked;
            return true;
        }

        /// <summary>How many ticks the slowest of what is being waited on should take, or unknown if any cannot say.</summary>
        int Expected()
        {
            if (_memory.Started.Count > 0)
                return GridEntity.Unestimated;

            var longest = 0;
            foreach (var step in _memory.Outstanding)
            {
                if (!((Act)_sequence.Steps[step]).HasAction)
                    continue;

                var compiled = _workings.Compile(step, _bindings);
                foreach (var acted in compiled.Acts)
                {
                    var expected = acted.Bound?.Expected(acted.Entity.Block) ?? GridEntity.Unestimated;
                    if (expected < 0)
                        return GridEntity.Unestimated;

                    if (expected > longest)
                        longest = expected;
                }
            }

            return longest;
        }

        /// <summary>Whether everything started since the last await has got where it was going, and every sequence started since has finished.</summary>
        bool Finished()
        {
            foreach (var step in _memory.Outstanding)
            {
                if (!Settled(step))
                    return false;
            }

            var system = _sequence.System;
            for (var i = 0; i < _memory.Started.Count && system != null; i++)
            {
                var started = system.FindSequence(_memory.Started[i]);
                var running = started == null ? null : _owner.Get(started, _instance);
                if (running != null && running.IsRunning)
                    return false;
            }

            return true;
        }


        void Execute(int step)
        {
            var act = (Act)_sequence.Steps[step];
            if (!act.HasAction)
                return;

            var compiled = _workings.Compile(step, _bindings);
            Begin(compiled);
            foreach (var acted in compiled.Acts)
            {
                // Done again, so what its blocks said of the last time is no answer for this one.
                acted.Done = false;

                _owner.Forced.Told(acted, this);

                // The member bound decides how it is done: a bare name may be a host's action as well as the game's.
                if (acted.Action.Form != ReachKind.Native)
                {
                    if (acted.Order != null)
                        acted.Order.Give();

                    continue;
                }

                if (acted.Bound != null && acted.Bound.Acts)
                    acted.Bound.Do(acted.Entity.Block, acted.Seen);
                else if (acted.Order != null)
                    acted.Order.Give();

                acted.Entity.Asked();
            }
        }

        /// <summary>Tells each action of <paramref name="compiled" /> that asks for them every block it is done on, once, before it is done on any.</summary>
        /// <remarks>Once as a step starts, never on a tick, and only for an action that asks, such as pistons sharing a speed.</remarks>
        void Begin(CompiledAct compiled)
        {
            var acts = compiled.Acts;
            for (var i = 0; i < acts.Count; i++)
            {
                var bound = acts[i].Bound;
                if (bound == null || !bound.Begins || Earlier(acts, i, bound))
                    continue;

                _begun.Clear();
                for (var j = i; j < acts.Count; j++)
                {
                    if (acts[j].Bound == bound)
                        _begun.Add(acts[j].Entity.Block);
                }

                bound.Begin(_begun);
            }
        }

        // The blocks an action that begins is told as its step starts; lent to it, and filled again for the next.
        readonly List<IMyTerminalBlock> _begun = new List<IMyTerminalBlock>();

        /// <summary>Whether an act before <paramref name="at" /> in <paramref name="acts" /> already shares <paramref name="bound" />.</summary>
        static bool Earlier(List<ActTarget> acts, int at, BoundAction bound)
        {
            for (var i = 0; i < at; i++)
            {
                if (acts[i].Bound == bound)
                    return true;
            }

            return false;
        }

        /// <summary>The first block an act at <paramref name="step" /> was refused by as it was done, with the block's reason; none where every block did it.</summary>
        /// <remarks>Asked once, as the act is done, and only of what is done the moment it is told.</remarks>
        SequenceFault Refused(int step)
        {
            var act = (Act)_sequence.Steps[step];
            if (!act.HasAction || act.Sets)
                return SequenceFault.None;

            var compiled = _workings.Compile(step, _bindings);
            foreach (var acted in compiled.Acts)
            {
                if (acted.Bound == null || acted.Action.Form != ReachKind.Native || acted.Action.Until != null)
                    continue;

                var said = acted.Bound.Trouble(acted.Entity.Block, acted.Seen);
                if (said.Ends)
                    return new SequenceFault(said.Fails ? SequenceProblem.Failed : SequenceProblem.Stuck, step, said, acted.Entity.Name);
            }

            return SequenceFault.None;
        }

        /// <summary>How many times an act has been worked out.</summary>
        public int Compilations => _workings.Compilations;

        /// <summary>How many times an expression of the steps has been worked out.</summary>
        public int Evaluations => _workings.Evaluations;
    }
}
