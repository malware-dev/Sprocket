using Sprocket.Host.SpaceEngineers.Framework.Game.Blocks;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Language.Format;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using System.Collections.Generic;

namespace Sprocket.Host.SpaceEngineers.Framework.Language.Reading
{
    /// <summary>Reads what starts a logic system's sequences out of the script: whenever, when and every.</summary>
    public static class TriggerReader
    {
        /// <summary><c>whenever</c>, <c>when</c> or <c>every</c>: a trigger of <paramref name="system" /> and the sequence it runs or stops, or trouble where it is none of those.</summary>
        public static void ReadTrigger(Statement statement, AutomationSystem system, Automation program, ScriptTrouble trouble)
        {
            var trigger = Kind(statement, system, trouble);
            if (trigger == null)
                return;

            trigger.Does = Does(statement, Doing(statement), system, trouble);
            if (trigger.Does == null)
                return;

            var when = trigger as WhenTrigger;
            for (var i = 0; when != null && i < when.Sources.Count; i++)
                SystemReader.Uses(statement, when.Sources[i], system, program, false, trouble);

            var watched = trigger as ExpressionTrigger;
            if (watched != null)
                StepReader.Used(statement, watched.Condition, system, program, trouble);

            var needed = trigger as SignalTrigger;
            if (needed != null && needed.Unsaid)
            {
                for (var i = 0; i < needed.Sources.Count; i++)
                    SystemReader.Uses(statement, needed.Sources[i], system, program, false, trouble);
            }
            else if (needed != null && needed.IsWritten)
            {
                for (var i = 0; i < needed.Sources.Count; i++)
                    SystemReader.Uses(statement, needed.Sources[i], system, program, false, trouble);

                for (var i = 0; needed.At != null && !system.IsBlueprint && i < needed.Sources.Count; i++)
                    trouble.Takes(statement, needed.Sources[i], needed.At);
            }
            else if (needed != null && needed.Part.Length > 0)
            {
                SystemReader.Uses(statement, needed.Part, system, program, true, trouble);
                Takes(statement, needed, system, program, trouble);
            }

            trigger.Annotation = statement.Annotation;
            trigger.Attributes = ScriptAttributes.Unused(statement, ScriptAttributes.Category);
            SystemReader.Category(statement, trigger, trouble);
            system.AddTrigger(trigger);
        }

        /// <summary>
        /// Trouble where the trigger <paramref name="needed" /> names already starts something: a slot of a system blueprint
        /// another <c>whenever</c> names, or the toolbar slot a system's signal variable holds.
        /// </summary>
        /// <remarks>A toolbar slot holds one action, so a second <c>whenever</c> on it could never be wired.</remarks>
        static void Takes(Statement statement, SignalTrigger needed, AutomationSystem system, Automation program, ScriptTrouble trouble)
        {
            if (system.IsBlueprint)
            {
                if (Started(system, needed.Part))
                    trouble.Say(statement, $"slot '{needed.Part}' already starts something; a toolbar slot holds one action.");

                return;
            }

            var declared = program.FindSignalRef(needed.Part);
            for (var i = 0; declared != null && i < declared.Blocks.Count; i++)
                trouble.Takes(statement, declared.Blocks[i], declared.At);
        }

        /// <summary>Whether a <c>whenever</c> of <paramref name="system" /> names <paramref name="slot" />.</summary>
        public static bool Started(AutomationSystem system, string slot)
        {
            var triggers = system.Triggers;
            for (var i = 0; i < triggers.Count; i++)
            {
                var needed = triggers[i] as SignalTrigger;
                if (needed != null && needed.Part == slot)
                    return true;
            }

            return false;
        }

        /// <summary>Where the step a trigger does starts: after <c>then</c>, or after how often.</summary>
        static int Doing(Statement statement)
        {
            if (statement.Key == Keyword.When)
                return statement.Find(Keyword.Then) + 1;

            return statement.Key == Keyword.Every ? 1 : 2;
        }

