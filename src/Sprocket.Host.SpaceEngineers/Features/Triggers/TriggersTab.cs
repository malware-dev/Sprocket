using Sprocket.Host.SpaceEngineers.Features.Expressions;
using Sprocket.Host.SpaceEngineers.Features.Selector;
using Sprocket.Host.SpaceEngineers.Features.States;
using Sprocket.Host.SpaceEngineers.Features.Triggers.Edits;
using Sprocket.Host.SpaceEngineers.Framework.Editing;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Arranging;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Shell;
using System;
using System.Collections.Generic;
using Lumel;
using Lumel.Input;
using Lumel.Layout;

namespace Sprocket.Host.SpaceEngineers.Features.Triggers
{
    /// <summary>
    /// The work of a logic system's Triggers tab: a line for each trigger, worded as it reads, each part pressed to change what
    /// starts it or what it does, and the panel its rate is given in.
    /// </summary>
    public sealed class TriggersTab
    {
        readonly SprocketEditor _editor;
        readonly AutomationSystem _system;
        readonly KeyedChildren<object, Element> _rows;
        readonly List<object> _keys = new List<object>();
        readonly CategoryWork _categories;
        readonly Func<CommandKind, Action, ICommand> _changes;
        readonly Func<string> _locked;

        DurationQuestion _rate;
        PartQuestion _values;
        Action _next;

        /// <summary>
        /// The Triggers tab of <paramref name="system" />, its lines and their categories in <paramref name="list" />, its changes
        /// made through commands <paramref name="changes" /> makes, and <paramref name="locked" /> saying why nothing can be changed
        /// where it cannot.
        /// </summary>
        public TriggersTab(SprocketEditor editor, AutomationSystem system, CategoryList list, Func<CommandKind, Action, ICommand> changes, Func<string> locked)
        {
            _editor = editor;
            _system = system;
            _changes = changes;
            _locked = locked;
            _rows = new KeyedChildren<object, Element>(list.Children, Made);
            _categories = new CategoryWork(editor,
                new Arranger(editor, system, owner => owner.TriggerList, ChangeKind.MoveTrigger, ChangeKind.MoveTriggerCategory), changes, false);
            list.FnAllowedDropIndexes = index => Arranger.Landings(_keys, index);
            list.FnCanIndent = (from, to) => Arranger.Nests(_keys, from, to);
            list.FnIsIndented = index => Arranger.StandsIn(_keys, index);
            list.Reordered += moved =>
            {
                var move = changes(CommandKind.MoveTrigger, () => _categories.Arranger.Move(_keys, moved.From, moved.To, moved.IsIndented));
                if (move != null)
                    move.Execute();
            };
        }

        /// <summary>The row <paramref name="key" /> is shown as: a trigger's line, a category's heading or its end.</summary>
        static Element Made(object key)
        {
            if (key is Trigger)
                return new TriggerRow();

            return key is CategoryEnd ? (Element)new CategoryEndRow() : new CategoryRow();
        }

        /// <summary>Adds an empty category under every trigger, whose name opens for typing once its row stands.</summary>
        public void AddCategory()
        {
            _categories.Add();
        }

        /// <summary>The line of <paramref name="trigger" />.</summary>
        public TriggerRow Row(Trigger trigger) => _rows[trigger] as TriggerRow;

        /// <summary>
        /// Shows a line for each trigger, in order under their categories, worded as each reads in <paramref name="texts" />; moved,
        /// and the categories changed, where <paramref name="editable" />, and why not in <paramref name="locked" /> otherwise.
        /// </summary>
        /// <remarks>Walks each trigger's blocks for their names, so it runs only when the page is built.</remarks>
        public void Arrange(Texts texts, bool editable, string locked)
        {
            CategoryList.Listed(_system.TriggerList, _keys, true, editable);
            _rows.Show(_keys);
            for (var i = 0; i < _keys.Count; i++)
            {
                var trigger = _keys[i] as Trigger;
                if (trigger != null)
                {
                    var row = (TriggerRow)_rows[trigger];
                    row.Arranged = true;
                    row.Indented = trigger.Category.Length > 0;
                    row.Grips(editable, editable ? texts.Codex.TriggerDrag : locked);
                    Word(row, trigger);
                    Readable(row.Starts);
                    Readable(row.Does);
                    continue;
                }

                var heading = _keys[i] as CategoryHeading;
                if (heading != null)
                {
                    _categories.Heading(texts, (CategoryRow)_rows[heading], heading, Arranger.Carries(_keys, i), editable, locked,
                        texts.Codex.CategoryDragTriggers, texts.Codex.CategoryRemoveTriggers);
                    continue;
                }

                var end = _keys[i] as CategoryEnd;
                if (end != null)
                    End(texts, (CategoryEndRow)_rows[end], end, i);
            }
        }

