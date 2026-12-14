using Sprocket.Host.SpaceEngineers;
using Sprocket.Host.SpaceEngineers.Features.Developing;
using Sprocket.Host.SpaceEngineers.Features.Expressions;
using Sprocket.Host.SpaceEngineers.Features.Home;
using Sprocket.Host.SpaceEngineers.Features.Installations;
using Sprocket.Host.SpaceEngineers.Features.Library;
using Sprocket.Host.SpaceEngineers.Features.Mods;
using Sprocket.Host.SpaceEngineers.Features.LogicSystems;
using Sprocket.Host.SpaceEngineers.Features.Selector;
using Sprocket.Host.SpaceEngineers.Features.Selector.Blocks;
using Sprocket.Host.SpaceEngineers.Features.Selector.Toolbar;
using Sprocket.Host.SpaceEngineers.Features.Sequences;
using Sprocket.Host.SpaceEngineers.Features.Slots;
using Sprocket.Host.SpaceEngineers.Features.States;
using Sprocket.Host.SpaceEngineers.Features.Triggers;
using Sprocket.Host.SpaceEngineers.Framework.Game.Blocks;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Shell;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Writing;
using System;
using System.Collections.Generic;
using System.Linq;
using Lumel;
using Lumel.Controls;
using Lumel.Text;
using Lumel.Input;

namespace Sprocket.Sim.Driving
{
    /// <summary>Reads and drives the editor the way a target would.</summary>
    /// <remarks>
    /// Through exactly the surface a renderer sees - the screen's chrome, its commands, and each page's own
    /// view - so anything done from here, a Space Engineers host can do too. If a flow cannot be exercised
    /// from here, it cannot be implemented there.
    /// </remarks>
    public static class Target
    {
        /// <summary>The page of the sequence the editor is on, its view made.</summary>
        /// <remarks>Asks the page for its view first, which is what makes it where nothing has drawn the page yet.</remarks>
        public static SequencePage Sentence(this SprocketEditor editor)
        {
            var page = editor.Current as SequencePage
                       ?? throw new InvalidOperationException($"'{editor.Screen.Title()}' is not a sequence's page.");
            _ = page.View;
            return page;
        }

        /// <summary>The ways to add a step to the sequence the editor is on, in the order they stand, shown or not.</summary>
        public static List<Button> Adders(this SprocketEditor editor) =>
            Within(editor.Sentence().View).OfType<Button>().Where(b => b.Text.StartsWith(StatusRow.Plus, StringComparison.Ordinal)).ToList();

        /// <summary>The picking page the editor is on, or an exception naming the screen.</summary>
        public static PickPage Picking(this SprocketEditor editor) =>
            editor.Sourced().Current as PickPage ?? throw new InvalidOperationException($"'{editor.Screen.Title()}' is not picking.");

        /// <summary>The page of the blueprint the editor is on, its view made.</summary>
        public static BlueprintPage Blueprint(this SprocketEditor editor)
        {
            var page = editor.Current as BlueprintPage
                       ?? throw new InvalidOperationException($"'{editor.Screen.Title()}' is not a blueprint's page.");
            _ = page.View;
            return page;
        }

        /// <summary>The panel open on the logic system's page, a slot's or a setting's, hung from its row.</summary>
        public static ValuesQuestion Asked(this SprocketEditor editor)
        {
            var page = editor.Current as LogicSystemPage
                       ?? throw new InvalidOperationException($"'{editor.Screen.Title()}' is not a logic system's page.");
            return page.Asking ?? throw new InvalidOperationException($"No panel is open on '{editor.Screen.Title()}'.");
        }

        /// <summary>The box what a slot or a setting is for is written in, in <paramref name="panel" />.</summary>
        public static Composer About(this ValuesQuestion panel) => Within(panel.Window).OfType<Composer>().Single();

        /// <summary>The lines under each blueprint on the root that add another installation, one for each blueprint.</summary>
        public static List<Button> RootAdds(this SprocketEditor editor) =>
            Within(Root(editor).View).OfType<SystemGroup>().Select(group => group.Adds).ToList();

        /// <summary>Adds another installation of the blueprint number <paramref name="group" /> on the root, by pressing its line.</summary>
        public static void AddInstallation(this SprocketEditor editor, int group) =>
            RootAdds(editor)[group].Command!.Execute();

        /// <summary>Opens the blueprint library, by pressing its button in the header.</summary>
        public static void OpenLibrary(this SprocketEditor editor) =>
            (editor.Screen.Library ?? throw new InvalidOperationException($"'{editor.Screen.Title()}' offers no library.")).Execute();

        /// <summary>Opens what the blueprint under the root's heading number <paramref name="group" /> does, by pressing that heading.</summary>
        public static void OpenBlueprintSystem(this SprocketEditor editor, int group) =>
            Within(Root(editor).View).OfType<SystemGroup>().ElementAt(group).Heading.Opens!.Execute();

