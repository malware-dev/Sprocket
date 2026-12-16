using Sprocket.Host.SpaceEngineers.Features.LogicSystems;
using Sprocket.Host.SpaceEngineers.Features.Selector;
using Sprocket.Host.SpaceEngineers.Features.Sequences;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Sprocket.Sim.Machine;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Shell;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>
/// Every pressable part of every kind of sentence, pressed, and what it opened: the press map, held to the rules of what a
/// part may open.
/// </summary>
public class PressMapTests
{
    // One of each kind of step and trigger, on a blueprint whose one installation fills every slot.
    const string Program = @"sprocket 3

let door1 = block 'Door/LargeBlockDoor' [ 2, ""Door"" ]
let lamp1 = block 'InteriorLight/LargeBlockLight_1corner' [ 3, ""Lamp"" ]
let piston1 = block 'ExtendedPistonBase/LargePistonBase' [ 4, ""Piston"" ]
let cargo1 = block 'CargoContainer/LargeBlockLargeContainer' [ 5, ""Cargo"" ]
let refinery1 = block 'Refinery/LargeRefinery' [ 7, ""Refinery"" ]
let screen1 = block 'TextPanel/LargeTextPanel' [ 8, ""Screen"" ]
let panel1 = block 'ButtonPanel/ButtonPanelLarge' [ 9, ""Panel"" ]

system blueprint ""4f739dd7-7258-4165-b562-d13b22f56316"" as Walk
{
    required slot button expects signal
    required slot door expects Door
    required slot lamp expects LightingBlock
    required slot piston
    required slot source expects sprocket.inventory
    required slot target expects sprocket.inventory
    required slot screen expects sprocket.screen
    optional slot Message expects text = ""Hello""
    optional slot Amount expects real = 50
    optional slot Delay expects duration = 2s
    optional slot Limit expects integer = 3

    let busy = off
    let count = 0
    let other = 1
    let greeting = ""Hi""
    let pause = 1s
    let weight = 10.5

    whenever button then run 1
    whenever sprocket.finishes_closing on [ door ] then run 1
    when all sprocket.status on [ door ] == closed then run 1
    when busy == on then run 1
    when sum sprocket.amount_held(""Ingot/Iron"") on [ source ] >= 1000 then run 1
    when count >= 3 then run 1
    when count >= setting(Limit) then run 1
    when count >= other then run 1
    when count >= other + 1 then run 1
    every 600t run 1
    every setting(Delay) run 1
    every pause run 1

    sequence 1 as Walk {
        call sprocket.open on [ door ]
        call sprocket.extend on [ piston ]
        set sprocket.power on [ lamp ] to on
        call sprocket.move_items([ target ], ""Ingot/Iron"", 100, 0) on [ source ]
        call sprocket.move_items([ target ], ""Ingot/Iron"", setting(Amount), 0) on [ source ]
        call sprocket.move_items([ target ], ""Ingot/Iron"", weight, 0) on [ source ]
        call sprocket.move_items([ target ], ""Ingot/Iron"", weight * 2, 0) on [ source ]
        call sprocket.show_text(""Hello"") on [ screen ]
        call sprocket.show_text(setting(Message)) on [ screen ]
        call sprocket.show_text(greeting) on [ screen ]
        call sprocket.show_text(greeting + ""!"") on [ screen ]
        abort saying ""Stop""
        abort saying setting(Message)
        abort saying greeting
        abort saying greeting + ""!""
        wait 1s
        wait setting(Delay)
        wait pause
        wait pause * 2
        set count to 5
        set count to setting(Limit)
        set count to other
        set count to other + 1
        set busy to on
        run 1
        if all sprocket.status on [ door ] == closed then {
        }
        if busy == on then {
        }
        if count >= 3 then {
        }
        if count >= setting(Limit) then {
        }
        if count >= other then {
        }
        if count >= other + 1 then {
        }
        if sum sprocket.amount_held(""Ingot/Iron"") on [ source ] >= 1000 then {
        }
    }
}

instance 1 of Walk {
    button = [ sprocket.toolbar(1, 1, 1) on [ panel1 ] ]
    door = [ door1 ]
    lamp = [ lamp1 ]
    piston = [ piston1 ]
    source = [ sprocket.get_inventory(1) on [ cargo1 ] ]
    target = [ sprocket.get_inventory(1) on [ refinery1 ] ]
    screen = [ sprocket.get_screen(1) on [ screen1 ] ]
}
";

    static Rig Blocks()
    {
        var rig = new Rig();
        rig.Door(2, "Door");
        rig.Light(3, "Lamp");
        rig.Piston(4, "Piston");
        rig.Cargo(5, "Source");
        rig.Refinery(7, "Refinery");
        rig.TextPanel(8, "Screen");
        rig.Panel(9, "Panel");
        return rig;
    }