        /// <summary>
        /// The ways a new trigger can start, in <paramref name="texts" />, each placed by <paramref name="placed" /> once made, or
        /// put under every other where it is null.
        /// </summary>
        public AddOption Adds(Texts texts, Func<Trigger, Arrangement> placed)
        {
            return new AddOption(texts.SystemTrigger, null, new[]
            {
                new AddOption(SentenceText.WhenWord, texts.Codex.SystemWhenAbout,
                    SourceSwitch.Options(texts, true, false, from => _changes(CommandKind.StartWhen, () => _editor.Starts.StartSequence(_system, new WhenTrigger(""), placed, from)), true)),
                new AddOption(SentenceText.EveryWord, texts.Codex.SystemEveryAbout,
                    _changes(CommandKind.StartEvery, () => _editor.Starts.StartSequence(_system, new EveryTrigger(_editor.NewDuration), placed)))
            });
        }

        /// <summary>Shows the end <paramref name="end" /> of a category, at <paramref name="at" /> of the rows, as the way to add a trigger into the category.</summary>
        void End(Texts texts, CategoryEndRow row, CategoryEnd end, int at)
        {
            row.Category = end.Name;
            row.Adds.Show(Adds(texts, made => _categories.Arranger.Placed(_keys, at, made)));
        }

        /// <summary>The panel the duration a state is set to or compared with is being given in, or null while none is open.</summary>
        public DurationPanel StateDuration => (_values as DurationQuestion)?.IsOpen == true ? ((DurationQuestion)_values).Panel : null;

        /// <summary>The panel a timer's rate is being given in, or null while none is open.</summary>
        public DurationPanel Rate => _rate != null && _rate.IsOpen ? _rate.Panel : null;

        /// <summary>The panel the values a trigger starts on are being given in, or null while none is open.</summary>
        public ValuesQuestion Giving => _values != null && _values.IsOpen ? _values as ValuesQuestion : null;

        /// <summary>Keeps the rate's panel under the part it was opened from.</summary>
        /// <remarks>Called every tick.</remarks>
        public void Hang()
        {
            // Asked here, once the page is built again after the edit that set it, so it hangs under the row as it now is.
            var next = _next;
            _next = null;
            next?.Invoke();

            if (_rate != null)
                _rate.Hang();

            if (_values != null)
                _values.Hang();
        }

        // Has each part of slots given an expression show it as it reads.
        void Readable(List<SentenceSlot> slots)
        {
            foreach (var slot in slots)
                (slot as ArgumentsSlot)?.ShowExpressions(Shown, Pieces);
        }

        // How expression reads where it stands in a trigger, or null where there is none.
        string Shown(Expression expression) => expression == null ? null : ExpressionShown.Of(_editor, _system, expression);

        IList<Mention> Pieces(Expression expression) => expression == null ? null : ExpressionShown.Pieces(_editor, _system, expression);

        /// <summary>Opens the panel the rate of <paramref name="every" /> is given in, which changes it as it closes.</summary>
        void OpenRate(EveryTrigger every)
        {
            if (_rate != null)
                _rate.Finish(false);

            // A rate that is an expression is changed on the page the expression is built on, which has its words; one that a
            // setting or a state alone gives offers the others.
            if (every.IntervalExpression != null && !(every.IntervalExpression is StateOperand))
            {
                BuildRate(every);
                return;
            }

            var now = SettingSources.Given(every.IntervalSetting, every.IntervalExpression);
            if (SettingSources.Choose(_editor, _system, "duration", now, Literal.Of(every.Interval), () => RateChip(every), built => Rated(every, built), made => _values = made))
                return;

            Pace(every);
        }