        /// <summary>The slots of the blueprint whose logic system the editor is on, one row each, in the order they stand.</summary>
        public static List<PartRow> SystemSlots(this SprocketEditor editor)
        {
            var page = LogicSystem(editor);
            PressTab(editor, editor.Texts.SystemInstallationPanel);
            return page.Slots.OfType<PartRow>().ToList();
        }

        /// <summary>Opens the slot called <paramref name="name" /> of the logic system the editor is on, by pressing its name.</summary>
        public static void OpenSlot(this SprocketEditor editor, string name) =>
            (SystemSlots(editor).Single(row => row.Name == name).Opens
             ?? throw new InvalidOperationException($"The slot '{name}' cannot be opened.")).Execute();

        /// <summary>The first slot of the first logic system that the installation the editor shows fills with the block called <paramref name="block" /> alone.</summary>
        public static string SlotOf(this SprocketEditor editor, string block)
        {
            var system = editor.Program.Systems[0];
            var shown = editor.StandIn(system);
            foreach (var part in system.Parts)
            {
                var filled = shown?.FilledWith(part.Id);
                if (filled != null && filled.Count == 1 && editor.Runner.Bindings.Entity(filled[0])?.Name == block)
                    return part.Id;
            }

            throw new InvalidOperationException($"No slot holds '{block}' alone.");
        }

        /// <summary>
        /// The editor, its selector of blocks opened where the menu of sources stands asking which to select from, as a person
        /// reaching for a block chooses blocks there.
        /// </summary>
        static SprocketEditor Sourced(this SprocketEditor editor)
        {
            // A source already marked is what is being changed, and stays chosen.
            if (editor.Screen.Answers.Any(answer => answer.Text == editor.Texts.PickSourceBlocks))
                editor.PressAnswer(editor.Screen.Default?.Text ?? editor.Texts.PickSourceBlocks);

            return editor;
        }

        /// <summary>Chooses <paramref name="source" /> in the menu of sources that opens before a selector, by pressing it as a person would.</summary>
        public static void ChooseSource(this SprocketEditor editor, string source) => editor.PressAnswer(source);

        /// <summary>The source the selector on top selects from, in the words the menu of sources offers it in.</summary>
        public static string Source(this SprocketEditor editor)
        {
            var texts = editor.Texts;
            var page = editor.Current;
            if (page is StatePage)
                return texts.PickSourceStates;

            if (page is ModsPage)
                return texts.PickSourceMods;

            return ((PickPage)page).ListsSlots ? texts.PickSourceSlots : texts.PickSourceBlocks;
        }

        /// <summary>The parts of the blueprint the editor is on, one row each.</summary>
        public static List<PartRow> Parts(this SprocketEditor editor) =>
            editor.Blueprint().Parts.OfType<PartRow>().ToList();

        /// <summary>The rows of the steps of the sequence the editor is on, in the order they stand.</summary>
        public static List<StepRow> StepRows(this SprocketEditor editor) =>
            editor.Sentence().Rows.OfType<StepRow>().ToList();

        /// <summary>
        /// The words the row of a step says, as one line: its opening words, then each part as the sentence says it, after the
        /// words joining it to the one before; its marks and links left out.
        /// </summary>
        public static string Says(this SprocketEditor editor, StepRow row)
        {
            var said = new List<string>();
            var lead = SentenceText.Lead(row.Kind);
            if (lead.Length != 0)
                said.Add(lead);

            var tests = row.Kind == StepKind.If || row.Kind == StepKind.OtherwiseIf;
            for (var i = 0; i < row.Slots.Count; i++)
            {
                var join = SentenceText.Joining(row.Slots, i, tests);
                if (join.Length != 0)
                    said.Add(join);

                said.Add(SentenceText.InStep(editor.World, row.Slots[i]));
            }

            return string.Join(" ", said);
        }

        /// <summary>Presses a block's row, which takes that block and drops whatever was taken before.</summary>
        public static void PressBlock(this SprocketEditor editor, string name) => Row(editor, name).Pick(HeldModifier.Alone, 1);

        /// <summary>Presses a block's row twice in quick succession, which takes that block alone and finishes where nothing is left to ask.</summary>
        public static void DoublePressBlock(this SprocketEditor editor, string name) => Row(editor, name).Pick(HeldModifier.Alone, 2);

        /// <summary>
        /// Ticks a block's box, which takes it as well as whatever was already taken.
        /// </summary>
        /// <remarks>
        /// The other of the two acts a row offers. A test building a set of blocks up is doing what the
        /// box is for, and pressing the rows would leave it with the last one only.
        /// </remarks>
        public static void TickBlock(this SprocketEditor editor, string name) => Row(editor, name).Pick(HeldModifier.Also, 1);

        /// <summary>
        /// Reaches from the last block taken on its own to this one, taking everything between.
        /// </summary>
        /// <remarks>
        /// In the order the blocks are listed rather than the order they were pressed, because a run is
        /// what somebody drew down the screen.
        /// </remarks>
        public static void ThroughBlock(this SprocketEditor editor, string name) => Row(editor, name).Pick(HeldModifier.Through, 1);

