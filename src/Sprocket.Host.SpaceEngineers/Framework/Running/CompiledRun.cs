using Sprocket.Host.SpaceEngineers.Framework.Game.Blocks;
using Sprocket.Host.SpaceEngineers.Framework.Game.Grids;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Storage.Memory;
using System;
using System.Collections.Generic;

namespace Sprocket.Host.SpaceEngineers.Framework.Running
{
    /// <summary>What each act and test of a run comes to on its blocks, worked out once per change to the program or to what its names point at.</summary>
    public sealed class CompiledRun : IExpressionScope
    {
        readonly Sequence _sequence;
        readonly SystemInstance _instance;
        readonly AutomationRunner _owner;
        readonly RunMemory _memory;
        readonly List<string> _actedOn = new List<string>();
        readonly Action _heard;
        readonly List<IDisposable> _listening = new List<IDisposable>();
        // What each join of text last joined on this installation; a blueprint's expression is shared by all of its installations.
        readonly Dictionary<Expression, JoinedText> _joins = new Dictionary<Expression, JoinedText>();
        // What each reading in an expression of this run reads, until the program or its blocks change.
        readonly Dictionary<BlockReading, HeldReading> _readings = new Dictionary<BlockReading, HeldReading>();
        CompiledAct[] _steps = new CompiledAct[0];
        CompiledTest[] _tests = new CompiledTest[0];
        bool[] _unfinished = new bool[0];
        int _boundAt = -1;
        int _editedAt = -1;

        // How many times what every act comes to has been worked out afresh; the first takes up what the world remembered of each
        // block waited on, and every later one lets it go.
        int _generation;

        /// <summary>
        /// The workings of <paramref name="sequence" /> running for <paramref name="instance" />, owned by <paramref name="owner" />,
        /// remembering what is waited on in <paramref name="memory" />, and telling <paramref name="heard" /> when a block that
        /// announces getting where it was told may have.
        /// </summary>
        public CompiledRun(Sequence sequence, SystemInstance instance, AutomationRunner owner, RunMemory memory, Action heard)
        {
            _sequence = sequence;
            _instance = instance;
            _owner = owner;
            _memory = memory;
            _heard = heard;
        }

        /// <summary>Whether the step at <paramref name="step" /> holds a part not given yet, and so is never carried out.</summary>
        /// <remarks>Asked as a step is reached; worked out again only once the program is edited or its blocks are bound afresh, so asking reads an array.</remarks>
        public bool Unfinished(int step, Bindings bindings)
        {
            Fresh(bindings);
            return _unfinished[step];
        }

        /// <summary>How many times an act has been worked out.</summary>
        public int Compilations { get; private set; }

        /// <summary>
        /// What the act at <paramref name="step" /> comes to, worked out the first time it is asked after anything it rests
        /// on has changed.
        /// </summary>
        /// <remarks>
        /// Asked on the tick every act happens; a tick that repeats a step reads an array. A block whose action takes a value
        /// as some other kind is left out, and the fault says so.
        /// </remarks>
        public CompiledAct Compile(int step, Bindings bindings)
        {
            Fresh(bindings);

            var compiled = _steps[step];
            if (compiled != null)
                return compiled;

            Compilations++;
            var act = (Act)_sequence.Steps[step];
            compiled = new CompiledAct();
            compiled.JustCompiled = true;
            compiled.Problem = Needed(act.Targets, SequenceProblem.MissingTarget, out compiled.Which, bindings);
            var expressions = new List<Expression>();
            act.Worked(expressions);
            ReadsNeeded(expressions, SequenceProblem.MissingTarget, ref compiled.Problem, ref compiled.Which, bindings);
            var given = Reached(act.Arguments, compiled, bindings);

            // What cannot be worked out is not cached: the next time the step is reached works it out afresh.
            if (compiled.Failure != ExpressionFailure.None)
                return compiled;

            var acting = ActedOn(act.Targets, bindings);
            foreach (var name in acting)
            {
                var entity = bindings.Entity(name);
                if (entity == null)
                    continue;

                var action = act.Names(entity.Kind.Actions);
                if (action == null)
                    continue;

                // Each thing a block is held as is acted on once: two screens of one block are two things.
                FacetsHeld(action.Type, act.Targets, name);
                for (var f = 0; f < _facetsHeld.Count; f++)
                {
                    // A block lacking the facet its slot holds is left out, and the fault names it.
                    var facet = _facetsHeld[f];
                    if (action.Type != null && facet > 0 && action.Type.Find(entity.Kind, facet) == null)
                        continue;

                    var shared = Shared(compiled, action, given, facet);
                    if (shared == null)
                        continue;

                    compiled.Acts.Add(new ActTarget
                    {
                        Entity = entity,
                        Action = action,
                        Facet = facet,
                        Arguments = shared.Arguments,
                        Bound = shared.Bound,
                        Order = entity.Prepare(action, shared.Bound, shared.Arguments),
                        Stored = StoredAct(step, compiled.Acts.Count, action.OwnAction != null),
                        Heard = action.ArrivalAnnounced && Listen(entity)
                    });
                }
            }

            _steps[step] = compiled;
            if (_memory.Outstanding.Contains(step))
                Listed(compiled);

            return compiled;
        }