        /// <summary>Asks under the rate's chip of <paramref name="every" /> where its rate comes from, the source it has now marked.</summary>
        void RateSources(EveryTrigger every)
        {
            if (_rate != null)
                _rate.Finish(false);

            var state = (every.IntervalExpression as StateOperand)?.Name ?? "";
            var setting = every.IntervalSetting ?? "";
            Func<Element> chip = () => RateChip(every);
            if (_values != null)
                _values.Finish(true);

            SettingSources.Offer(_editor, _system, type => type == "duration", setting,
                (chose, said) =>
                {
                    if (chose.Length == 0)
                        Pace(every);
                    else if (chose != setting)
                        Rated(every, Literal.Setting(chose));
                },
                () => _values = SettingSources.New(_editor, _system, "duration", Literal.Of(every.Interval), chip, made => Rated(every, Literal.Setting(made)), delegate { }),
                () => BuildRate(every), every.IntervalExpression != null,
                SettingSources.Holding(_system, "duration"), state, name => Rated(every, StateValueQuestion.Of(name)),
                () => _values = SettingSources.NewState(_editor, _system, "duration", Literal.Of(every.Interval), chip, name => Rated(every, StateValueQuestion.Of(name)), delegate { }));
        }

        /// <summary>
        /// Opens the panel a rate of its own for <paramref name="every" /> is given in, which changes it as it closes, opening on the
        /// starting value of the state it comes from where it comes from one.
        /// </summary>
        void Pace(EveryTrigger every)
        {
            _rate = new DurationQuestion(_editor, _system, DurationQuestion.Starting(_system, every.IntervalSetting, StateOperand.Starting(_system, every.IntervalExpression, every.Interval)), null, true, () => RateChip(every),
                (interval, setting, cancelled) =>
                {
                    if (cancelled || setting.Length == 0 && !interval.HasValue || _system.IndexOfTrigger(every) < 0)
                        return;

                    var now = setting.Length > 0 || !interval.HasValue ? every.Interval : interval.Value;
                    if (now != every.Interval || setting != every.IntervalSetting || every.IntervalExpression != null)
                        _editor.Do(_system, new SetCadence(every, every.Interval, every.IntervalSetting, now, setting, every.IntervalExpression));
                },
                () =>
                {
                    _rate.Finish(false);
                    BuildRate(every);
                },
                state =>
                {
                    _rate.Finish(false);
                    Rated(every, StateValueQuestion.Of(state));
                });
            _rate.Hang();
        }

        /// <summary>Opens the page the rate of <paramref name="every" /> is built on as an expression, which changes it as one edit when done.</summary>
        void BuildRate(EveryTrigger every)
        {
            var start = every.IntervalExpression != null ? Literal.Worked(every.IntervalExpression)
                : every.IntervalSetting.Length > 0 ? Literal.Setting(every.IntervalSetting)
                : Literal.Of(every.Interval);
            _editor.Push(new ExpressionPage(_editor, _system, "duration", "", start, built => Rated(every, built)));
        }

        /// <summary>Has <paramref name="every" /> fire as often as <paramref name="built" /> says, as one edit: an expression, a setting or a duration of its own.</summary>
        void Rated(EveryTrigger every, Literal built)
        {
            if (_system.IndexOfTrigger(every) < 0)
                return;

            var edit = built.IsExpression ? new SetCadence(every, every.Interval, every.IntervalSetting, every.Interval, "", every.IntervalExpression, built.Tree)
                : built.IsSetting ? new SetCadence(every, every.Interval, every.IntervalSetting, every.Interval, built.Text, every.IntervalExpression)
                : new SetCadence(every, every.Interval, every.IntervalSetting, built.Duration, "", every.IntervalExpression);
            _editor.Do(_system, edit);
        }

