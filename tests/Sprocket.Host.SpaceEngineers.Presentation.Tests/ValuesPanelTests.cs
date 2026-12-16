using System.Globalization;
using Sprocket.Host.SpaceEngineers.Features.Sequences;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Lumel.Text;
using VRage.Input;
using Sprocket.Sim.Machine;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>
/// The values a step gives are changed in a panel hanging from the part of its line that says them, where the selector
/// would only ask them again.
/// </summary>
/// <remarks>Done or Enter keeps what the panel says, as one change, once the block takes it; Escape or a press anywhere else leaves the step as it was.</remarks>
public class ValuesPanelTests
{
    /// <summary>Pressing a step's value opens its panel on what the step gives, and Enter keeps a new value there as one change.</summary>
    [Fact]
    public void AStepsValueIsChangedInItsPanel()
    {
        var screen = Falloff();
        PressValue(screen);

        var giving = Assert.IsType<SequencePage>(screen.Editor.Current).Giving;
        Assert.NotNull(giving);
        Assert.Equal("2.0", giving.Form.Fields[0].Text);
        Type(screen, "1.5");
        screen.Scene.Key(MyKeys.Enter, false, false);
        screen.Run(2);

        Assert.Null(Page(screen).Giving);
        var act = Step(screen);
        Assert.Equal(1.5, Assert.Single(act.Arguments).Number);
        Assert.Equal("Falloff", act.ActionId);
        Assert.True(act.Sets);
        Assert.Single(screen.Editor.Program.Sequences[0].Steps);

        screen.Editor.Undo(screen.Editor.Program.Systems[0], screen.Editor.Program.Sequences[0]);
        Assert.Equal(2, Assert.Single(Step(screen).Arguments).Integer);
    }

    /// <summary>A value the block refuses keeps the panel open, saying why, and the step keeps what it gave.</summary>
    [Fact]
    public void AValueTheBlockRefusesIsNotTaken()
    {
        var screen = Falloff();
        PressValue(screen);

        Type(screen, "5");
        screen.Scene.Key(MyKeys.Enter, false, false);
        screen.Run(2);

        var giving = Page(screen).Giving;
        Assert.NotNull(giving);
        Assert.Equal("This value is 5, but Falloff can only hold a value between 0 and 2. You can give a value within that.", giving.Why);
        Assert.Equal(2, Assert.Single(Step(screen).Arguments).Integer);
    }

    /// <summary>Escape puts the panel away and leaves the step as it was.</summary>
    [Fact]
    public void EscapeLeavesTheStepAsItWas()
    {
        var screen = Falloff();
        PressValue(screen);

        Type(screen, "1");
        screen.Scene.Key(MyKeys.Escape, false, false);
        screen.Run(2);

        Assert.Null(Page(screen).Giving);
        Assert.Equal(2, Assert.Single(Step(screen).Arguments).Integer);
    }

    /// <summary>What an if compares a number with is changed in a panel under it, as one change.</summary>
    [Fact]
    public void WhatAnIfComparesWithIsChangedInItsPanel()
    {
        var screen = Screen.Fresh();
        screen.Editor.NewButtonSystem("Airlock");
        screen.Run(2);
        screen.Editor.PressAdd(SentenceText.IfWord);
        screen.Editor.PressBlock("Airlock Light");
        screen.Editor.PressChoice("falloff");
        screen.Editor.Typed("below 1");
        screen.Run(2);

        var sequence = screen.Editor.Program.Sequences[0];
        var opens = sequence.Steps.OfType<If>().Single();
        Assert.Equal(1, opens.Compared.Value.Integer);
        screen.Editor.StepRows()[sequence.Steps.IndexOf(opens)].Slots.OfType<ArgumentsSlot>()
            .Single(part => part.Holds == ArgumentRole.Checked).Opens!.Execute();
        screen.Run(2);

        var giving = Page(screen).Giving;
        Assert.NotNull(giving);
        giving.Form.Fields[0].Text = "1.5";
        giving.Done();
        screen.Run(2);

        Assert.Null(Page(screen).Giving);
        var now = sequence.Steps.OfType<If>().Single();
        Assert.Equal(1.5, now.Compared.Value.Number);
        Assert.Equal(Relation.Below, now.Compared.Relation);
    }