        /// <summary>What the test at <paramref name="step" /> comes to, worked out the first time it is asked after anything it rests on has changed.</summary>
        /// <remarks>A block that has no such member, or cannot compare it as the test does, is left out: the step is at fault, and the fault says so.</remarks>
        public CompiledTest Test(int step, Comparison test, Bindings bindings)
        {
            Fresh(bindings);

            // A test given an expression works it out each time it is reached, and is built again only where it comes to something
            // else, so a test reached again and again allocates only once a value it is given changes.
            var tested = _tests[step];
            var worked = test.Value.IsExpression || Literal.HoldsExpression(test.Arguments);
            if (tested != null && !worked)
                return tested;

            var known = tested == null ? null : Reworked(test, tested, bindings);
            if (tested != null && known == null)
                return tested;

            tested = Tested(test, bindings, worked, known == _rework ? known : null);
            _tests[step] = tested.Failure == ExpressionFailure.None ? tested : null;
            return tested;
        }

        // What the expressions a test is given came to when last reached; lent to building the test again.
        readonly List<Literal> _rework = new List<Literal>();

        /// <summary>
        /// Works out the expressions <paramref name="test" /> is given: null where each came to what <paramref name="tested" /> was
        /// built with; otherwise what they came to, in the order <see cref="CompiledTest.Worked" /> keeps, or an empty list where
        /// one has no value, so the test is built afresh and says why.
        /// </summary>
        List<Literal> Reworked(Comparison test, CompiledTest tested, Bindings bindings)
        {
            _rework.Clear();
            var failure = ExpressionFailure.None;
            if (test.Value.IsExpression)
                _rework.Add(WorkedValue(test.Value, ref failure, bindings));

            var given = test.Arguments;
            for (var i = 0; i < given.Count; i++)
            {
                if (given[i].IsExpression)
                    _rework.Add(WorkedValue(given[i], ref failure, bindings));
            }

            if (failure != ExpressionFailure.None)
                return Failed;

            if (_rework.Count != tested.Worked.Count)
                return _rework;

            for (var i = 0; i < _rework.Count; i++)
            {
                if (!StateMentions.Same(_rework[i], tested.Worked[i]))
                    return _rework;
            }

            return null;
        }

        // Says a test is to be built afresh, working its expressions out again.
        static readonly List<Literal> Failed = new List<Literal>();