        /// <summary>The step a trigger does, which is one a sequence could hold and that starts something: run, stop, call or set.</summary>
        static Run Does(Statement statement, int at, AutomationSystem system, ScriptTrouble trouble)
        {
            var step = statement.Rest(at);
            if (step.Key != Keyword.Run && step.Key != Keyword.Stop)
            {
                trouble.Say(statement, "expected run or stop.");
                return null;
            }

            var does = StepReader.ReadStep(step, system, trouble) as Run;
            if (does != null)
                does.Annotation = "";

            return does;
        }

        static Trigger Kind(Statement statement, AutomationSystem system, ScriptTrouble trouble)
        {
            // A condition read as one expression stands alone before 'every' or 'then'.
            if (statement.Key == Keyword.When && (statement.Says(1, Keyword.Then) || statement.Says(1, Keyword.Every)))
                return Expressed(statement, system, trouble);

            // A comparison with a side not given yet, when count > missing then, is the condition it is.
            Expression unfinished;
            if (statement.Key == Keyword.When && !StepReader.IsQuantifier(statement, 0) && ExpressionReader.ComparesMissing(statement, 0))
                return ExpressionReader.ComparedMissing(statement, 0, system, trouble, out unfinished) ? Expressed(statement, unfinished, 3, system, trouble) : null;

            if (statement.Key == Keyword.When && !StepReader.IsQuantifier(statement, 0) && StateReader.Called(statement, statement.ValueAt(0)) != null)
                return Watched(statement, system, trouble);

            if (statement.Key == Keyword.When)
                return When(statement, system, trouble);

            if (statement.Key == Keyword.Every)
                return Every(statement, system, trouble);

            // whenever missing then run 1: a signal not given yet.
            if (statement.ValueAt(0).Says(Keyword.Missing) && statement.Says(1, Keyword.Then))
                return new SignalTrigger();

            var slot = Kinds.Named(statement, statement.ValueAt(0), Keywords.Name(Keyword.Slot));
            if (!statement.Says(1, Keyword.Then) || (slot == null && !ScriptQuotes.Named(statement.ValueAt(0)) && !statement.IsMember(0)))
            {
                trouble.Say(statement, "expected whenever <signal> then <step>.");
                return null;
            }

            if (slot != null)
                return SignalTrigger.Named(slot);

            // whenever button then run 1: the signal button, a variable of a system's or a signal slot of a blueprint's.
            if (ScriptQuotes.Named(statement.ValueAt(0)))
            {
                var name = statement.Word(0);
                var meanings = new List<string>();
                var spellings = new List<string>();
                if (system.FindPart(name) != null)
                    Kinds.Meanings(system, name, meanings, spellings);

                if (meanings.Count > 1)
                {
                    Kinds.Ambiguous(statement, name, meanings, spellings, trouble);
                    return null;
                }

                return SignalTrigger.Named(name);
            }

            return Written(statement, system, trouble);
        }