        /// <summary>The strip of the pick the editor is on, or an exception naming the screen.</summary>
        public static PickStrip Pick(this SprocketEditor editor)
        {
            editor.Sourced();
            var strip = (editor.Current as PickPage)?.Strip ?? (editor.Current as TimerPage)?.Strip ?? (editor.Current as StatePage)?.Strip ?? (editor.Current as ModsPage)?.Strip;
            return strip ?? throw new InvalidOperationException($"'{editor.Screen.Title()}' is not a pick.");
        }

        /// <summary>The things a column offers, in the order they stand.</summary>
        /// <remarks>A block out of view is a row filled as the list would fill it, for reading: it is pressed with <see cref="PressBlock" />.</remarks>
        public static List<PickRow> Entries(this StageColumn column) =>
            column.Rows.OfType<PickRow>().Concat(InView.Lists(column).SelectMany(InView.Rows)).ToList();

        /// <summary>The slots open under the chosen toolbar of a pick, or null where none are.</summary>
        public static SlotStrip? Slots(this SprocketEditor editor) =>
            editor.Stages().SelectMany(column => column.Rows.OfType<SlotStrip>()).SingleOrDefault();

        /// <summary>The drop box of screens open under the chosen member of a pick, or null where none is.</summary>
        public static FacetChoice? Facets(this SprocketEditor editor) =>
            editor.Stages().SelectMany(column => column.Rows.OfType<FacetChoice>()).SingleOrDefault();

        /// <summary>The kinds a column can be narrowed to, in the order they stand.</summary>
        public static List<KindRow> Kinds(this StageColumn column) => column.Kinds.OfType<KindRow>().ToList();

        /// <summary>Types <paramref name="words" /> over whatever is in the box that narrows a column, as a keyboard would.</summary>
        public static void Search(this StageColumn column, string words) => Retype(column.Narrow, words);

        /// <summary>Types <paramref name="words" /> over whatever is in the library's search box, as a keyboard would.</summary>
        public static void Search(this LibraryPage page, string words) => Retype(page.SearchBox, words);

        /// <summary>Types <paramref name="words" /> over whatever is in the home screen's search box, as a keyboard would.</summary>
        public static void Search(this HomePage page, string words) => Retype(page.SearchBox, words);

        /// <summary>Types <paramref name="words" /> over whatever is in the expression tray's search box, as a keyboard would.</summary>
        public static void Search(this ExpressionTray tray, string words) => Retype((TextBox)tray.Search.Keyboard, words);

        /// <summary>Types <paramref name="words" /> over whatever is in the box that narrows a column's kinds, as a keyboard would.</summary>
        public static void SearchKinds(this StageColumn column, string words) => Retype(column.KindNarrow, words);

        /// <summary>Presses the link to a column's view saying <paramref name="text" />.</summary>
        public static void PressView(this StageColumn column, string text) =>
            column.Views.First(v => v.Text.Contains(text)).Command!.Execute();

        static void Retype(TextBox box, string words)
        {
            box.SelectAll();
            if (string.IsNullOrEmpty(words))
                box.Backspace();
            else
                box.Insert(words);
        }

        /// <summary>
        /// The root's rows, as the controls it draws, in the order they stand.
        /// </summary>
        /// <remarks>The root draws itself, so these are its own rows, pressed through their own commands.</remarks>
        public static List<StatusRow> RootRows(this SprocketEditor editor)
        {
            var headings = RootHeadings(editor);
            return Within(Root(editor).View).OfType<StatusRow>().Where(row => !headings.Contains(row)).ToList();
        }

        /// <summary>The rows over each blueprint's logic systems on the root, one for each blueprint.</summary>
        public static List<StatusRow> RootHeadings(this SprocketEditor editor) =>
            Within(Root(editor).View).OfType<SystemGroup>().Select(group => group.Heading).ToList();

        /// <summary>The names the root's headings say, one for each blueprint.</summary>
        public static List<string> RootHeadingNames(this SprocketEditor editor) =>
            RootHeadings(editor).Select(heading => heading.AboutArguments!.Get("name")).ToList();

        /// <summary>What the root's buttons for starting something say, in order.</summary>
        public static List<string> RootStarts(this SprocketEditor editor) =>
            Within(Root(editor).View).OfType<Button>().Select(button => button.Text).ToList();

        /// <summary>
        /// Makes a system with the custom name.
        /// </summary>
        /// <remarks>
        /// Pressing New logic system makes a numbered one and opens it, and the name is given where it is
        /// renamed, in the heading.
        /// </remarks>
        public static void NewSystem(this SprocketEditor editor, string name)
        {
            PressButton(editor, editor.Texts.SystemsNew);
            editor.Screen.Heading[0].Renames!(name);
        }

        /// <summary>Presses New logic system and leaves the numbered one it makes as it is, untouched.</summary>
        public static void NewUntouchedSystem(this SprocketEditor editor) =>
            PressButton(editor, editor.Texts.SystemsNew);