        /// <summary>
        /// What <paramref name="test" /> comes to now, with the expressions it holds worked out where <paramref name="worked" /> says it
        /// holds some, or taken from <paramref name="known" />, what they came to just now, where that is given.
        /// </summary>
        CompiledTest Tested(Comparison test, Bindings bindings, bool worked, List<Literal> known)
        {
            var tested = new CompiledTest();
            tested.Problem = Needed(test.Targets, SequenceProblem.MissingGate, out tested.Which, bindings);
            var given = test.Arguments;
            var value = test.Value;
            if (worked)
            {
                var expressions = new List<Expression>();
                if (test.Value.IsExpression)
                    expressions.Add(test.Value.Tree);

                foreach (var argument in given)
                {
                    if (argument.IsExpression)
                        expressions.Add(argument.Tree);
                }

                ReadsNeeded(expressions, SequenceProblem.MissingGate, ref tested.Problem, ref tested.Which, bindings);
                if (tested.Problem == SequenceProblem.None && known != null)
                {
                    var at = 0;
                    if (test.Value.IsExpression)
                        value = known[at++];

                    var list = new List<Literal>(given);
                    for (var i = 0; i < list.Count; i++)
                    {
                        if (list[i].IsExpression)
                            list[i] = known[at++];
                    }

                    given = list;
                }
                else if (tested.Problem == SequenceProblem.None)
                {
                    value = WorkedValue(test.Value, ref tested.Failure, bindings);
                    given = WorkedList(given, ref tested.Failure, bindings);
                }

                if (tested.Failure != ExpressionFailure.None)
                    return tested;

                if (tested.Problem == SequenceProblem.None)
                {
                    if (test.Value.IsExpression)
                        tested.Worked.Add(value);

                    for (var i = 0; i < given.Count; i++)
                    {
                        if (test.Arguments[i].IsExpression)
                            tested.Worked.Add(given[i]);
                    }
                }
            }

            tested.Value = Settled(value, ref tested.Problem, ref tested.Which);
            for (var i = 0; i < given.Count; i++)
                Settled(given[i], ref tested.Problem, ref tested.Which);

            var arguments = SystemInstance.Settled(_instance, given);
            var reading = ActedOn(test.Targets, bindings);
            foreach (var name in reading)
            {
                // A block lacking the facet its slot holds is left out, and the fault names it.
                var entity = bindings.Entity(name);
                var member = entity == null ? null : test.Names(entity.Kind.Actions);
                FacetsHeld(member?.Type, test.Targets, name);
                for (var f = 0; f < _facetsHeld.Count; f++)
                {
                    var facet = _facetsHeld[f];
                    if (facet > 0 && member?.Type != null && member.Type.Find(entity.Kind, facet) == null)
                        continue;

                    var probe = Probe.Of(entity, test.Key, arguments,
                        test.Quantifier, test.Relation, tested.Value, null, _owner.Clock, facet);

                    if (probe != null && !probe.PassedOver)
                        tested.Reads.Add(probe);
                }
            }

            return tested;
        }

        /// <summary>How many times an expression has been worked out.</summary>
        public int Evaluations { get; private set; }

        // The blocks the expression being worked out reads them from.
        Bindings _evaluating;

        /// <summary>The first block read in the expression last worked out that had no answer for what it was asked, or null.</summary>
        public GridEntity Unanswered { get; private set; }

        /// <summary>Works out <paramref name="tree" /> against this installation and the blocks <paramref name="bindings" /> finds, into <paramref name="value" />.</summary>
        /// <remarks>Asked as a step is reached, never on a tick; it allocates where text is joined of sides that changed, or a reading is first read or given other values.</remarks>
        public ExpressionFailure Evaluate(Expression tree, Bindings bindings, out Literal value)
        {
            Fresh(bindings);
            _evaluating = bindings;
            Evaluations++;
            return tree.Evaluate(this, out value);
        }