        /// <summary>The chip of <paramref name="every" />'s rate, or null where its row does not show one.</summary>
        Element RateChip(EveryTrigger every)
        {
            var row = Row(every);
            if (row == null)
                return null;

            foreach (var start in row.Starts)
            {
                if (start is DurationSlot)
                    return row.ChipOf(start);
            }

            return null;
        }

        /// <summary>Words <paramref name="row" /> as <paramref name="trigger" /> reads, each part pressed to change it while the system may be changed.</summary>
        void Word(TriggerRow row, Trigger trigger)
        {
            row.Kind = Kind(trigger);
            row.Starts.Clear();
            row.Does.Clear();

            var moment = trigger as MomentTrigger;
            var watching = moment as WhenTrigger;
            if (watching != null && Vocabulary.Compares(watching, _editor.SlotBlocks.Events(_system, watching.Sources)))
            {
                Compared(row, watching);
            }
            else if (moment != null)
            {
                var all = watching != null && watching.Quantifier != Quantifier.Any;
                var blocks = _editor.Blocks(_system, moment.Sources);
                var slotted = _system.IsBlueprint;
                if (watching != null && slotted)
                    row.Starts.Add(Reading(watching, TestShape.Of(watching.Quantifier, false, true, true), false));

                row.Starts.Add(new EntitiesSlot(blocks, moment.Sources, all, MarkText.OfSlots(_system, moment.Sources), Starts(trigger, OpeningColumn.Blocks))
                {
                    Sources = Starts(trigger, OpeningColumn.Sources),
                    SourcesAsk = SourceQuestion.Blocks
                });
                row.Starts.Add(new EventSlot(Happening(moment), Starts(trigger, OpeningColumn.What), all && (slotted || blocks.Count > 1)));
            }

            var every = trigger as EveryTrigger;
            if (every != null)
                row.Starts.Add(new DurationSlot(every.Interval, every.IntervalSetting, Shown(every.IntervalExpression), Pieces(every.IntervalExpression), _changes(CommandKind.OpenTrigger, () => OpenRate(every)))
                {
                    Sources = _changes(CommandKind.OpenTrigger, () => RateSources(every))
                });

            var watch = trigger as StateTrigger;
            if (watch != null)
                Watched(row, watch, watch.Test);

            // A condition that is an expression reads as it does, and opens its builder; a state compared with a value not given
            // yet reads as a when on the state, its value to be given.
            var expressed = trigger as ExpressionTrigger;
            var unfinished = expressed == null ? null : ConditionShapes.Unfinished(_system, expressed.Condition);
            if (unfinished != null)
                Watched(row, expressed, unfinished);
            else if (expressed != null)
                row.Starts.Add(ArgumentsSlot.Testing(Shown(expressed.Condition), Starts(trigger, OpeningColumn.What), expressed.Condition, Starts(trigger, OpeningColumn.Sources)));

            Doing(row, trigger);

            row.Deletes = _changes(CommandKind.DeleteTrigger, () => _editor.Starts.Forget(_system, trigger));
            row.Copies = _changes(CommandKind.DuplicateTrigger, () => _editor.Starts.CopyTrigger(_system, trigger));
            row.Locked = _locked();
        }

        /// <summary>The kind of line <paramref name="trigger" /> is worded as.</summary>
        static TriggerKind Kind(Trigger trigger)
        {
            if (trigger is EveryTrigger)
                return TriggerKind.Every;

            return trigger is WhenTrigger || trigger is StateTrigger || trigger is ExpressionTrigger ? TriggerKind.When : TriggerKind.Signal;
        }