        /// <summary>Makes a system with the custom name whose one trigger is the Airlock Button being pressed, and leaves the editor on the sequence it starts.</summary>
        public static void NewButtonSystem(this SprocketEditor editor, string name)
        {
            editor.NewSystem(name);
            editor.PressStart(SentenceText.WhenWord);
            editor.PressBlock("Airlock Button");
            editor.PressChoice("button 1 is pressed");
            editor.PressPrimary();
        }

        /// <summary>Answers the question this screen is asking, wherever it sits.</summary>
        /// <remarks>
        /// How a target asks is its own business, the same as naming a system: what a test says is
        /// what somebody typed.
        /// </remarks>
        public static void Typed(this SprocketEditor editor, string said)
        {
            var pick = editor.Current as PickPage;
            if (pick == null || pick.Fields.Count == 0)
                throw new InvalidOperationException($"'{editor.Screen.Title()}' asks nothing to be typed.");

            Run(editor.Act(CommandKind.Primary, () => pick.Give(said)));
        }

        /// <summary>Writes <paramref name="text" /> into the script page's listing in place of what it holds, as somebody editing it by hand.</summary>
        public static void Scripted(this SprocketEditor editor, string text)
        {
            var page = editor.Current as ScriptPage;
            if (page == null)
                throw new InvalidOperationException($"'{editor.Screen.Title()}' is not the script.");

            _ = page.View;
            page.Listing.Text = text;
        }

        /// <summary>Presses the script page's Apply button.</summary>
        public static void ApplyScript(this SprocketEditor editor)
        {
            var page = editor.Current as ScriptPage;
            if (page == null)
                throw new InvalidOperationException($"'{editor.Screen.Title()}' is not the script.");

            _ = page.View;
            Run(page.Apply.Command);
        }

        /// <summary>Presses one of the ways to start something on this screen, wherever it sits.</summary>
        public static void PressStart(this SprocketEditor editor, string label) => PressOffered(editor, label);

        /// <summary>Presses one of the ways to start a sequence, choosing <paramref name="source" /> in the menu of sources it opens.</summary>
        public static void PressStart(this SprocketEditor editor, string label, string source) => PressOffered(editor, label, source);

        /// <summary>
        /// Switches on the logic system the editor is in, which a new one is not.
        /// </summary>
        /// <remarks>
        /// Building and running are separate acts. A system is switched off while it is written, both
        /// so a half-built one never fires and so its switch is what makes it safe to edit.
        /// </remarks>
        public static void SwitchOn(this SprocketEditor editor) => SwitchSystem(editor, true);

        /// <summary>Switches the logic system the editor is in to <paramref name="on" />, from its own screen or a sequence's, pressing the switch only where it says otherwise.</summary>
        public static void SwitchSystem(this SprocketEditor editor, bool on)
        {
            if (editor.Current is not SequencePage && editor.Current is not LogicSystemPage)
                throw new InvalidOperationException($"'{editor.Screen.Title()}' is not in a logic system.");

            if (editor.Screen.SwitchIsOn != on)
                editor.Screen.Flip!.Execute();
        }

        /// <summary>Presses whatever on the screen says <paramref name="text" />: an answer or a block in a picker.</summary>
        /// <remarks>
        /// A question hanging over the screen is answered by pressing its words, which is the same act from
        /// where a test stands: something on screen said this, and it was pressed.
        /// </remarks>
        public static void PressChoice(this SprocketEditor editor, string text)
        {
            var answer = editor.Screen.Answers.FirstOrDefault(e => e.Text == text);
            if (answer != null)
            {
                Run(answer.Command);
                return;
            }

            foreach (var pane in editor.Stages())
            {
                // A switch is pressed only where it does not already say it: its first word is its on side.
                var flip = pane.Options.OfType<Switch>().FirstOrDefault(s => s.Within().OfType<Label>().Any(word => word.Text == text));
                if (flip != null)
                {
                    if ((flip.Within().OfType<Label>().First().Text == text) != flip.IsOn)
                        flip.Command!.Execute();

                    return;
                }

                var entry = pane.Entries().FirstOrDefault(e => e.Text == text && !e.IsHeading);
                if (entry != null)
                {
                    entry.Pick(HeldModifier.Alone, 1);
                    return;
                }
            }

            // One slot of a toolbar a person presses is its toolbar's line and then the slot under it.
            var picker = editor.Current as PickPage;
            if (picker != null && picker.ChooseSlot(text))
                return;

            throw new InvalidOperationException($"No choice '{text}' on '{editor.Screen.Title()}'.");
        }

        /// <summary>Presses what a picker's column offers as <paramref name="text" /> twice in quick succession, which chooses it and moves on.</summary>
        public static void DoublePressChoice(this SprocketEditor editor, string text)
        {
            var entry = editor.Stages().SelectMany(pane => pane.Entries()).FirstOrDefault(e => e.Text == text && !e.IsHeading)
                        ?? throw new InvalidOperationException($"No choice '{text}' on '{editor.Screen.Title()}'.");
            entry.Pick(HeldModifier.Alone, 2);
        }