        /// <summary>
        /// Works out again the expressions the act at <paramref name="step" /> is given, which is <paramref name="compiled" />, as the
        /// step is reached, and has each block take them in place of the last time's; the failure is left in <paramref name="compiled" />.
        /// </summary>
        /// <remarks>
        /// Nothing where it is given none, nothing the first time, which making it did, and nothing where every expression comes
        /// to what the blocks last took: a step reached again and again allocates only once a value it is given changes.
        /// </remarks>
        public void Refresh(int step, CompiledAct compiled, Bindings bindings)
        {
            var act = (Act)_sequence.Steps[step];
            if (compiled.JustCompiled)
            {
                compiled.JustCompiled = false;
                return;
            }

            if (!Literal.HoldsExpression(act.Arguments))
                return;

            compiled.Failure = ExpressionFailure.None;
            if (!Reworked(act.Arguments, compiled, bindings) || compiled.Failure != ExpressionFailure.None)
                return;

            var given = Reached(act.Arguments, compiled, bindings, compiled.Worked);
            if (compiled.Failure != ExpressionFailure.None)
                return;

            foreach (var acted in compiled.Acts)
            {
                var converted = new List<Literal>(given.Count);
                if (!acted.Action.Converts(given, converted))
                {
                    compiled.Failure = ExpressionFailure.Mistyped;
                    return;
                }

                acted.Arguments = converted;
                acted.Bound = acted.Action.OwnAction?.Bind(acted.Action.Type == null ? converted : HostType.Arguments(acted.Facet, converted));
                acted.Order = acted.Entity.Prepare(acted.Action, acted.Bound, acted.Arguments);
            }
        }

        /// <summary>
        /// Works out each expression <paramref name="given" /> holds into what <paramref name="compiled" /> last saw them come to,
        /// and says whether any came to something else; true, and nothing kept, where one has no value, its failure left in
        /// <paramref name="compiled" />.
        /// </summary>
        bool Reworked(IList<Literal> given, CompiledAct compiled, Bindings bindings)
        {
            var worked = compiled.Worked;
            var changed = false;
            var at = 0;
            for (var i = 0; i < given.Count; i++)
            {
                if (!given[i].IsExpression)
                    continue;

                var value = WorkedValue(given[i], ref compiled.Failure, bindings);
                if (at == worked.Count)
                {
                    worked.Add(value);
                    changed = true;
                }
                else if (!StateMentions.Same(worked[at], value))
                {
                    worked[at] = value;
                    changed = true;
                }

                at++;
            }

            if (compiled.Failure == ExpressionFailure.None)
                return changed;

            worked.Clear();
            return true;
        }

        /// <summary>
        /// The first block the expressions <paramref name="expressions" /> read that is missing, as <paramref name="lost" /> where gone, into
        /// <paramref name="problem" /> and <paramref name="which" /> where they say nothing yet.
        /// </summary>
        void ReadsNeeded(List<Expression> expressions, SequenceProblem lost, ref SequenceProblem problem, ref string which, Bindings bindings)
        {
            var lists = new List<IList<string>>();
            foreach (var expression in expressions)
                expression.NameLists(lists);

            foreach (var names in lists)
            {
                if (problem != SequenceProblem.None)
                    return;

                string at;
                var found = Needed(names, lost, out at, bindings);
                if (found != SequenceProblem.None)
                {
                    problem = found;
                    which = at;
                }
            }
        }

        /// <summary><paramref name="given" /> with each expression worked out into the value it comes to, a length of time as its ticks, as a member takes one; where one has no value, <paramref name="failure" /> says why where it says nothing yet.</summary>
        IList<Literal> WorkedList(IList<Literal> given, ref ExpressionFailure failure, Bindings bindings)
        {
            var worked = new List<Literal>(given);
            for (var i = 0; i < worked.Count; i++)
            {
                if (worked[i].IsExpression)
                    worked[i] = WorkedValue(worked[i], ref failure, bindings);
            }

            return worked;
        }

        /// <summary>Whether a value the act at <paramref name="step" /> is given still has no answer from a block whose reading waits for one.</summary>
        /// <remarks>Asked of a step held for an answer before it is built again, so a look that finds none builds nothing.</remarks>
        public bool AwaitsAnswer(int step, Bindings bindings)
        {
            var given = ((Act)_sequence.Steps[step]).Arguments;
            for (var i = 0; i < given.Count; i++)
            {
                Literal value;
                if (given[i].IsExpression && Evaluate(given[i].Tree, bindings, out value) == ExpressionFailure.AwaitsAnswer)
                    return true;
            }

            return false;
        }