    /// <summary>
    /// A value chosen among a few words, a switch's on, off and toggle, is offered in a menu under its part as a state's
    /// values are, the one it holds marked; toggle makes the step the game's toggle, as one change. The link at the part's end
    /// offers the sources a flag takes, a fixed value first and marked.
    /// </summary>
    [Fact]
    public void ASwitchsValueIsChosenFromAMenuUnderIt()
    {
        var screen = Screen.Fresh();
        screen.Editor.NewButtonSystem("Airlock");
        screen.Run(2);
        screen.Editor.PressAdd("task");
        screen.Editor.PressBlock("Airlock Light");
        screen.Editor.PressChoice("power");
        screen.Run(2);
        screen.Do("press", "on");
        screen.Editor.PressPrimary();
        screen.Run(2);
        var power = Step(screen).ActionId;

        // Pressed where it stands, as a person presses it, so the menu hangs under it.
        var row = screen.Editor.StepRows()[0];
        var at = row.ChipOf(row.Slots.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.NewValue))!.Bounds.Center;
        screen.Do(at.X.ToString(CultureInfo.InvariantCulture), at.Y.ToString(CultureInfo.InvariantCulture));
        screen.Run(2);
        Assert.Null(Page(screen).Giving);
        var texts = screen.Editor.Texts;
        Assert.Equal(new[] { "on", "off", "toggle" },
            screen.Editor.Screen.Answers.Select(answer => answer.Text).ToArray());
        Assert.Equal("on", screen.Editor.Screen.Default!.Text);

        screen.Editor.PressAnswer("toggle");
        screen.Run(2);
        var step = Step(screen);
        Assert.Equal(ReachKind.Action, step.Form);
        Assert.Equal(power, Vocabulary.Flipped(screen.Editor.World, screen.Editor.Blocks(screen.Editor.Program.Systems[0], step.Targets), step.Key)?.Id);
        Assert.Empty(step.Arguments);

        screen.Editor.Undo(screen.Editor.Program.Systems[0], screen.Editor.Program.Sequences[0]);
        Assert.Equal(ReachKind.Value, Step(screen).Form);
        Assert.True(Assert.Single(Step(screen).Arguments).Flag);