        /// <summary>
        /// Gives <paramref name="row" /> the parts of a when on one of the system's states: the state, how it compares, and with
        /// what, as <paramref name="test" /> says, each changing <paramref name="current" />, the trigger the row is of.
        /// </summary>
        void Watched(TriggerRow row, Trigger current, StateTest test)
        {
            var opens = _changes(CommandKind.OpenTrigger, () => Restate(current, test));
            row.Starts.Add(new SystemStateSlot(test.State, opens) { Sources = Starts(current, OpeningColumn.Sources), SourcesAsk = SourceQuestion.Condition });
            row.Starts.Add(new ArgumentsSlot(new[] { ComparisonQuestion.Of(test.Relation) }, ComparisonQuestion.StateFields(_system.FindState(test.State)?.IsOrdered == true),
                _changes(CommandKind.OpenTrigger, () => RelateWatch(current, test)), ArgumentRole.Compared));
            row.Starts.Add(StateValueQuestion.Part(_system, test.State, test.Value, test.Other,
                _changes(CommandKind.OpenTrigger, () => CompareWatch(current, test, () => Chip(current, ArgumentRole.Checked), false)),
                _changes(CommandKind.OpenTrigger, () => CompareWatch(current, test, () => Chip(current, ArgumentRole.Checked), true)), ArgumentRole.Checked));
        }

        /// <summary>
        /// Has <paramref name="current" /> start on <paramref name="now" />, as one edit: a when on a state has its test changed,
        /// and any other trigger is replaced by the one <paramref name="now" /> is shaped as, running what it ran.
        /// </summary>
        void Rewatch(Trigger current, StateTest now)
        {
            var watch = current as StateTrigger;
            if (watch != null)
                _editor.Starts.Rewatch(_system, watch, now);
            else
                _editor.Do(_system, new ChangeTrigger(current, ConditionShapes.TriggerOf(_system, now)));
        }

        /// <summary>
        /// Offers the logic system's states in a menu under what was pressed, the one <paramref name="test" /> of
        /// <paramref name="current" /> watches marked, and a new state last. Another state of the same type is watched for the
        /// same value; one of another type for a value missing, whose panel or menu opens at once. A new state is made on the
        /// selector of what starts the trigger.
        /// </summary>
        void Restate(Trigger current, StateTest test)
        {
            var held = _system.FindState(test.State);
            _editor.AskHere("");
            foreach (var state in _system.States)
            {
                var chosen = state;
                _editor.AnswerName(chosen.Name, Symbols.State, delegate
                {
                    if (chosen.Name == test.State || _system.IndexOfTrigger(current) < 0)
                        return;

                    if (held != null && (chosen.Type ?? "") == (held.Type ?? ""))
                    {
                        var now = test.Copy();
                        now.State = chosen.Name;
                        Rewatch(current, now);
                        return;
                    }

                    var missing = ConditionShapes.Missing(test, chosen);
                    var cleared = ConditionShapes.TriggerOf(_system, new ExpressionTrigger(missing));
                    _editor.Do(_system, new ChangeTrigger(current, cleared));
                    var shape = new StateTest { State = chosen.Name, Relation = missing.Relation, Value = Literal.Worked(new MissingOperand()) };
                    _next = () => CompareWatch(cleared, shape, () => Chip(cleared, ArgumentRole.Checked), false);
                }, chosen.Name == test.State);
            }

            if (_system.States.Count > 0)
                _editor.AnswerRule();

            _editor.Answer(_editor.Texts.PickNewState, () => _editor.Starts.ChangeTrigger(_system, current, OpeningColumn.Blocks, true));
        }

        /// <summary>
        /// Offers the values the state <paramref name="test" /> of <paramref name="current" /> watches can hold in a menu under the
        /// part pressed, and has the trigger start on the one chosen, the value of another state as that state's name; where
        /// <paramref name="sourcing" />, asks instead where the value comes from.
        /// </summary>
        void CompareWatch(Trigger current, StateTest test, Func<Element> part, bool sourcing)
        {
            Action<Literal> chosen = value =>
            {
                var now = test.Copy();
                var other = SettingSources.Taken(value);
                now.Value = other.Length == 0 ? value : default(Literal);
                now.Other = other;
                Rewatch(current, now);
            };
            Action picks = () => _editor.Starts.ChangeTrigger(_system, current, OpeningColumn.Blocks);
            if (sourcing)
                StateValueQuestion.Sources(_editor, _system, test.State, test.Value, test.Other, part, chosen, picks, Asking);
            else
                StateValueQuestion.Offer(_editor, _system, test.State, test.Value, test.Other, part, chosen, picks, Asking);
        }