        /// <summary>The value <paramref name="expression" /> comes to, a length of time as its ticks; where it has none, <paramref name="failure" /> says why where it says nothing yet.</summary>
        Literal WorkedValue(Literal expression, ref ExpressionFailure failure, Bindings bindings)
        {
            if (!expression.IsExpression)
                return expression;

            Literal value;
            var why = Evaluate(expression.Tree, bindings, out value);
            if (why != ExpressionFailure.None)
            {
                if (failure == ExpressionFailure.None)
                    failure = why;

                return Literal.Of(0L);
            }

            return value.Kind == ValueKind.Duration ? Literal.Of(value.Length.Ticks) : value;
        }

        readonly Stack<List<Literal>> _lent = new Stack<List<Literal>>();

        /// <inheritdoc />
        List<Literal> IExpressionScope.Borrow()
        {
            return _lent.Count > 0 ? _lent.Pop() : new List<Literal>();
        }

        /// <inheritdoc />
        void IExpressionScope.Return(List<Literal> list)
        {
            list.Clear();
            _lent.Push(list);
        }

        /// <inheritdoc />
        JoinedText IExpressionScope.Joining(Expression join)
        {
            JoinedText joined;
            if (!_joins.TryGetValue(join, out joined))
            {
                joined = new JoinedText();
                _joins.Add(join, joined);
            }

            return joined;
        }

        /// <inheritdoc />
        bool IExpressionScope.Setting(string name, out Literal value)
        {
            value = default(Literal);
            return _instance != null && _instance.Gives(name, out value);
        }

        /// <inheritdoc />
        bool IExpressionScope.State(string name, out Literal value)
        {
            value = default(Literal);
            var system = _sequence.System;
            var state = system?.FindState(name);
            if (state == null)
                return false;

            value = _owner.States.Read(system, _instance, state);
            return true;
        }

        /// <inheritdoc />
        void IExpressionScope.Read(BlockReading reading, IList<Literal> arguments, List<Literal> into)
        {
            HeldReading held;
            if (!_readings.TryGetValue(reading, out held) || !held.Takes(_instance, arguments))
            {
                held = Held(reading, arguments);
                _readings[reading] = held;
            }

            for (var i = 0; i < held.Probes.Count; i++)
            {
                var read = held.Probes[i].Current();
                into.Add(read);
                if (Unanswered == null && read.Kind == ValueKind.NoAnswer)
                    Unanswered = held.Probes[i].Entity;
            }
        }

        /// <summary>The blocks <paramref name="reading" /> reads in the expression being worked out, given <paramref name="arguments" />.</summary>
        HeldReading Held(BlockReading reading, IList<Literal> arguments)
        {
            var held = new HeldReading(SystemInstance.Settled(_instance, arguments));
            var bindings = _evaluating;
            foreach (var name in ActedOn(reading.Targets, bindings))
            {
                var entity = bindings.Entity(name);
                var member = entity == null ? null : Probe.Value(entity.Kind, reading.Key);
                FacetsHeld(member?.Type, reading.Targets, name);
                for (var f = 0; f < _facetsHeld.Count; f++)
                {
                    // A block lacking the facet its slot holds is left out.
                    var facet = _facetsHeld[f];
                    if (facet > 0 && member?.Type != null && member.Type.Find(entity.Kind, facet) == null)
                        continue;

                    var probe = Probe.Reading(entity, reading.Key, held.Given, _owner.Clock, facet);
                    if (probe != null && !probe.PassedOver)
                        held.Probes.Add(probe);
                }
            }

            return held;
        }

        /// <summary>Forgets what every act and test came to, where the program or what its names point at has changed since.</summary>
        void Fresh(Bindings bindings)
        {
            Unanswered = null;
            var bound = bindings.Revision;
            var edited = _owner.Program.Edits;
            if (bound == _boundAt && edited == _editedAt)
                return;

            Deafen();
            var count = _sequence.Steps.Count;
            _steps = new CompiledAct[count];
            _tests = new CompiledTest[count];
            _unfinished = new bool[count];
            _readings.Clear();
            for (var i = 0; i < count; i++)
                _unfinished[i] = MissingParts.In(_sequence.Steps[i]);

            _boundAt = bound;
            _editedAt = edited;

            // Worked out again after something changed: the blocks may be other blocks, so nothing remembered of them stands.
            _generation++;
            if (_generation > 1)
                _memory.Acts.Clear();
        }