        /// <summary>Whether anything on the screen offers <paramref name="text" /> to be chosen: an answer or a block in a picker.</summary>
        public static bool HasChoice(this SprocketEditor editor, string text) =>
            editor.Screen.Answers.Any(e => e.Text == text)
            || editor.Stages().Any(p => p.Entries().Any(e => e.Text == text));

        /// <summary>The panel a wait's duration is being given in, on the sequence's page the editor is on.</summary>
        public static DurationPanel Durations(this SprocketEditor editor) =>
            (editor.Current as SequencePage)?.Durations ?? throw new InvalidOperationException($"no wait's duration is being given on '{editor.Screen.Title()}'.");

        /// <summary>The panel the duration a state is set to or compared with is being given in, on the sequence's or logic system's page the editor is on.</summary>
        public static DurationPanel StateDuration(this SprocketEditor editor) =>
            (editor.Current as SequencePage)?.StateDuration?.Panel ?? (editor.Current as LogicSystemPage)?.StateDuration
            ?? throw new InvalidOperationException($"no state's duration is being given on '{editor.Screen.Title()}'.");

        /// <summary>The panel the rate is given in on the timer's picker the editor is on.</summary>
        public static DurationPanel TimerRate(this SprocketEditor editor) =>
            (editor.Current as TimerPage)?.Rate ?? throw new InvalidOperationException($"'{editor.Screen.Title()}' is not a timer's picker.");

        /// <summary>The panel a timer's rate is being given in on the logic system's page the editor is on.</summary>
        public static DurationPanel RateDurations(this SprocketEditor editor) =>
            (editor.Current as LogicSystemPage)?.Rate ?? throw new InvalidOperationException($"no timer's rate is being given on '{editor.Screen.Title()}'.");

        /// <summary>Types <paramref name="said" /> over the panel's number, flipping its unit first where the panel is in the other.</summary>
        public static void Give(this DurationPanel panel, string said, bool ticks)
        {
            if (panel.InSeconds == ticks)
                Within(panel).OfType<Switch>().Single().Command!.Execute();

            panel.Box.SelectAll();
            panel.Box.Insert(said);
        }

        /// <summary>Types <paramref name="said" /> over the duration in the open panel, in its unit, and enters it.</summary>
        public static void GiveDuration(this SprocketEditor editor, string said)
        {
            var box = editor.Durations().Box;
            box.SelectAll();
            box.Insert(said);
            box.Submit!.Execute();
        }

        /// <summary>The rows of a logic system's sequences, as its page draws them, in the order they stand.</summary>
        /// <remarks>Positional because the screen is: a test reading a screen is allowed to know what is on it.</remarks>
        public static List<StatusRow> Rows(this SprocketEditor editor) =>
            Within(PressTab(editor, editor.Texts.SystemSequences)).OfType<StatusRow>().ToList();

        /// <summary>The blockset whose blocks a blueprint's logic system screen names, as its list says.</summary>
        /// <remarks>The list at the top of the page, above every trigger's sentence.</remarks>
        public static string UsingName(this SprocketEditor editor) =>
            Within(LogicSystem(editor).View).OfType<ListField>().First().Text;

        /// <summary>The sentences of what starts things, as the rows the logic system's page draws them in.</summary>
        public static List<TriggerRow> Triggers(this SprocketEditor editor) =>
            Within(PressTab(editor, editor.Texts.SystemTriggers)).OfType<TriggerRow>().ToList();

        /// <summary>
        /// What a trigger's row reads as, joined the way a target draws it.
        /// </summary>
        /// <remarks>
        /// Out of the same parts and the same words a screen uses, because what is being asserted is
        /// that the parts say the right thing - not that a test can spell a sentence.
        /// </remarks>
        public static string Says(this SprocketEditor editor, int which)
        {
            var trigger = editor.Triggers()[which];
            var line = SentenceText.Lead(trigger.Kind, trigger.Starts.Count);

            for (var i = 0; i < trigger.Starts.Count; i++)
            {
                var join = SentenceText.Joining(trigger.Starts, i, true);
                if (join.Length > 0)
                    line += " " + join;

                line += " " + SentenceText.InTrigger(editor.World, trigger.Starts[i]);
            }

            return line;
        }

        /// <summary>What the row of step <paramref name="step" /> reads as, from the same parts and words the row draws.</summary>
        public static string Reads(this SprocketEditor editor, int step)
        {
            var row = editor.StepRows()[step];
            var line = SentenceText.Lead(row.Kind);

            for (var i = 0; i < row.Slots.Count; i++)
            {
                var join = SentenceText.Joining(row.Slots, i, row.Kind == StepKind.If || row.Kind == StepKind.OtherwiseIf);
                if (join.Length > 0)
                    line += (line.Length > 0 ? " " : "") + join;

                line += (line.Length > 0 ? " " : "") + SentenceText.InStep(editor.World, row.Slots[i]);
            }

            return line;
        }