        /// <summary>Holds <paramref name="question" />, a panel just opened on a value, in place of any other, to hang until it closes.</summary>
        void Asking(PartQuestion question)
        {
            if (_values != null && _values != question)
                _values.Finish(true);

            _values = question;
        }

        /// <summary>
        /// Offers is and is not in a menu under the part pressed, and the orderings for a number or a duration, the one
        /// <paramref name="test" /> makes marked, and has <paramref name="current" /> start on the one chosen.
        /// </summary>
        void RelateWatch(Trigger current, StateTest test)
        {
            _editor.AskHere("");
            var state = _system.FindState(test.State);
            foreach (var related in ComparisonQuestion.StateRelations(state != null && state.IsOrdered))
            {
                var relation = related;
                _editor.Answer(ComparisonQuestion.Said(relation), delegate
                {
                    if (relation == test.Relation)
                        return;

                    var now = test.Copy();
                    now.Relation = relation;
                    Rewatch(current, now);
                }, relation == test.Relation);
            }
        }

        /// <summary>Gives <paramref name="row" /> the parts of a when on a number.</summary>
        void Compared(TriggerRow row, WhenTrigger when)
        {
            var blocks = _editor.Blocks(_system, when.Sources);
            var value = when.Names(_editor.SlotBlocks.Actions(_system, when.Sources));

            // A line naming slots says how it reads them whatever they hold; one naming blocks, only where it names several.
            var slotted = _system.IsBlueprint;
            var shape = TestShape.Of(when.Quantifier, true, slotted || blocks.Count > 1, slotted, ComparisonQuestion.Join(value, when.Arguments));
            var reading = shape.IsRead ? Reading(when, shape, true) : null;
            var parameters = ComparisonQuestion.Parameters(value, Vocabulary.Terminals(_editor.World, blocks));
            var taking = ComparisonQuestion.SaysAny(parameters, when.Arguments) ? new List<SentenceSlot>() : null;
            if (taking != null)
                ArgumentsSlot.Each(taking, when.Arguments, parameters, _changes(CommandKind.OpenTrigger, () => Compare(when, parameters, ArgumentRole.ReadWith)),
                    ArgumentRole.ReadWith, field => Sourcing(when, parameters, field, ArgumentRole.ReadWith), (field, values) => Rebuilding(when, parameters, field, values));
            shape.Lay(row.Starts, reading, new ActionSlot(value, Starts(when, OpeningColumn.What)),
                new EntitiesSlot(blocks, when.Sources, shape.JoinsAll, MarkText.OfSlots(_system, when.Sources), Starts(when, OpeningColumn.Blocks))
                {
                    Sources = Starts(when, OpeningColumn.Sources),
                    SourcesAsk = SourceQuestion.Condition
                }, taking);
            if (value == null)
                return;

            var fields = ComparisonQuestion.Fields(value, _editor.SlotBlocks.Events(_system, when.Sources), when.Arguments,
                Vocabulary.Terminals(_editor.World, blocks));
            var plural = shape.IsPlural;
            row.Starts.Add(new ArgumentsSlot(new[] { ComparisonQuestion.Of(when.Relation) }, fields.GetRange(0, 1),
                _changes(CommandKind.OpenTrigger, () => Relate(when, fields[0], plural)), ArgumentRole.Compared, plural));
            var checks = fields.GetRange(1, fields.Count - 1);
            ArgumentsSlot.Each(row.Starts, new[] { when.Value }, checks, _changes(CommandKind.OpenTrigger, () => Compare(when, checks, ArgumentRole.Checked)),
                ArgumentRole.Checked, field => Sourcing(when, checks, field, ArgumentRole.Checked));
        }