        screen.Run(2);
        row = screen.Editor.StepRows()[0];
        var link = Assert.IsType<Chip>(row.ChipOf(row.Slots.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.NewValue))).End.Bounds.Center;
        screen.Do(link.X.ToString(CultureInfo.InvariantCulture), link.Y.ToString(CultureInfo.InvariantCulture));
        screen.Run(2);
        Assert.Equal(new[] { texts.ValueFixed, texts.ValueSetting, texts.ValueState, texts.ValueExpression },
            screen.Editor.Screen.Answers.Select(answer => answer.Text).ToArray());
        Assert.Equal(texts.ValueFixed, screen.Editor.Screen.Default!.Text);
    }

    /// <summary>
    /// A value's mark offers a fixed value, a setting and an expression, the settings holding what it takes and a new setting in a menu of their own; a setting chosen stands in the
    /// value's place, and Enter keeps the step giving the setting, as one change.
    /// </summary>
    [Fact]
    public void AValuesMarkChoosesASettingToStandInItsPlace()
    {
        var sim = Arm(out var system, out var sequence);
        var page = Assert.IsType<SequencePage>(sim.Editor.Current);
        var form = page.Giving!.Form;
        form.MarkOf(0)!.Command!.Execute();
        sim.Tick();
        var texts = sim.Editor.Texts;
        var answers = sim.Editor.Screen.Answers;
        Assert.Equal(new[] { texts.ValueFixed, texts.ValueSetting, texts.ValueState, texts.ValueExpression }, answers.Select(answer => answer.Text).ToArray());
        var settings = answers[1].Within;
        Assert.Equal(3, settings.Count);
        Assert.StartsWith("Reach", settings[0].Text);
        Assert.True(settings[1].IsRule, "a new setting stands apart from the settings there are, after a line");
        Assert.Equal(texts.ValueNewSetting, settings[2].Text);

        sim.Editor.PressAnswer(settings[0].Text);
        sim.Tick();
        Assert.NotNull(page.Giving);
        Assert.Equal("Reach", form.SettingAt(0));

        page.Giving!.Done();
        sim.Tick();
        var act = Assert.IsType<Act>(Assert.Single(sequence.Steps));
        Assert.True(act.Arguments[0].IsSetting);
        Assert.Equal("Reach", act.Arguments[0].Text);

        sim.Editor.Undo(system, sequence);
        Assert.False(Assert.IsType<Act>(Assert.Single(sequence.Steps)).Arguments[0].IsSetting);
    }

    /// <summary>
    /// The arm's blueprint, its step moving the piston to <paramref name="moves" />, with a real setting and a text one, its page
    /// open on the step's values panel.
    /// </summary>
    internal static Simulation Arm(out AutomationSystem system, out Sequence sequence, string moves = "10")
    {
        var sim = Simulation.Fresh();
        sim.Machine.Piston(50, "Arm Piston");
        sim.Tick();
        var program = "sprocket 3\n\n"
            + "let 'Arm Piston' = block 'ExtendedPistonBase/LargePistonBase' [ 50, [ (50 0 0) ], \"Arm Piston\" ]\n\n"
            + "system blueprint \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as Malware.Arm\n{\n"
            + "    required slot arm expects ExtendedPistonBase\n"
            + "    optional slot Reach expects real = 5\n"
            + "    optional slot Label expects text = \"x\"\n\n"
            + "    sequence 1 {\n        call sprocket.move_to(" + moves + ", 0.3) on [ arm ]\n    }\n}\n\n"
            + "instance 1 of \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as 'Installation 1' {\n    arm = [ 'Arm Piston' ]\n}\n";
        Assert.Equal("", Framework.Language.Reading.ProgramReader.Load(program, sim.Editor.Program, sim.World.Values));
        system = sim.Editor.Program.Systems[0];
        sequence = system.Sequences[0];
        system.Enabled = false;
        sim.Editor.Program.Edited();
        sim.Editor.Invalidate();
        sim.Tick();
        sim.Editor.Push(new SequencePage(sim.Editor, sequence));
        for (var i = 0; i < 5; i++)
            sim.Tick();

        sim.Editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().First().Opens!.Execute();
        sim.Tick();
        return sim;
    }

    /// <summary>New setting… asks for the setting in a panel of its own, which makes it, as one change, and has it give the value.</summary>
    [Fact]
    public void ANewSettingIsMadeToStandInForTheValue()
    {
        var sim = Arm(out var system, out _);
        var page = Assert.IsType<SequencePage>(sim.Editor.Current);
        var form = page.Giving!.Form;
        form.MarkOf(0)!.Command!.Execute();
        sim.Tick();
        sim.Editor.PressAnswer(sim.Editor.Texts.ValueNewSetting);
        sim.Tick();

        var making = page.Giving!.Making;
        Assert.NotNull(making);
        Assert.Equal(3, making.Form.Count);
        making.Done();
        sim.Tick();

        var made = system.FindPart(sim.Editor.Texts.SettingNumbered);
        Assert.NotNull(made);
        Assert.Equal("real", made.Setting);
        Assert.True(made.Optional);
        Assert.Equal(10, made.Default.Number);
        Assert.Equal(made.Id, form.SettingAt(0));
        Assert.NotNull(page.Giving);
    }

    /// <summary>
    /// Pressing a value a setting gives offers the other settings at once, and New setting… there starts the new setting's default
    /// at the value's own default, as it starts at the value under a fixed one, never at the setting's name, so Done makes it at once.
    /// </summary>
    [Fact]
    public void ANewSettingInPlaceOfASettingStartsAtThePlainDefault()
    {
        var sim = Arm(out var system, out var sequence, "setting(Reach)");
        var page = Assert.IsType<SequencePage>(sim.Editor.Current);
        Assert.Null(page.Giving);
        Assert.True(sim.Editor.HasAnswer("Reach"), "the other settings are not offered");

        sim.Editor.PressAnswer(sim.Editor.Texts.ValueNewSetting);
        sim.Tick();
        var making = Assert.IsAssignableFrom<ValuesQuestion>(sim.Editor.Panels.Topmost());
        Assert.DoesNotContain("Reach", making.Form.ValueAt(2));
        making.Done();
        sim.Tick();

        Assert.Equal("", making.Why);
        var made = system.FindPart(sim.Editor.Texts.SettingNumbered)!;
        var move = Assert.IsAssignableFrom<Act>(Assert.Single(sequence.Steps));
        Assert.True(move.Arguments[0].IsSetting);
        Assert.Equal(made.Id, move.Arguments[0].Text);
    }

    /// <summary>A new setting whose default is left empty is one every installation must choose.</summary>
    [Fact]
    public void ANewSettingWithNoDefaultIsRequired()
    {
        var sim = Arm(out var system, out _);
        var page = Assert.IsType<SequencePage>(sim.Editor.Current);
        page.Giving!.Form.MarkOf(0)!.Command!.Execute();
        sim.Tick();
        sim.Editor.PressAnswer(sim.Editor.Texts.ValueNewSetting);
        sim.Tick();

        var making = page.Giving!.Making!;
        making.Form.Fields[2].Text = "";
        making.Done();
        sim.Tick();

        var made = system.FindPart(sim.Editor.Texts.SettingNumbered);
        Assert.NotNull(made);
        Assert.False(made.Optional);
        Assert.False(made.HasDefault);
    }

    /// <summary>The link of a state's value offers the settings holding its type, each with its default; one chosen is set, as one change.</summary>
    [Fact]
    public void AStateIsSetToASettingOfItsType()
    {
        var sim = Simulation.Fresh();
        const string program = "sprocket 3\n\n"
            + "system blueprint \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as Malware.Hatch\n{\n"
            + "    optional slot Home expects side = outside\n"
            + "    optional slot Glow expects real = 1.5\n\n"
            + "    type side = inside | outside\n\n"
            + "    let where = inside\n\n"
            + "    sequence 1 {\n        set where to outside\n    }\n}\n";
        Assert.Equal("", Framework.Language.Reading.ProgramReader.Load(program, sim.Editor.Program, sim.World.Values));
        var system = sim.Editor.Program.Systems[0];
        var sequence = system.Sequences[0];
        system.Enabled = false;
        sim.Editor.Program.Edited();
        sim.Editor.Invalidate();
        sim.Tick();
        sim.Editor.Push(new SequencePage(sim.Editor, sequence));
        for (var i = 0; i < 5; i++)
            sim.Tick();

        sim.Editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.NewValue).Sources!.Execute();
        sim.Tick();
        var setting = sim.Editor.Screen.Answers.Single(answer => answer.Text == sim.Editor.Texts.ValueSetting);
        var answers = setting.Within.Select(answer => answer.Text).ToList();
        Assert.Contains(sim.Editor.Texts.ValueNewSetting, answers);
        var home = answers.Single(answer => answer.StartsWith("Home"));
        Assert.DoesNotContain(answers, answer => answer.StartsWith("Glow"));

        sim.Editor.PressAnswer(home);
        sim.Tick();
        var set = Assert.IsType<SetState>(Assert.Single(sequence.Steps));
        Assert.True(set.Value.IsSetting);
        Assert.Equal("Home", set.Value.Text);
        sim.Editor.Undo(system, sequence);
        Assert.Equal(Literal.Name("outside"), Assert.IsType<SetState>(Assert.Single(sequence.Steps)).Value);
    }

    /// <summary>A move whose speed is in total says so after the speed; one at each piston's speed says nothing more.</summary>
    [Fact]
    public void AMoveInTotalSaysSo()
    {
        var sim = Simulation.Fresh();
        sim.Machine.Piston(50, "Arm Piston");
        sim.Tick();
        const string program = "sprocket 1 alpha 27\n\n"
            + "let 'Arm Piston' = block 'ExtendedPistonBase/LargePistonBase' [ 50, [ (50 0 0) ], \"Arm Piston\" ]\n\n"
            + "system \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as Malware.Arm\n{\n"
            + "    sequence 1 {\n"
            + "        call sprocket.move_to(10, 0.3, total) on [ 'Arm Piston' ]\n"
            + "        call sprocket.move_to(10, 0.3) on [ 'Arm Piston' ]\n"
            + "    }\n"
            + "}\n";
        Assert.Equal("", Framework.Language.Reading.ProgramReader.Load(program, sim.Editor.Program, sim.World.Values));
        var system = sim.Editor.Program.Systems[0];
        system.Enabled = false;
        sim.Editor.Program.Edited();
        sim.Editor.Invalidate();
        sim.Tick();
        sim.Editor.Push(new SequencePage(sim.Editor, system.Sequences[0]));
        for (var i = 0; i < 5; i++)
            sim.Tick();

        Assert.EndsWith("at 0.3 m/s in total", sim.Editor.Reads(0));
        Assert.EndsWith("at 0.3 m/s", sim.Editor.Reads(1));
    }

    /// <summary>
    /// A move that leaves out whether its speed is each piston's stays without it through the panel: Done with nothing
    /// changed changes nothing, and a new speed is all that is written.
    /// </summary>
    [Fact]
    public void APanelWritesNoValueAStepLeftOut()
    {
        var sim = Simulation.Fresh();
        sim.Machine.Piston(50, "Arm Piston");
        sim.Tick();
        const string program = "sprocket 1 alpha 27\n\n"
            + "let 'Arm Piston' = block 'ExtendedPistonBase/LargePistonBase' [ 50, [ (50 0 0) ], \"Arm Piston\" ]\n\n"
            + "system \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as Malware.Arm\n{\n"
            + "    sequence 1 {\n"
            + "        call sprocket.move_to(10, 0.3) on [ 'Arm Piston' ]\n"
            + "    }\n"
            + "}\n";
        Assert.Equal("", Framework.Language.Reading.ProgramReader.Load(program, sim.Editor.Program, sim.World.Values));
        var system = sim.Editor.Program.Systems[0];
        system.Enabled = false;
        sim.Editor.Program.Edited();
        sim.Editor.Invalidate();
        sim.Tick();
        var sequence = system.Sequences[0];
        var page = new SequencePage(sim.Editor, sequence);
        sim.Editor.Push(page);
        for (var i = 0; i < 5; i++)
            sim.Tick();

        void Give(string? speed)
        {
            sim.Editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().First(part => part.Holds == ArgumentRole.Options).Opens!.Execute();
            sim.Tick();
            sim.Tick();
            var giving = page.Giving!;
            if (speed != null)
                giving.Form.Fields[1].Text = speed;
            giving.Done();
            sim.Tick();
            sim.Tick();
        }

        Give(null);
        var move = Assert.IsAssignableFrom<Act>(Assert.Single(sequence.Steps));
        Assert.Equal(2, move.Arguments.Count);
        Assert.False(sim.Editor.CanUndo(system, sequence), "Done with nothing changed made a change");

        Give("0.5");
        move = Assert.IsAssignableFrom<Act>(Assert.Single(sequence.Steps));
        Assert.Equal(2, move.Arguments.Count);
        Assert.Equal(0.5, move.Arguments[1].Real, 3);
    }

    /// <summary>
    /// Slots, chosen on a selector, and text written over several lines are given on a screen of their own, never in a panel; text a
    /// setting gives is given in the panel, as any value a setting gives.
    /// </summary>
    [Fact]
    public void ValuesChosenOnAScreenOfTheirOwnAreNotPanelled()
    {
        var none = new Literal[0];
        Assert.False(ValuesQuestion.Chooses(new[] { Field.Called("speed") }, none));
        Assert.True(ValuesQuestion.Chooses(new[] { Field.Called("speed"), Field.TakingSlots("doors", null!) }, none));
        Assert.True(ValuesQuestion.Chooses(new[] { new Field { Name = "text", Edits = FieldEditor.Lines } }, none));
        Assert.False(ValuesQuestion.Chooses(new[] { new Field { Name = "text", Edits = FieldEditor.Lines } }, new[] { Literal.Setting("Message") }));
    }

    /// <summary>Pressing how much a move takes gives its values in the panel, and the slots it moves to stay as they were.</summary>
    [Fact]
    public void AMovesValuesAreGivenInThePanelAndItsSlotsStay()
    {
        const string program = @"sprocket 3

let cargo1 = block 'CargoContainer/LargeBlockLargeContainer' [ 5, ""Cargo"" ]
let refinery1 = block 'Refinery/LargeRefinery' [ 7, ""Refinery"" ]

system blueprint ""4f739dd7-7258-4165-b562-d13b22f56316"" as Moving
{
    required slot source expects sprocket.inventory
    required slot target expects sprocket.inventory

    sequence 1 as Move {
        call sprocket.move_items([ target ], ""Ingot/Iron"", 100, 0) on [ source ]
    }
}

instance 1 of Moving {
    source = [ sprocket.get_inventory(1) on [ cargo1 ] ]
    target = [ sprocket.get_inventory(1) on [ refinery1 ] ]
}
";
        var rig = new Rig();
        rig.Cargo(5, "Cargo");
        rig.Refinery(7, "Refinery");
        var screen = Screen.Holding(program, rig);
        var editor = screen.Editor;
        var system = editor.Program.Systems[0];
        system.Enabled = false;
        editor.Program.Edited();
        var page = new SequencePage(editor, system.Sequences[0]);
        editor.Push(page);
        screen.Run(5);

        editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().First(part => part.Holds == ArgumentRole.Options).Opens!.Execute();
        screen.Run(2);
        var giving = page.Giving!;
        Assert.DoesNotContain(giving.Form.Fields, field => field is SlotsField);
        giving.Form.Fields[1].Text = "5";
        giving.Done();
        screen.Run(2);

        var move = Assert.IsAssignableFrom<Act>(Assert.Single(system.Sequences[0].Steps));
        Assert.Equal(new[] { "target" }, move.Arguments[0].Names);
        Assert.Equal("Ingot/Iron", move.Arguments[1].Text);
        Assert.Equal(5, move.Arguments[2].Number, 3);
    }

    /// <summary>
    /// The values a panel gives leave out the slots a step names and its advanced options, and are put back among them in
    /// their places; the panel of advanced options gives those alone.
    /// </summary>
    [Fact]
    public void APanelsValuesGoBackAmongTheSlotsAndAdvancedOptions()
    {
        var stuck = Field.Among("when stuck", new[] { "move on", "hold" }, new[] { "move on", "hold" });
        stuck.IsAdvanced = true;
        var fields = new[] { Field.TakingSlots("to", null!), Field.Called("item"), Field.Called("how much"), stuck };
        var given = new[] { Literal.Of("target"), Literal.Of("Ingot/Iron"), Literal.Of("100"), Literal.Name("move on") };
        var kept = new List<Field>();
        var keptGiven = new List<Literal>();

        ValuesQuestion.Apart(fields, given, ValuesQuestion.Values, kept, keptGiven);
        var together = ValuesQuestion.Together(fields, given, ValuesQuestion.Values, new[] { Literal.Of("Ore/Stone"), Literal.Of("5") });

        Assert.Equal(new[] { "item", "how much" }, kept.Select(field => field.Name));
        Assert.Equal(new[] { "Ingot/Iron", "100" }, keptGiven.Select(value => value.Text));
        Assert.Equal(new[] { "target", "Ore/Stone", "5", "move on" }, together.Select(value => value.Text));

        var advanced = new List<Field>();
        ValuesQuestion.Apart(fields, given, ValuesQuestion.Advanced, advanced, new List<Literal>());
        var held = ValuesQuestion.Together(fields, given, ValuesQuestion.Advanced, new[] { Literal.Name("hold") });

        Assert.Equal(new[] { "when stuck" }, advanced.Select(field => field.Name));
        Assert.Equal(new[] { "target", "Ingot/Iron", "100", "hold" }, held.Select(value => value.Text));
    }

    /// <summary>A sequence whose one step sets the airlock light's falloff to 2, shown on its page.</summary>
    static Screen Falloff()
    {
        var screen = Screen.Fresh();
        screen.Editor.NewButtonSystem("Airlock");
        screen.Run(2);
        screen.Editor.PressAdd("task");
        screen.Editor.PressBlock("Airlock Light");
        screen.Editor.PressChoice("falloff");
        screen.Editor.Typed("2");
        return screen.Run(2);
    }

    static SequencePage Page(Screen screen) => Assert.IsType<SequencePage>(screen.Editor.Current);

    static Act Step(Screen screen) => Assert.IsType<Act>(Assert.Single(screen.Editor.Program.Sequences[0].Steps));

    /// <summary>Presses the part of the step's line saying its value.</summary>
    static void PressValue(Screen screen)
    {
        screen.Editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().Single().Opens!.Execute();
        screen.Run(2);
    }

    /// <summary>Types <paramref name="words" /> over the value, which holds the keyboard as the panel opens.</summary>
    static void Type(Screen screen, string words)
    {
        var box = Assert.IsAssignableFrom<TextBox>(Page(screen).Giving!.Form.Fields[0].Keyboard);
        Assert.True(box.IsFocused);
        box.SelectAll();
        box.Insert(words);
    }
}