        /// <summary>And what the second half of it reads as, with the words that join its parts.</summary>
        public static string Doing(this SprocketEditor editor, int which)
        {
            var trigger = editor.Triggers()[which];
            var line = trigger.DoesLead;

            for (var i = 0; i < trigger.Does.Count; i++)
            {
                var join = SentenceText.Joining(trigger.Does, i);
                if (join.Length > 0)
                    line += (line.Length > 0 ? " " : "") + join;

                line += (line.Length > 0 ? " " : "") + SentenceText.InTrigger(editor.World, trigger.Does[i]);
            }

            return line;
        }

        /// <summary>Presses the part of a trigger that says when it happens.</summary>
        public static void PressWhen(this SprocketEditor editor, int which) =>
            editor.Triggers()[which].Starts[0].Opens!.Execute();

        /// <summary>And the part that says what it does.</summary>
        public static void PressDoes(this SprocketEditor editor, int which) =>
            editor.Triggers()[which].Does[0].Opens!.Execute();

        /// <summary>The way back on a screen that carries one, which is screen furniture.</summary>
        public static EditorScreen Steps(this SprocketEditor editor) => editor.Screen;

        /// <summary>Opens a row of that list, by where it sits: on the home screen, a logic system by its heading.</summary>
        /// <remarks>
        /// By position rather than by name, because the names on these rows are the target's words and a
        /// test that matched on them would be asserting about English on its way somewhere else.
        /// </remarks>
        public static void PressRow(this SprocketEditor editor, int row)
        {
            var rows = editor.Current is HomePage ? editor.RootHeadings() : editor.Rows();
            rows[row].Opens!.Execute();
        }

        /// <summary>The short question hanging over the screen as it reads, or empty: its blocks a blank line apart, a list's items a line each and led by "- ".</summary>
        public static string Question(this SprocketEditor editor)
        {
            var arguments = editor.Screen.QuestionArguments;
            var question = editor.Screen.Question;
            var document = arguments == null ? Markdown.Parse(question, true) : Template.Parse(question, true);

            var said = new System.Text.StringBuilder();
            Block last = null;
            foreach (var block in document.Blocks)
            {
                var listed = block.Kind == BlockKind.BulletListItem;
                if (last != null)
                    said.Append(listed && last.Kind == BlockKind.BulletListItem ? "\n" : "\n\n");
                if (listed)
                    said.Append("- ");

                foreach (var run in block.Runs)
                    said.Append(run.IsBreak ? "\n" : run.Slot != null ? arguments?.Get(run.Slot) : run.Text);

                last = block;
            }

            return said.ToString();
        }

        /// <summary>Whether the question hanging over the screen offers that answer.</summary>
        public static bool HasAnswer(this SprocketEditor editor, string text) =>
            editor.Screen.Answers.Any(a => a.Text == text);

        /// <summary>Answers the question hanging over the screen.</summary>
        public static void PressAnswer(this SprocketEditor editor, string text) =>
            Run((Answered(editor.Screen.Answers, text) ?? throw new InvalidOperationException($"No answer says '{text}'.")).Command);

        /// <summary>The answer saying <paramref name="text" /> among <paramref name="answers" />, or in a menu one of them opens, as a player opening it reaches it; null where none does.</summary>
        static ChoiceEntry? Answered(IList<ChoiceEntry> answers, string text)
        {
            foreach (var answer in answers)
            {
                if (answer.Within.Count == 0)
                {
                    if (answer.Text == text)
                        return answer;

                    continue;
                }

                var within = Answered(answer.Within, text);
                if (within != null)
                    return within;
            }

            return null;
        }

        /// <summary>Presses one of the ways to add a step to the sequence the screen shows.</summary>
        public static void PressAdd(this SprocketEditor editor, string text) => PressOffered(editor, text);

        /// <summary>The sources the way to add <paramref name="text" /> on the screen offers in its menu, in the words it offers them in; none where it offers no menu of sources.</summary>
        public static List<string> Sources(this SprocketEditor editor, string text)
        {
            var view = editor.Current.View
                       ?? throw new InvalidOperationException($"'{editor.Screen.Title()}' is described in components and has no buttons.");

            foreach (var menu in Within(view).Concat(OtherTabs(view).SelectMany(Within)).OfType<PlusMenu>())
            {
                foreach (var choice in menu.Choices)
                {
                    if (choice.Text == text && choice.Choices != null)
                        return choice.Choices.Where(sourced => sourced.Adds != null).Select(sourced => sourced.Text).ToList();
                }
            }

            return new List<string>();
        }

        /// <summary>The answers standing in the menu under what was last pressed, in the words they say.</summary>
        public static List<string> Answers(this SprocketEditor editor) => editor.Screen.Answers.Select(answer => answer.Text).ToList();

        /// <summary>Presses one of the ways to add a step to the sequence the screen shows, choosing <paramref name="source" /> in the menu of sources it opens.</summary>
        public static void PressAdd(this SprocketEditor editor, string text, string source) => PressOffered(editor, text, source);