        /// <summary>
        /// <c>whenever sprocket.finishes_closing on [ inner ] then</c> or <c>whenever sprocket.toolbar(1, 1, 4) on [ panel1 ] then</c>: a signal
        /// written in place, a block's own change or a slot on the blocks' toolbars; or null and trouble where it is neither.
        /// </summary>
        static Trigger Written(Statement statement, AutomationSystem system, ScriptTrouble trouble)
        {
            var member = statement.Parts(0);
            if (member.Count == 1 && member[0].Says(Keyword.Missing) && statement.Arguments(0).Count == 0)
            {
                // whenever missing on [ pad ] then run 1: the blocks chosen, their signal not given yet.
                var unsaid = new SignalTrigger { Unsaid = true };
                return StepReader.Names(statement.On(0), unsaid.Sources, statement, system, trouble) ? unsaid : null;
            }

            if (member.Count < 2 || !ScriptQuotes.Whole(member))
            {
                trouble.Say(statement, "expected a signal qualified by its namespace, like sprocket.finishes_closing on [ inner ].");
                return null;
            }

            var space = ScriptQuotes.Namespace(member);
            var signal = member[member.Count - 1].Word;
            // A namespace no mod has registered reads all the same, and its signal is not given until one does.

            var written = SignalTrigger.Written(space, signal);
            var given = statement.Arguments(0);
            if (space == BlockKinds.Own && signal == ScriptFormat.Toolbar)
            {
                if (given.Count != 3 || Statement.Counted(given[0]) == 0 || Statement.Counted(given[1]) == 0
                    || Statement.Counted(given[2]) == 0)
                {
                    trouble.Say(statement, "expected sprocket.toolbar(<toolbar>, <page>, <slot>), each a whole number from 1.");
                    return null;
                }

                written.At = new ToolbarSlot(Statement.Counted(given[0]), Statement.Counted(given[1]), Statement.Counted(given[2]));
            }
            else if (given.Count > 0)
            {
                trouble.Say(statement, "unexpected arguments; a block's own signal takes none.");
                return null;
            }

            return StepReader.Names(statement.On(0), written.Sources, statement, system, trouble) ? written : null;
        }

        static Trigger When(Statement statement, AutomationSystem system, ScriptTrouble trouble)
        {
            Quantifier quantifier;
            if (!StepReader.Quantified(statement, 0, "when", trouble, out quantifier))
                return null;

            var then = statement.Find(Keyword.Then);
            if (then < 0)
            {
                trouble.Say(statement, "expected 'then'.");
                return null;
            }

            var when = new WhenTrigger("");
            string provider, id;
            if (!StepReader.Member(statement, system, 1, "a value on a list of names, like sprocket.closed on [ inner ]", trouble, out provider, out id,
                    when.Arguments, when.Sources))
                return null;

            Relation relation;
            Literal value;
            if (!StepReader.Compared(statement, system, provider, id, 2, quantifier, trouble, out relation, out value))
                return null;

            when.EventId = id;
            when.Provider = provider;
            when.Quantifier = quantifier;
            when.Relation = relation;
            when.Value = value;

            var at = 4;
            if (statement.Says(at, Keyword.Every))
            {
                Duration interval;
                string setting;
                Expression worked;
                if (!Paced(statement, at + 1, system, trouble, out interval, out setting, out worked))
                    return null;

                when.Interval = interval;
                when.IntervalSetting = setting;
                when.IntervalExpression = worked;
                at += 2;
            }

            if (at != then)
            {
                trouble.Say(statement, "expected 'then'.");
                return null;
            }

            return when;
        }

        /// <summary>
        /// How often a <c>when</c> looks, the value at <paramref name="at" /> after its <c>every</c>: a duration, a setting holding
        /// one, or an expression coming to one; or false and trouble where it is none of those.
        /// </summary>
        static bool Paced(Statement statement, int at, AutomationSystem system, ScriptTrouble trouble, out Duration interval, out string setting,
            out Expression worked)
        {
            interval = default(Duration);
            setting = "";
            worked = null;
            if (ExpressionReader.Is(statement, statement.ValueAt(at), system))
            {
                Literal value;
                if (!ExpressionReader.Read(statement, statement.ValueAt(at), system, trouble, out value))
                    return false;

                worked = value.Tree;
                return true;
            }

            var named = SettingReader.Referenced(statement, statement.ValueAt(at), system);
            if (named != null)
            {
                if (!SettingReader.Owe(statement, named, system, SettingReader.HoldsDuration, "a duration", trouble))
                    return false;

                setting = named;
                return true;
            }

            if (StepReader.ReadDuration(statement.ValueAt(at), 1, out interval))
                return true;

            trouble.Say(statement, "expected a duration after 'every', like 30t.");
            return false;
        }