        /// <summary>
        /// The press of the link at the end of the part saying the value <paramref name="field" /> asks for, one of the
        /// <paramref name="fields" /> <paramref name="when" /> starts on where they are <paramref name="holds" /> to it; null where
        /// that value cannot come from elsewhere.
        /// </summary>
        ICommand Sourcing(WhenTrigger when, List<Field> fields, Field field, ArgumentRole holds)
        {
            if (!ArgumentsSlot.TakesSource(field))
                return null;

            return _changes(CommandKind.OpenTrigger, () =>
            {
                var apply = Restarting(when, holds);
                ValuesQuestion.Source(_editor, _system, fields, Given(when, holds), field, () => Chip(when, holds),
                    (values, cancelled) =>
                    {
                        if (!cancelled)
                            apply(values);
                    }, Asking);
            });
        }

        /// <summary>
        /// The press of the part saying <paramref name="values" /> for the parameter <paramref name="field" /> <paramref name="when" />
        /// reads with, one of <paramref name="fields" />, where they are one expression among several values: the panel giving them,
        /// at once on the page the expression is changed on. Null otherwise.
        /// </summary>
        ICommand Rebuilding(WhenTrigger when, List<Field> fields, Field field, IList<Literal> values)
        {
            if (fields.Count < 2)
                return null;

            if (!ValuesQuestion.IsBuilt(values))
            {
                var choosing = ValuesQuestion.Choosing(_editor, _system, fields, when.Arguments, field, values, () => Chip(when, ArgumentRole.ReadWith),
                    Restarting(when, ArgumentRole.ReadWith), Asking);
                return choosing == null ? null : _changes(CommandKind.OpenTrigger, choosing);
            }

            return _changes(CommandKind.OpenTrigger, () =>
            {
                var apply = Restarting(when, ArgumentRole.ReadWith);
                ValuesQuestion.Rebuild(_editor, _system, fields, when.Arguments, field, () => Chip(when, ArgumentRole.ReadWith),
                    (built, cancelled) =>
                    {
                        if (!cancelled)
                            apply(built);
                    }, Asking);
            });
        }

        /// <summary>What <paramref name="when" /> starts on where its values are <paramref name="holds" /> to it: what it compares with where they are checked, what it reads with otherwise.</summary>
        static IList<Literal> Given(WhenTrigger when, ArgumentRole holds) => holds == ArgumentRole.Checked ? new[] { when.Value } : when.Arguments;

        /// <summary>What changes <paramref name="when" /> to start on the values given where they are <paramref name="holds" /> to it.</summary>
        Action<List<Literal>> Restarting(WhenTrigger when, ArgumentRole holds)
        {
            var checks = holds == ArgumentRole.Checked;
            return values =>
            {
                if (_system.IndexOfTrigger(when) < 0)
                    return;

                var now = when.Copy();
                ComparisonQuestion.Give(now.Arguments, values, checks, value => now.Value = value);
                _editor.Do(_system, new ChangeTrigger(when, now));
            };
        }

        /// <summary>
        /// Opens the panel the values <paramref name="when" /> starts on are given in, asked for by <paramref name="fields" />: what
        /// it compares with where they are <paramref name="holds" /> <see cref="ArgumentRole.Checked" />, what it reads with
        /// otherwise; hung from the part saying them, and changing the trigger as it closes. The expression page or the page text is written on
        /// where the one value is an expression or such a text, and the selector where a value is chosen on a screen of its own.
        /// </summary>
        void Compare(WhenTrigger when, List<Field> fields, ArgumentRole holds)
        {
            var given = Given(when, holds);
            var apply = Restarting(when, holds);
            if (ValuesQuestion.Sourced(_editor, _system, fields, given, () => Chip(when, holds), apply, Asking))
                return;

            if (ValuesQuestion.Opens(_editor, _system, fields, given, apply))
                return;

            if (ValuesQuestion.Chooses(fields, given))
            {
                _editor.Starts.ChangeTrigger(_system, when, OpeningColumn.Arguments);
                return;
            }

            Action<List<Literal>, bool> answered = (values, cancelled) =>
            {
                if (!cancelled)
                    apply(values);
            };
            if (ValuesQuestion.Offer(_editor, fields, given, said => answered(FieldSet.Read(said, fields), false)))
                return;

            if (_values != null)
                _values.Finish(true);

            _values = new ValuesQuestion(_editor, _system, fields, given, () => Chip(when, holds), answered);
            _values.Hang();
        }