        /// <summary>
        /// Presses the first way on the screen to add <paramref name="text" />: a button saying it, or the entry saying it in a
        /// menu, and where that entry opens a menu of sources, <paramref name="source" /> in it, or blocks where it is null, as a
        /// person reaching for a block chooses blocks.
        /// </summary>
        /// <remarks>A menu's entry is taken straight from what the menu offers, without hanging it open: what opening one does is its own test's.</remarks>
        static void PressOffered(SprocketEditor editor, string text, string? source = null)
        {
            var view = editor.Current.View
                       ?? throw new InvalidOperationException($"'{editor.Screen.Title()}' is described in components and has no buttons.");

            // Looked for on every tab of the screen, as somebody would go to the tab it is on.
            foreach (var element in Within(view).Concat(OtherTabs(view).SelectMany(Within)))
            {
                var menu = element as PlusMenu;
                if (menu != null)
                {
                    foreach (var choice in menu.Choices)
                    {
                        if (choice.Text == text && choice.Adds != null)
                        {
                            choice.Adds.Execute();
                            return;
                        }

                        var within = choice.Text == text && choice.Choices != null
                            ? choice.Choices.FirstOrDefault(sourced => sourced.Text == (source ?? editor.Texts.PickSourceBlocks) && sourced.Adds != null)
                            : default(AddOption);
                        if (within.Adds != null)
                        {
                            within.Adds.Execute();
                            return;
                        }
                    }

                    continue;
                }

                var button = element as Button;
                if (button != null && IsCalled(button, text))
                {
                    button.Command!.Execute();
                    return;
                }
            }

            throw new InvalidOperationException($"Nothing adds '{text}' on '{editor.Screen.Title()}'.");
        }

        /// <summary>Presses one part of one step of the sequence the screen shows.</summary>
        public static void PressStepSlot(this SprocketEditor editor, int step, int slot) =>
            editor.StepRows()[step].Slots[slot].Opens!.Execute();

        /// <summary>Presses the screen's move-on action - "Next" or "Done".</summary>
        public static void PressPrimary(this SprocketEditor editor)
        {
            if (editor.Screen.Primary == null)
                throw new InvalidOperationException($"'{editor.Screen.Title()}' has nothing to move on to.");

            Run(editor.Screen.Primary);
        }

        /// <summary>Back out to the front door, however deep the editor is.</summary>
        /// <remarks>
        /// Answering anything asked on the way with the first answer, which is the safe one by
        /// convention. A page may ask a question when it is left, and a question stands until it is
        /// answered, so a walk that only pressed back would alternate between asking and dismissing.
        /// </remarks>
        public static void GoToRoot(this SprocketEditor editor)
        {
            var guard = 0;
            while (editor.Screen.CanGoBack && guard++ < 20)
            {
                editor.Back();

                if (editor.Screen.HasQuestion)
                    Run(editor.Screen.Answers.First().Command);
            }
        }

        /// <summary>Presses one of the actions along the foot of the screen.</summary>
        public static void PressAction(this SprocketEditor editor, string text) =>
            Run(editor.Screen.Actions.First(a => a.Text == text).Command);

        /// <summary>Presses back.</summary>
        public static void Back(this SprocketEditor editor) => Run(editor.Screen.Back);

        /// <summary>Presses back, and keeps the changes made on the screen where it asks whether to.</summary>
        public static void BackSaving(this SprocketEditor editor)
        {
            Back(editor);
            var save = editor.Screen.Answers.FirstOrDefault(answer => answer.Text == editor.Texts.PickSaveThem);
            if (save != null)
                Run(save.Command);
        }

        /// <summary>
        /// The whole heading as one string, for an assertion that does not care how it is made of parts.
        /// </summary>
        /// <remarks>
        /// A test convenience and deliberately only that. <c>EditorScreen</c> publishes no joined-up version
        /// of its heading, because a target handed one would draw one - and the one thing a heading has to
        /// show is which part of it somebody can change. Here there is no such risk: a test is asserting on
        /// words, not drawing them.
        /// </remarks>
        public static string Title(this EditorScreen screen)
        {
            var joined = "";
            foreach (var part in screen.Heading)
            {
                if (joined.Length > 0)
                    joined += part.Lead.Length > 0 ? " " : " » ";

                if (part.Lead.Length > 0)
                    joined += part.Lead + " ";

                joined += part.Text;
            }

            return joined;
        }

        /// <summary>The first part of the heading anybody can rename, or null when none can be.</summary>
        public static HeadingPart? Nameable(this EditorScreen screen)
        {
            foreach (var part in screen.Heading)
            {
                if (part.CanRename)
                    return part;
            }

            return null;
        }

        /// <summary>What somebody typed for the part of the heading that takes a name.</summary>
        public static string CustomName(this EditorScreen screen) => screen.Nameable()?.Name ?? "";

        /// <summary>Whether the part of the heading that takes a name has to have one.</summary>
        public static bool NameRequired(this EditorScreen screen) => screen.Nameable()?.NameRequired ?? false;

        /// <summary>Types a name into the part of the heading that takes one.</summary>
        public static void Name(this SprocketEditor editor, string name) =>
            editor.Screen.Nameable()?.Renames?.Invoke(name);