        /// <summary>
        /// The first block a step needs and cannot have, by its reference: a slot left empty, a block gone, or one possibly
        /// swapped for another; with why, where a block gone is <paramref name="lost" />.
        /// </summary>
        /// <remarks>A slot that may be left empty is skipped, and so is a block gone from one.</remarks>
        SequenceProblem Needed(IList<string> targets, SequenceProblem lost, out string which, Bindings bindings)
        {
            which = null;
            var system = _sequence.System;
            for (var s = 0; s < targets.Count; s++)
            {
                var slot = targets[s];
                var part = system?.FindPart(slot);
                var filled = _instance?.FilledWith(slot);
                if (part != null && _instance != null && (filled == null || filled.Count == 0))
                {
                    if (part.Optional)
                        continue;

                    which = slot;
                    return SequenceProblem.EmptySlot;
                }

                var count = filled?.Count ?? 1;
                for (var n = 0; n < count; n++)
                {
                    var name = filled == null ? slot : filled[n];
                    var points = bindings.State(name);
                    if (points == RefState.Bound || (points == RefState.Lost && part != null && part.Optional))
                        continue;

                    which = name;
                    return points == RefState.Lost ? lost : SequenceProblem.Adrift;
                }
            }

            return SequenceProblem.None;
        }

        /// <summary>
        /// The values as <paramref name="action" /> takes them, and what the action makes of them, or null where it cannot
        /// take them.
        /// </summary>
        /// <remarks>
        /// Shared between the blocks of one act that do the same thing, and for a member of a type the host provides, only
        /// as far as they share a facet.
        /// </remarks>
        static ActTarget Shared(CompiledAct compiled, EntityAction action, IList<Literal> given, int facet)
        {
            foreach (var acted in compiled.Acts)
            {
                if (acted.Action == action && acted.Facet == facet)
                    return acted;
            }

            var converted = new List<Literal>(given.Count);
            if (!action.Converts(given, converted))
                return null;

            return new ActTarget
            {
                Arguments = converted,
                Bound = action.OwnAction?.Bind(action.Type == null ? converted : HostType.Arguments(facet, converted))
            };
        }

        /// <summary>Fills what the facets held are for the member of <paramref name="type" /> on <paramref name="block" /> in <paramref name="targets" />: one 0 where it is the block itself that is held.</summary>
        void FacetsHeld(HostType type, IList<string> targets, string block)
        {
            _facetsHeld.Clear();
            if (type != null)
                _instance?.FacetsOf(targets, block, _facetsHeld);

            if (_facetsHeld.Count == 0)
                _facetsHeld.Add(0);
        }

        /// <summary>
        /// <paramref name="given" /> with each list of slots holding what those slots hold now, and any slot a step needs and cannot have said on
        /// <paramref name="compiled" />, where it has no problem already; each expression as it comes to now, or as
        /// <paramref name="worked" /> says it came to, in order, where it is given.
        /// </summary>
        IList<Literal> Reached(IList<Literal> given, CompiledAct compiled, Bindings bindings, IList<Literal> worked = null)
        {
            List<Literal> reached = null;
            var expressions = 0;
            for (var i = 0; i < given.Count; i++)
            {
                if (given[i].IsSetting)
                {
                    if (reached == null)
                        reached = new List<Literal>(given);

                    reached[i] = Settled(given[i], ref compiled.Problem, ref compiled.Which);
                    continue;
                }

                if (given[i].IsExpression)
                {
                    if (reached == null)
                        reached = new List<Literal>(given);

                    reached[i] = worked != null ? worked[expressions++] : WorkedValue(given[i], ref compiled.Failure, bindings);
                    continue;
                }

                if (given[i].Kind != ValueKind.Slots)
                    continue;

                if (reached == null)
                    reached = new List<Literal>(given);

                if (compiled.Problem == SequenceProblem.None)
                    compiled.Problem = Needed(given[i].Names, SequenceProblem.MissingTarget, out compiled.Which, bindings);

                reached[i] = Literal.Reaching(given[i].Names, Things(given[i].Names, bindings));
            }

            return reached ?? given;
        }