        /// <summary>
        /// <c>when average gearbox.fill on [ tanks ] &lt; setting(Low) or alarm == on then</c>: a trigger fired as an expression
        /// comes to be on; or null and trouble where it is not one, reads neither a block nor a state, or is paced by an
        /// <c>every</c> with no block to look at.
        /// </summary>
        static Trigger Expressed(Statement statement, AutomationSystem system, ScriptTrouble trouble)
        {
            Expression condition;
            return ExpressionReader.Condition(statement, statement.ValueAt(0), system, trouble, out condition)
                ? Expressed(statement, condition, 1, system, trouble)
                : null;
        }

        /// <summary>The trigger fired as <paramref name="condition" /> comes to be on, its every or then standing at <paramref name="at" />; or null and trouble as <see cref="Expressed(Statement, AutomationSystem, ScriptTrouble)" /> says.</summary>
        static Trigger Expressed(Statement statement, Expression condition, int at, AutomationSystem system, ScriptTrouble trouble)
        {
            // An unfinished condition may not read anything yet.
            var when = new ExpressionTrigger(condition);
            var unfinished = MissingParts.Holds(condition);
            if (!unfinished && !when.ReadsBlocks && !when.ReadsStates)
            {
                trouble.Say(statement, "expected a condition that reads a block or a state; a when watches what can change.");
                return null;
            }

            if (statement.Says(at, Keyword.Every))
            {
                if (!unfinished && !when.ReadsBlocks)
                {
                    trouble.Say(statement, "unexpected 'every'; a when that reads no block is checked as a step sets its states, and takes no every.");
                    return null;
                }

                Duration interval;
                string setting;
                Expression worked;
                if (!Paced(statement, at + 1, system, trouble, out interval, out setting, out worked))
                    return null;

                when.Interval = interval;
                when.IntervalSetting = setting;
                when.IntervalExpression = worked;
                at += 2;
            }

            if (!statement.Says(at, Keyword.Then))
            {
                trouble.Say(statement, "expected 'then'.");
                return null;
            }

            return when.Simplest();
        }

        /// <summary>
        /// <c>when where == outside then</c>: a trigger started as a step sets a state so that the test comes to hold; or
        /// null and trouble where it is not that.
        /// </summary>
        /// <remarks>Nothing is looked at on a cadence, so it takes no <c>every</c>.</remarks>
        static Trigger Watched(Statement statement, AutomationSystem system, ScriptTrouble trouble)
        {
            var test = StateReader.Test(statement, 0, system, trouble);
            if (test == null)
                return null;

            if (statement.Says(3, Keyword.Every))
            {
                trouble.Say(statement, "unexpected 'every'; a when on a state is started by the step that sets it, and takes no every.");
                return null;
            }

            if (!statement.Says(3, Keyword.Then))
            {
                trouble.Say(statement, "expected 'then' after the value.");
                return null;
            }

            return new StateTrigger(test);
        }

        static Trigger Every(Statement statement, AutomationSystem system, ScriptTrouble trouble)
        {
            Literal worked;
            if (ExpressionReader.Is(statement, statement.ValueAt(0), system))
                return ExpressionReader.Read(statement, statement.ValueAt(0), system, trouble, out worked) ? new EveryTrigger(0) { IntervalExpression = worked.Tree } : null;

            var setting = SettingReader.Referenced(statement, statement.ValueAt(0), system);
            if (setting != null)
            {
                return SettingReader.Owe(statement, setting, system, SettingReader.HoldsDuration, "a duration", trouble)
                    ? new EveryTrigger(0) { IntervalSetting = setting }
                    : null;
            }

            Duration interval;
            if (!StepReader.ReadDuration(statement.ValueAt(0), 1, out interval))
            {
                trouble.Say(statement, "expected a duration after 'every', like 600t.");
                return null;
            }

            return new EveryTrigger(interval);
        }
    }
}