        /// <summary>Carries out <paramref name="command" />, as pressing what carries it would, where there is one that can be.</summary>
        static void Run(ICommand? command)
        {
            if (command != null && command.CanExecute)
                command.Execute();
        }

        /// <summary>The columns of any pick on the screen, from the page it is on.</summary>
        static IEnumerable<StageColumn> Stages(this SprocketEditor editor)
        {
            editor.Sourced();
            var strip = (editor.Current as PickPage)?.Strip ?? (editor.Current as TimerPage)?.Strip ?? (editor.Current as StatePage)?.Strip ?? (editor.Current as ModsPage)?.Strip;
            return strip == null ? Enumerable.Empty<StageColumn>() : strip.Stages;
        }

        /// <summary>The blocks the first column of the pick on the screen offers, as their rows.</summary>
        public static List<PickRow> Offered(this SprocketEditor editor) => editor.Stages().First().Entries().ToList();

        /// <summary>The words of what the second column of the pick on the screen offers, its headings left out.</summary>
        public static List<string> Members(this SprocketEditor editor) =>
            editor.Stages().ElementAt(1).Entries().Where(entry => !entry.IsHeading).Select(entry => entry.Text).ToList();

        /// <summary>The words of the second column of the pick on the screen, headings and members in order, each heading marked with a leading '#'.</summary>
        public static List<string> MembersHeaded(this SprocketEditor editor) =>
            editor.Stages().ElementAt(1).Entries().Select(entry => entry.IsHeading ? "#" + entry.Text : entry.Text).ToList();

        /// <summary>The row saying <paramref name="name" /> in a pick, or an exception naming the screen.</summary>
        static PickRow Row(SprocketEditor editor, string name)
        {
            foreach (var stage in editor.Stages())
            {
                var row = stage.Rows.OfType<PickRow>().FirstOrDefault(e => e.Text == name);
                if (row != null)
                    return row;

                foreach (var list in InView.Lists(stage))
                {
                    long key;
                    if (InView.TryGetKey(list, name, out key))
                        return InView.Brought(list, key) ?? throw new InvalidOperationException($"Block '{name}' cannot be scrolled into view on '{editor.Screen.Title()}'.");
                }
            }

            throw new InvalidOperationException($"No block '{name}' on '{editor.Screen.Title()}'.");
        }

        /// <summary>Whether <paramref name="button" /> is named <paramref name="text" />, or says it with or without an adder's plus.</summary>
        static bool IsCalled(Button button, string text)
        {
            var said = button.AutomationId ?? button.Text;
            return said == text || said == StatusRow.Plus + text;
        }

        /// <summary>Presses the button named or saying <paramref name="label" />, after the plus of anything that adds, on the page the editor is on.</summary>
        static void PressButton(SprocketEditor editor, string label)
        {
            var view = editor.Current.View
                       ?? throw new InvalidOperationException($"'{editor.Screen.Title()}' is described in components and has no buttons.");

            var button = Within(view).OfType<Button>().FirstOrDefault(b => IsCalled(b, label))
                         ?? throw new InvalidOperationException($"No button '{label}' on '{editor.Screen.Title()}'.");

            button.Command!.Execute();
        }

        /// <summary>The page of the logic system the editor is on.</summary>
        /// <summary>Presses the tab saying <paramref name="header" /> on the logic system's page where another is showing, and answers the page.</summary>
        public static Element PressTab(this SprocketEditor editor, string header)
        {
            var view = LogicSystem(editor).View;
            var tab = Within(view).OfType<Tab>().FirstOrDefault(each => each.Header == header)
                      ?? throw new InvalidOperationException($"'{editor.Screen.Title()}' has no tab saying '{header}'.");
            if (!tab.IsSelected)
                tab.Command!.Execute();

            return view;
        }

        /// <summary>The page of each tab in <paramref name="view" /> that is not showing, each pressed in turn as it is asked for.</summary>
        static IEnumerable<Element> OtherTabs(Element view)
        {
            foreach (var tab in Within(view).OfType<Tab>().Where(each => !each.IsSelected).ToList())
            {
                tab.Command!.Execute();
                yield return view;
            }
        }

        static LogicSystemPage LogicSystem(SprocketEditor editor) =>
            editor.Current as LogicSystemPage ?? throw new InvalidOperationException($"'{editor.Screen.Title()}' is not a logic system's page.");

        /// <summary>The root, which is where the editor is.</summary>
        static HomePage Root(SprocketEditor editor) =>
            editor.Current as HomePage ?? throw new InvalidOperationException("the editor is not on its root");

        /// <summary>Every element under <paramref name="element" />, its own first, in the order they are drawn.</summary>
        public static IEnumerable<Element> Within(this Element element)
        {
            yield return element;

            for (var i = 0; i < element.VisualChildCount; i++)
            {
                foreach (var inner in Within(element.GetVisualChild(i)))
                    yield return inner;
            }
        }
    }
}