    /// <summary>One press: the sentence, the part pressed, and what it opened.</summary>
    sealed class Press
    {
        public Press(string sentence, string part, string kind, string from, string opened)
        {
            From = from;
            Sentence = sentence;
            Part = part;
            Kind = kind;
            Opened = opened;
        }

        public string Sentence { get; }
        public string Part { get; }
        public string Kind { get; }
        public string From { get; }
        public string Opened { get; }
    }

    static Screen OpenOn(bool steps)
    {
        var screen = Screen.Holding(Program, Blocks());
        var editor = screen.Editor;
        var system = editor.Program.Systems[0];
        system.Enabled = false;
        editor.Program.Edited();
        editor.Push(steps ? new SequencePage(editor, system.Sequences[0]) : new LogicSystemPage(editor, system));
        return screen.Run(5);
    }

    static string KindOf(SentenceSlot slot)
    {
        var kind = slot.GetType().Name;
        foreach (ArgumentRole role in Enum.GetValues(typeof(ArgumentRole)))
        {
            if (slot.Says(role))
                return kind + " (" + role + ")";
        }

        return kind;
    }

    /// <summary>Where the value a part says comes from: its own, a setting, a state alone or an expression; empty for a part that is no value.</summary>
    static string SourceOf(SentenceSlot slot)
    {
        var duration = slot as DurationSlot;
        if (duration != null)
            return duration.Setting.Length > 0 ? "setting" : duration.Expression.Length == 0 ? "own" : duration.Expression.Contains(" ") ? "expression" : "state";

        if (slot is SystemStateSlot)
            return slot.Says(ArgumentRole.NewValue) || slot.Says(ArgumentRole.Checked) ? "state" : "";

        var values = slot as ArgumentsSlot;
        if (values == null || values.Arguments.Count != 1)
            return "";

        var value = values.Arguments[0];
        if (value.IsSetting)
            return "setting";

        if (!value.IsExpression)
            return values.Pieces != null ? "expression" : "own";

        return SettingSources.Taken(value).Length > 0 ? "state" : "expression";
    }

    static string What(SprocketEditor editor, EditorPage before, int panels)
    {
        if (!ReferenceEquals(editor.Current, before))
        {
            var pick = editor.Current as PickPage;
            var page = pick != null ? "picker on " + pick.OpensOn : "page " + editor.Current.GetType().Name;
            return editor.Screen.Answers.Count > 0 ? page + ", under the menu: " + string.Join(" / ", editor.Screen.Answers.Where(answer => answer.Text.Length > 0).Select(answer => answer.Text)) : page;
        }

        if (editor.Panels.Count > panels)
            return "panel " + editor.Panels.Topmost()!.GetType().Name;

        if (editor.Screen.Answers.Count > 0)
            return "menu: " + string.Join(" / ", editor.Screen.Answers.Where(answer => answer.Text.Length > 0).Select(answer => answer.Text));

        return "nothing";
    }

    static List<Press> Walk()
    {
        var presses = new List<Press>();

        var count = OpenOn(true).Editor.StepRows().Count;
        for (var r = 0; r < count; r++)
        {
            var parts = OpenOn(true).Editor.StepRows()[r].Slots.Count;
            for (var s = 0; s < parts; s++)
            {
                var screen = OpenOn(true);
                var editor = screen.Editor;
                var row = editor.StepRows()[r];
                var slot = row.Slots[s];
                if (slot.Opens == null)
                    continue;

                var sentence = editor.Says(row);
                var before = editor.Current;
                var panels = editor.Panels.Count;
                slot.Opens.Execute();
                screen.Run(3);
                presses.Add(new Press("step: " + sentence, SentenceText.InStep(editor.World, slot), KindOf(slot), SourceOf(slot), What(editor, before, panels)));
            }
        }

        var triggers = OpenOn(false).Editor.Triggers().Count;
        for (var t = 0; t < triggers; t++)
        {
            var parts = OpenOn(false).Editor.Triggers()[t].Starts.Count;
            for (var s = 0; s < parts; s++)
            {
                var screen = OpenOn(false);
                var editor = screen.Editor;
                var slot = editor.Triggers()[t].Starts[s];
                if (slot.Opens == null)
                    continue;

                var sentence = editor.Says(t);
                var before = editor.Current;
                var panels = editor.Panels.Count;
                slot.Opens.Execute();
                screen.Run(3);
                presses.Add(new Press("trigger: " + sentence, SentenceText.InTrigger(editor.World, slot), KindOf(slot), SourceOf(slot), What(editor, before, panels)));
            }
        }

        return presses;
    }

    // Walked once for every rule: each press starts from a fresh editor, so the walk takes seconds.
    static readonly Lazy<List<Press>> Presses = new Lazy<List<Press>>(Walked);