        /// <summary>
        /// The chip of the first part of what starts <paramref name="trigger" /> saying values that are <paramref name="holds" /> to
        /// it; null where its row shows none.
        /// </summary>
        Element Chip(Trigger trigger, ArgumentRole holds)
        {
            var row = Row(trigger);
            if (row == null)
                return null;

            foreach (var part in row.Starts)
            {
                if (part.Says(holds))
                    return row.ChipOf(part);
            }

            return null;
        }

        /// <summary>Offers the comparisons <paramref name="relation" /> takes in a menu under the part pressed, and changes <paramref name="when" /> to the one chosen.</summary>
        void Relate(WhenTrigger when, Field relation, bool plural)
        {
            _editor.AskHere("");
            for (var i = 0; i < relation.Words.Count; i++)
            {
                var related = ComparisonQuestion.Read(Literal.Name(relation.Means[i]));
                var said = plural ? SentenceText.Plural(relation.Words[i]) : relation.Words[i];
                _editor.Answer(said, delegate
                {
                    if (related == when.Relation)
                        return;

                    var now = when.Copy();
                    now.Relation = related;
                    _editor.Do(_system, new ChangeTrigger(when, now));
                }, related == when.Relation);
            }
        }

        /// <summary>
        /// The part saying how <paramref name="when" /> reads its blocks, in the words <paramref name="shape" /> says it with,
        /// pressed to choose another way, a total among them where it <paramref name="compares" /> a number.
        /// </summary>
        SentenceSlot Reading(WhenTrigger when, TestShape shape, bool compares)
        {
            var said = shape.Reading;
            return new ArgumentsSlot(new[] { Literal.Name(said) }, new[] { Field.Among("reading", new[] { said }, new[] { said }) },
                _changes(CommandKind.OpenTrigger, () => Quantify(when, compares)), ArgumentRole.Read);
        }

        /// <summary>
        /// Offers the ways <paramref name="when" /> can read its blocks in a menu under the part pressed, in the words the picker
        /// offers them in, a total among them where it <paramref name="compares" /> a number, and changes it to the one chosen.
        /// </summary>
        void Quantify(WhenTrigger when, bool compares)
        {
            _editor.AskHere("");
            for (var i = 0; i < SentenceText.Readings.Count; i++)
            {
                var reading = SentenceText.Readings[i];
                if (!compares && SentenceText.Totals(reading))
                    continue;

                _editor.Answer(SentenceText.Quantified(reading), delegate
                {
                    if (reading == when.Quantifier)
                        return;

                    var now = when.Copy();
                    now.Quantifier = reading;
                    _editor.Do(_system, new ChangeTrigger(when, now));
                }, reading == when.Quantifier);
            }
        }

        /// <summary>What happening <paramref name="moment" /> starts on, among what its blocks announce.</summary>
        EntityEvent Happening(MomentTrigger moment)
        {
            var events = _editor.SlotBlocks.Events(_system, moment.Sources);
            var eventId = Vocabulary.EventOf(_editor.Program, _editor.Runner.Bindings, _system, moment, _editor.StandIn(_system));
            return Vocabulary.Find(events, eventId);
        }

        /// <summary>Gives <paramref name="row" /> the parts of what <paramref name="trigger" /> does: the sequence it runs or stops.</summary>
        void Doing(TriggerRow row, Trigger trigger)
        {
            var sequence = _system.FindSequence(trigger.Runs);
            row.DoesLead = SentenceText.Then(row.Kind, trigger.Stops);
            row.Does.Add(new SequenceSlot(trigger.Runs, sequence == null || !sequence.HasName ? "" : sequence.Name,
                _changes(CommandKind.TriggerTarget, () => _editor.Starts.Repoint(_system, trigger))));
        }

        /// <summary>Opens what starts <paramref name="trigger" /> at <paramref name="opens" />, while the system may be changed.</summary>
        ICommand Starts(Trigger trigger, OpeningColumn opens)
        {
            return _changes(CommandKind.OpenTrigger, () => _editor.Starts.ChangeTrigger(_system, trigger, opens));
        }
    }
}