        /// <summary>
        /// <paramref name="value" /> as this installation has it, a setting given its value; where it gives that setting none,
        /// the setting as it is, and why said in <paramref name="problem" /> and <paramref name="which" /> where they say nothing yet.
        /// </summary>
        Literal Settled(Literal value, ref SequenceProblem problem, ref string which)
        {
            Literal settled;
            if (SystemInstance.Settled(_instance, value, out settled) || problem != SequenceProblem.None)
                return settled;

            problem = SequenceSummary.Unanswered(_instance, value.Text);
            which = value.Text;
            return settled;
        }

        /// <summary>Everything the slots <paramref name="slots" /> hold, each thing once, in the order they hold them.</summary>
        List<HeldThing> Things(IList<string> slots, Bindings bindings)
        {
            var things = new List<HeldThing>();
            var names = new List<string>();
            if (_instance == null)
                names.AddRange(slots);
            else
                _instance.Resolve(slots, names);

            bindings.Distinct(names);
            var facets = new List<int>();
            foreach (var name in names)
            {
                var entity = bindings.Entity(name);
                if (entity == null)
                    continue;

                _instance?.FacetsOf(slots, name, facets);
                if (facets.Count == 0)
                    things.Add(new HeldThing { Block = entity.Block });

                foreach (var facet in facets)
                    things.Add(new HeldThing { Block = entity.Block, Facet = facet });

                facets.Clear();
            }

            return things;
        }

        /// <summary>Listens to <paramref name="entity" />, which announces getting where it was told, and answers whether it can.</summary>
        bool Listen(GridEntity entity)
        {
            var listening = entity.Listen(_heard);
            if (listening == null)
                return false;

            _listening.Add(listening);
            return true;
        }

        /// <summary>Stops listening to every block what is worked out listens to.</summary>
        public void Deafen()
        {
            foreach (var listening in _listening)
                listening.Dispose();

            _listening.Clear();
        }

        /// <summary>Has every block of the acts waited on forget what it said it was done with, reading only what is worked out already.</summary>
        public void Forget()
        {
            foreach (var step in _memory.Outstanding)
            {
                var compiled = step < _steps.Length ? _steps[step] : null;
                for (var t = 0; compiled != null && t < compiled.Acts.Count; t++)
                    compiled.Acts[t].Done = false;
            }
        }

        readonly List<int> _facetsHeld = new List<int>();

        List<string> ActedOn(IList<string> slots, Bindings bindings)
        {
            _actedOn.Clear();
            if (_instance == null)
            {
                for (var i = 0; i < slots.Count; i++)
                    _actedOn.Add(slots[i]);
            }
            else
            {
                _instance.Resolve(slots, _actedOn);
            }
            bindings.Distinct(_actedOn);
            return _actedOn;
        }

        /// <summary>Keeps what is remembered of each block of <paramref name="compiled" /> in what the world saves, where it is not kept already.</summary>
        public void Listed(CompiledAct compiled)
        {
            foreach (var acted in compiled.Acts)
            {
                if (!_memory.Acts.Contains(acted.Stored))
                    _memory.Acts.Add(acted.Stored);
            }
        }

        /// <summary>
        /// What is remembered of the block at <paramref name="index" /> of the act at <paramref name="step" />: what the world stored
        /// where this is the first working out since a load, and a fresh one otherwise, remembering what the block does where
        /// <paramref name="remembers" /> says.
        /// </summary>
        ActMemory StoredAct(int step, int index, bool remembers)
        {
            for (var i = 0; _generation == 1 && i < _memory.Acts.Count; i++)
            {
                var kept = _memory.Acts[i];
                if (kept.Step != step || kept.Index != index)
                    continue;

                if (kept.Seen != null)
                    kept.Seen.Clock = _owner.Clock;

                return kept;
            }

            return new ActMemory { Step = step, Index = index, Seen = remembers ? new ReaderMemory { Clock = _owner.Clock } : null };
        }
    }
}