    static List<Press> Walked()
    {
        var presses = Walk();
        var map = new System.Text.StringBuilder("| Sentence | Part | Kind | From | Opens |\n|---|---|---|---|---|\n");
        foreach (var press in presses)
            map.Append($"| {press.Sentence} | {press.Part} | {press.Kind} | {press.From} | {press.Opened} |\n");
        System.IO.File.WriteAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "press-map.md"), map.ToString());
        return presses;
    }

    /// <summary>The kind of editor a press opened, without what it offers: a picker, a panel by its type, a menu, a page by its type.</summary>
    static string Editor(Press press)
    {
        var opened = press.Opened;
        if (opened.StartsWith("menu", StringComparison.Ordinal))
            return "menu";

        return opened.StartsWith("picker", StringComparison.Ordinal) ? "picker" : opened;
    }

    static string Listed(IEnumerable<Press> presses) =>
        string.Join("\n", presses.Select(press => $"{press.Sentence} | {press.Part} | {press.Kind} | {press.Opened}"));

    /// <summary>Every part of every kind of sentence opens something.</summary>
    [Fact]
    public void EveryPartOpensSomething()
    {
        var idle = Presses.Value.Where(press => press.Opened == "nothing").ToList();

        Assert.True(idle.Count == 0, "These open nothing:\n" + Listed(idle));
    }

    /// <summary>A value opens only its own editor, never the picker of the whole step, trigger or test.</summary>
    [Fact]
    public void AValueOpensOnlyItsOwnEditor()
    {
        var wide = Presses.Value.Where(press => press.Kind.StartsWith(nameof(ArgumentsSlot), StringComparison.Ordinal) && Editor(press) == "picker").ToList();

        Assert.True(wide.Count == 0, "These values open the whole picker:\n" + Listed(wide));
    }

    /// <summary>A member opens the picker on what is done or happens, and the blocks it is done to open it on the blocks at once, with no menu standing.</summary>
    [Fact]
    public void AMemberAndItsBlocksOpenOnePicker()
    {
        var members = Presses.Value.Where(press => press.Kind == nameof(ActionSlot) || press.Kind == nameof(EventSlot)).ToList();
        var blocks = Presses.Value.Where(press => press.Kind == nameof(EntitiesSlot)).ToList();

        var astray = members.Where(press => press.Opened != "picker on " + OpeningColumn.What)
            .Concat(blocks.Where(press => press.Opened != "picker on " + OpeningColumn.Blocks && press.Opened != "picker on " + OpeningColumn.Target)).ToList();

        Assert.NotEmpty(members);
        Assert.NotEmpty(blocks);
        Assert.True(astray.Count == 0, "These open elsewhere:\n" + Listed(astray));
    }

    /// <summary>A part, a value of one kind saying one thing, opens one kind of editor in every kind of sentence.</summary>
    [Fact]
    public void TheSamePartOpensTheSameEditorEverywhere()
    {
        var split = Presses.Value.GroupBy(press => press.Part + " | " + press.Kind.Split(' ')[0])
            .Where(same => same.Select(Editor).Distinct().Count() > 1).SelectMany(same => same).ToList();

        Assert.True(split.Count == 0, "These open different editors:\n" + Listed(split));
    }

    /// <summary>The presses of values that come from <paramref name="from" /> that did not open what <paramref name="opens" /> accepts.</summary>
    static List<Press> Astray(string from, Func<string, bool> opens) =>
        Presses.Value.Where(press => press.From == from && !opens(press.Opened)).ToList();

    /// <summary>A value a setting gives offers the other settings of its type, and a new one, at once.</summary>
    [Fact]
    public void AValueFromASettingOffersTheSettings()
    {
        var seen = Presses.Value.Any(press => press.From == "setting");
        Assert.True(seen, "No value from a setting was pressed.");
        var astray = Astray("setting", opened => opened.StartsWith("menu:", StringComparison.Ordinal) && opened.Contains("New setting…"));

        Assert.True(astray.Count == 0, "These open something else:\n" + Listed(astray));
    }

    /// <summary>A value a state alone gives offers the other states of its type, and a new one, at once.</summary>
    [Fact]
    public void AValueFromAStateOffersTheStates()
    {
        var seen = Presses.Value.Any(press => press.From == "state");
        Assert.True(seen, "No value from a state was pressed.");
        var astray = Astray("state", opened => opened.StartsWith("menu:", StringComparison.Ordinal) && opened.Contains("New state…"));

        Assert.True(astray.Count == 0, "These open something else:\n" + Listed(astray));
    }

    /// <summary>A value an expression gives opens the page the expression is built on, at once.</summary>
    [Fact]
    public void AValueFromAnExpressionOpensItsPage()
    {
        var seen = Presses.Value.Any(press => press.From == "expression");
        Assert.True(seen, "No value from a expression was pressed.");
        var astray = Astray("expression", opened => opened == "page ExpressionPage");

        Assert.True(astray.Count == 0, "These open something else:\n" + Listed(astray));
    }
}
