using Sprocket.Host.SpaceEngineers.Features.Expressions;
using Sprocket.Host.SpaceEngineers.Features.Sequences;
using Sprocket.Host.SpaceEngineers.Features.States;
using Sprocket.Host.SpaceEngineers.Framework.Game.Blocks;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Lumel.Text;
using Sprocket.Sim.Machine;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>
/// Every place a value is given offers each source its kind can take under the value's mark: a fixed value, a setting where the
/// logic system is a blueprint, another state holding the same, and an expression.
/// </summary>
public class ValueSourceTests
{
    const string Blueprint = "sprocket 3\n\n"
        + "system blueprint \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as Malware.Hatch\n{\n"
        + "    optional slot Delay expects duration = 2s\n"
        + "    optional slot Glow expects real = 1.5\n\n"
        + "    let pause = 2s\n"
        + "    let rest = 1s\n"
        + "    let ready = off\n\n";

    /// <summary>
    /// A duration state's value on its row is sourced as a duration: its mark offers the settings holding a duration and none holding a
    /// number, a new setting is made to hold a duration, and an expression is built as one.
    /// </summary>
    [Fact]
    public void ADurationStatesValueIsSourcedAsADuration()
    {
        var screen = StateEditingTests.OnSequence(Blueprint + "    sequence 1 {\n        set pause to 3s\n    }\n}\n", out var sequence);
        var editor = screen.Editor;
        var giving = PressDuration(screen);

        giving.Panel.AskSource();
        screen.Run(1);
        var settings = editor.Screen.Answers.Single(answer => answer.Text == editor.Texts.ValueSetting).Within.Select(answer => answer.Text).ToList();
        Assert.Contains(settings, answer => answer.StartsWith("Delay"));
        Assert.DoesNotContain(settings, answer => answer.StartsWith("Glow"));

        editor.PressAnswer(editor.Texts.ValueNewSetting);
        screen.Run(1);
        var making = giving.Making!;
        making.Done();
        screen.Run(1);
        Assert.Equal("", making.Why);
        Assert.Equal("duration", sequence.System.FindPart(giving.Panel.Setting)!.Setting);

        giving.Panel.AskSource();
        screen.Run(1);
        editor.PressAnswer(editor.Texts.ValueFixed);
        screen.Run(1);
        giving.Panel.AskSource();
        screen.Run(1);
        editor.PressAnswer(editor.Texts.ValueExpression);
        screen.Run(2);
        var page = Assert.IsType<ExpressionPage>(editor.Current);
        Assert.True(page.Panel.Reads);
        Assert.Equal(ValueKind.Duration, page.Panel.Value.Kind);
    }

    /// <summary>A decimal state's value offers the whole-number states under A state, as a decimal option does, since a decimal takes an integer.</summary>
    [Fact]
    public void ADecimalStatesValueOffersTheWholeNumberStates()
    {
        var screen = StateEditingTests.OnSequence(Blueprint + "    let speed = 1.5\n    let count = 2\n\n    sequence 1 {\n        set speed to 2.5\n    }\n}\n", out _);
        var editor = screen.Editor;
        var giving = PressValue(screen);

        giving.Form.MarkOf(0)!.Command!.Execute();
        screen.Run(1);
        var states = editor.Screen.Answers.Single(answer => answer.Text == editor.Texts.ValueState).Within.Where(answer => answer.Mark == Symbols.State).ToList().Select(answer => answer.Text).ToList();
        Assert.Contains("count", states);
        Assert.DoesNotContain("pause", states);
    }

    /// <summary>New setting… in the menu of an on or off state's value's link asks for the setting in a panel, whose Done sets the state to it.</summary>
    [Fact]
    public void ANewSettingFromAFlagStatesLinkIsAskedForInAPanel()
    {
        var screen = StateEditingTests.OnSequence(Blueprint + "    sequence 1 {\n        set ready to on\n    }\n}\n", out var sequence);
        var editor = screen.Editor;
        editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.NewValue).Sources!.Execute();
        screen.Run(1);

        editor.PressAnswer(editor.Texts.ValueNewSetting);
        screen.Run(1);
        var making = Assert.IsType<SequencePage>(editor.Current).Giving;
        Assert.NotNull(making);
        making.Done();
        screen.Run(1);

        var set = Assert.IsType<SetState>(Assert.Single(sequence.Steps));
        Assert.True(set.Value.IsSetting);
        Assert.Equal("flag", sequence.System.FindPart(set.Value.Text)!.Setting);
    }

    /// <summary>
    /// A setting made under a value's mark in the selector is left out of the logic system when the selector is backed out of,
    /// as a state made there is.
    /// </summary>
    [Fact]
    public void ASettingMadeInASelectorBackedOutOfIsNotKept()
    {
        var screen = StateEditingTests.OnSequence(Blueprint + "    sequence 1 {\n    }\n}\n", out var sequence);
        var editor = screen.Editor;
        var system = sequence.System;
        var parts = system.Parts.Count;
        var before = system.Parts.Select(part => part.Id).ToList();
        editor.PressAdd(SentenceText.SetStateWords);
        screen.Run(1);
        editor.Pick().Stages[0].Entries().First(entry => entry.Text == "pause").Pick(Framework.Ui.Shell.HeldModifier.Alone, 1);
        screen.Run(1);
        var form = Assert.IsType<StatePage>(editor.Current).Form;

        form.MarkOf(form.Count - 1)!.Command!.Execute();
        screen.Run(1);
        editor.PressAnswer(editor.Texts.ValueNewSetting);
        screen.Run(2);
        var making = Assert.IsType<ValuesQuestion>(editor.Panels.Topmost());
        making.Done();
        screen.Run(2);
        Assert.Equal("", making.Why);
        var made = form.SettingAt(form.Count - 1);
        Assert.NotEqual("", made);
        Assert.DoesNotContain(made, before);
        Assert.Equal(parts, system.Parts.Count);

        editor.Leave();
        screen.Run(2);
        Assert.IsType<SequencePage>(editor.Current);
        Assert.Empty(sequence.Steps);
        Assert.Equal(parts, system.Parts.Count);
    }

    /// <summary>A setting made under a value's mark in the selector is made with the step Done adds, as one change, as a state made there is.</summary>
    [Fact]
    public void ASettingMadeInASelectorIsMadeWithItsStep()
    {
        var screen = StateEditingTests.OnSequence(Blueprint + "    sequence 1 {\n    }\n}\n", out var sequence);
        var editor = screen.Editor;
        var system = sequence.System;
        var parts = system.Parts.Count;
        editor.PressAdd(SentenceText.SetStateWords);
        screen.Run(1);
        editor.Pick().Stages[0].Entries().First(entry => entry.Text == "pause").Pick(Framework.Ui.Shell.HeldModifier.Alone, 1);
        screen.Run(1);
        var form = Assert.IsType<StatePage>(editor.Current).Form;
        form.MarkOf(form.Count - 1)!.Command!.Execute();
        screen.Run(1);
        editor.PressAnswer(editor.Texts.ValueNewSetting);
        screen.Run(2);
        Assert.IsType<ValuesQuestion>(editor.Panels.Topmost()).Done();
        screen.Run(2);
        var made = form.SettingAt(form.Count - 1);

        editor.PressPrimary();
        screen.Run(2);
        var set = Assert.IsType<SetState>(Assert.Single(sequence.Steps));
        Assert.Equal(made, set.Value.Text);
        Assert.NotNull(system.FindPart(made));

        editor.Undo(system, sequence);
        Assert.Empty(sequence.Steps);
        Assert.Equal(parts, system.Parts.Count);
    }

    /// <summary>The selector offers a choice state's value from a setting holding its type and from an expression, as its row does.</summary>
    [Fact]
    public void TheSelectorSourcesAChoiceAsItsRowDoes()
    {
        var screen = StateEditingTests.OnSequence(Choices + "    sequence 1 {\n    }\n}\n", out var sequence);
        var editor = screen.Editor;
        editor.PressAdd(SentenceText.SetStateWords);
        screen.Run(1);
        editor.Pick().Stages[0].Entries().First(entry => entry.Text == "where").Pick(Framework.Ui.Shell.HeldModifier.Alone, 1);
        screen.Run(1);
        var form = Assert.IsType<StatePage>(editor.Current).Form;

        form.MarkOf(form.Count - 1)!.Command!.Execute();
        screen.Run(1);
        Assert.Equal(new[] { editor.Texts.ValueFixed, editor.Texts.ValueSetting, editor.Texts.ValueState, editor.Texts.ValueExpression }, editor.Answers().ToArray());
        editor.PressAnswer("Home");
        screen.Run(1);
        editor.PressPrimary();
        screen.Run(2);

        var set = Assert.IsType<SetState>(Assert.Single(sequence.Steps));
        Assert.True(set.Value.IsSetting);
        Assert.Equal("Home", set.Value.Text);
    }

    /// <summary>The settings a value's mark offers each wear the setting mark, as the states it offers wear theirs.</summary>
    [Fact]
    public void TheSettingsOfferedWearTheSettingMark()
    {
        var screen = StateEditingTests.OnSequence(Blueprint + "    sequence 1 {\n        set pause to 3s\n    }\n}\n", out _);
        var editor = screen.Editor;
        PressDuration(screen).Panel.AskSource();
        screen.Run(1);

        var delay = editor.Screen.Answers.Single(answer => answer.Text == editor.Texts.ValueSetting).Within.First();
        Assert.Equal("Delay", delay.Text);
        Assert.Equal(Symbols.Setting, delay.Mark);
    }

    /// <summary>
    /// A setting giving one of several values of a step is said in a part of its own by name under the setting mark, with no
    /// pill, as a name alone in its part is.
    /// </summary>
    [Fact]
    public void ASettingAmongValuesIsSaidAsAName()
    {
        var sim = Arm("", "call sprocket.move_to(setting(Reach), 0.3) on [ arm ]", out _);
        var row = sim.Editor.StepRows()[0];
        var chip = Assert.IsType<Chip>(row.ChipOf(row.Slots.OfType<ArgumentsSlot>().First()));

        var name = Assert.Single(chip.Pieces.Children.OfType<MarkedName>());
        Assert.Equal("Reach", name.Name);
        Assert.Equal(Symbols.Setting, name.Mark);
        Assert.False(name.Pill);
    }

    /// <summary>
    /// A single on or off value offered as words under its part offers its words alone; its link offers a fixed value, then a
    /// setting, a state and an expression. A setting chosen there is given, and the setting a value holds is marked among the settings.
    /// </summary>
    [Fact]
    public void AnOnOrOffValueOffersItsWordsAndItsLinkEverySource()
    {
        var sim = Arm("", "call sprocket.move_to(10, 0.3) on [ arm ]", out var sequence);
        var editor = sim.Editor;
        var texts = editor.Texts;
        var field = Field.OneOf("Armed", Literal.Of(true).Said, Literal.Of(false).Said);
        field.Edits = FieldEditor.Chosen;
        Assert.True(ValuesQuestion.Offer(editor, new[] { field }, new[] { Literal.Of(true) }, _ => { }));
        Assert.Equal(new[] { "on", "off" }, editor.Answers().ToArray());

        var given = new List<Literal>();
        ValuesQuestion.Source(editor, sequence.System, new[] { field }, new[] { Literal.Of(true) }, field, () => null!,
            (values, _) => given.AddRange(values), _ => { });
        Assert.Equal(new[] { texts.ValueFixed, texts.ValueSetting, texts.ValueState, texts.ValueExpression }, editor.Answers().ToArray());
        editor.PressAnswer("Armed");
        Assert.Equal(Literal.Setting("Armed"), Assert.Single(given));

        ValuesQuestion.Source(editor, sequence.System, new[] { field }, new[] { Literal.Setting("Armed") }, field, () => null!, (_, _) => { }, _ => { });
        var armed = editor.Screen.Answers.Single(answer => answer.Text == texts.ValueSetting).Within.Single(answer => answer.Text == "Armed");
        Assert.Same(armed, editor.Screen.Default);
        Assert.Equal(Symbols.Setting, armed.Mark);
    }

    /// <summary>
    /// A block's switch, offering the game's toggle beside on and off, takes its value from elsewhere as a flag: the part saying
    /// it shows the link at its end while the logic system is edited, and none while it runs.
    /// </summary>
    [Fact]
    public void ASwitchsValueShowsItsLinkWhileEdited()
    {
        var sim = Arm("", "set sprocket.power on [ arm ] to on", out var sequence);
        Assert.True(NewValueChip(sim).End.IsVisible);

        sequence.System.Enabled = true;
        sim.Editor.Program.Edited();
        sim.Editor.Invalidate();
        sim.Tick();
        Assert.False(NewValueChip(sim).End.IsVisible);
    }

    /// <summary>
    /// A switch's value offers its words, the game's toggle among them, and its link what an on or off value's does: a fixed
    /// value, a setting, a state and an expression; a setting made where it says toggle starts as a flag, since no flag holds toggle.
    /// </summary>
    [Fact]
    public void ASwitchsValueOffersItsWordsAndItsLinkEverySource()
    {
        var sim = Arm("", "call sprocket.move_to(10, 0.3) on [ arm ]", out var sequence);
        var editor = sim.Editor;
        var texts = editor.Texts;
        var field = Field.OneOf("Lit", Literal.Of(true).Said, Literal.Of(false).Said, EntityAction.Toggle);
        field.Edits = FieldEditor.Chosen;
        Assert.True(ValuesQuestion.Offer(editor, new[] { field }, new[] { Literal.Name(EntityAction.Toggle) }, _ => { }));
        Assert.Equal(new[] { "on", "off", EntityAction.Toggle }, editor.Answers().ToArray());

        ValuesQuestion? making = null;
        ValuesQuestion.Source(editor, sequence.System, new[] { field }, new[] { Literal.Name(EntityAction.Toggle) }, field, () => null!,
            (_, _) => { }, made => making = made);
        Assert.Equal(new[] { texts.ValueFixed, texts.ValueSetting, texts.ValueState, texts.ValueExpression }, editor.Answers().ToArray());

        editor.PressAnswer(texts.ValueNewSetting);
        sim.Tick();
        var form = making!.Form;
        Assert.DoesNotContain(EntityAction.Toggle, Enumerable.Range(0, form.Count).Select(form.ValueAt));
        Assert.Equal(Literal.Of(false), SettingSources.Read("flag", EntityAction.Toggle));
    }

    /// <summary>
    /// An option saying how a step behaves, such as a piston move's speed split, what a stuck step does or what a step does with no
    /// answer, has no setting of its type.
    /// </summary>
    [Fact]
    public void AStepsOptionHasNoSettingOfItsType()
    {
        Assert.Null(SettingTypes.Of(PistonMove.Asked()));
        foreach (var type in new[] { ChoiceTypes.SpeedSplit, ChoiceTypes.WhenStuck, ChoiceTypes.NoAnswer })
        {
            var field = Field.Among("option", type.Choices, type.Choices);
            field.Entry = FieldInput.Name;
            field.Choices = type;
            Assert.Null(SettingTypes.Of(field));
        }
    }

    /// <summary>
    /// A value of one of the game's types, such as a door's status, offers its choices, and its link a setting and a state; a
    /// setting made there holds that type.
    /// </summary>
    [Fact]
    public void AGameTypesValueOffersASettingAndAState()
    {
        var sim = Arm("", "call sprocket.move_to(10, 0.3) on [ arm ]", out var sequence);
        var editor = sim.Editor;
        var texts = editor.Texts;
        var field = SettingPanel.DefaultField(texts, sequence.System, null, "sprocket.door_status", null, "Status", false);
        Assert.Equal("sprocket.door_status", SettingTypes.Of(field));
        Assert.True(ValuesQuestion.Offer(editor, new[] { field }, new[] { Literal.Name("closed") }, _ => { }));
        Assert.Equal(new[] { "open", "closed", "opening", "closing" }, editor.Answers().ToArray());

        ValuesQuestion? making = null;
        ValuesQuestion.Source(editor, sequence.System, new[] { field }, new[] { Literal.Name("closed") }, field, () => null!,
            (_, _) => { }, made => making = made);
        var answers = editor.Answers().ToArray();
        Assert.Contains(texts.ValueSetting, answers);
        Assert.Contains(texts.ValueState, answers);

        editor.PressAnswer(texts.ValueNewSetting);
        sim.Tick();
        var form = making!.Form;
        Assert.Contains(texts.HostTypeDoorStatus, Enumerable.Range(0, form.Count).Select(form.ValueAt));
    }

    /// <summary>An if testing an expression takes the flag it tests from elsewhere: the part saying it shows the link at its end.</summary>
    [Fact]
    public void AConditionsExpressionShowsItsLink()
    {
        var sim = Arm("    let cycling = off\n", "if all sprocket.position on [ arm ] > 1 and not cycling then {\n        }", out _);
        var row = sim.Editor.StepRows()[0];
        var condition = row.Slots.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.Checked);
        Assert.True(Assert.IsType<Chip>(row.ChipOf(condition)).End.IsVisible);
    }

    /// <summary>An abort saying nothing says "silently" where its message would stand, and shows the link a message shows there.</summary>
    [Fact]
    public void ASilentAbortShowsItsLink()
    {
        var sim = Arm("", "abort", out _);
        var row = sim.Editor.StepRows()[0];
        var silently = row.Slots.OfType<ArgumentsSlot>().Single();
        Assert.Equal(SentenceText.SilentlyWord, SentenceText.InStep(sim.Editor.World, silently));
        Assert.True(Assert.IsType<Chip>(row.ChipOf(silently)).End.IsVisible);
    }

    /// <summary>The chip of the part of the first step saying the new value it sets.</summary>
    static Chip NewValueChip(Simulation sim)
    {
        var row = sim.Editor.StepRows()[0];
        return Assert.IsType<Chip>(row.ChipOf(row.Slots.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.NewValue)));
    }

    /// <summary>
    /// A new every's rate has the mark a wait's duration has, offering a setting and an expression; a setting chosen stands in the
    /// duration's place, and the every made fires as often as it gives.
    /// </summary>
    [Fact]
    public void ANewEverysRateIsSourcedAsAWaitsDurationIs()
    {
        var screen = StateEditingTests.OnSystem(Blueprint + "    sequence 1 {\n    }\n}\n", out var system);
        var editor = screen.Editor;
        editor.PressStart("every");
        screen.Run(2);
        var rate = editor.TimerRate();

        Assert.True(rate.Mark.IsVisible, "the rate has no mark");
        rate.Mark.Command!.Execute();
        screen.Run(1);
        Assert.Equal(new[] { editor.Texts.ValueFixed, editor.Texts.ValueSetting, editor.Texts.ValueState, editor.Texts.ValueExpression }, editor.Answers().ToArray());
        editor.PressAnswer("Delay");
        screen.Run(1);
        Assert.Equal("Delay", rate.Setting);

        editor.PressPrimary();
        screen.Run(2);
        Assert.Equal("Delay", Assert.IsType<EveryTrigger>(Assert.Single(system.Triggers)).IntervalSetting);
    }

    /// <summary>The selector's value for a duration state stands empty until it is given, and Done waits for it, as the row's panel refuses an empty one.</summary>
    [Fact]
    public void TheSelectorWaitsForADurationStatesValue()
    {
        var screen = StateEditingTests.OnSequence(Blueprint + "    sequence 1 {\n    }\n}\n", out _);
        var editor = screen.Editor;
        editor.PressAdd(SentenceText.SetStateWords);
        screen.Run(1);
        editor.Pick().Stages[0].Entries().First(entry => entry.Text == "pause").Pick(Framework.Ui.Shell.HeldModifier.Alone, 1);
        screen.Run(1);
        var page = Assert.IsType<StatePage>(editor.Current);

        Assert.Equal("", page.Form.ValueAt(page.Form.Count - 1));
        Assert.False(page.CanPrimary);
    }

    /// <summary>A wait's mark offers the states holding a duration; one chosen makes the wait last as long as it holds, saved and read back by name.</summary>
    [Fact]
    public void AWaitLastsAsLongAsAState()
    {
        var screen = StateEditingTests.OnSequence(Blueprint + "    sequence 1 {\n        wait 1s\n    }\n}\n", out var sequence);
        var editor = screen.Editor;
        editor.StepRows()[0].Slots.OfType<DurationSlot>().Single().Opens!.Execute();
        screen.Run(2);
        Assert.IsType<SequencePage>(editor.Current).Durations!.Mark.Command!.Execute();
        screen.Run(1);

        var states = editor.Screen.Answers.Single(answer => answer.Text == editor.Texts.ValueState).Within.Where(answer => answer.Mark == Symbols.State).ToList();
        Assert.Equal(new[] { "pause", "rest" }, states.Select(answer => answer.Text).ToArray());
        states[0].Command!.Execute();
        screen.Run(2);

        Assert.Equal("pause", Assert.IsType<StateOperand>(Assert.IsType<Wait>(Assert.Single(sequence.Steps)).Expression).Name);
        var read = Reread(screen, "wait pause\n");
        Assert.Equal("pause", Assert.IsType<StateOperand>(Assert.IsType<Wait>(read.Systems[0].Sequences[0].Steps[0]).Expression).Name);
    }

    /// <summary>
    /// The link at the end of a wait's part asks where its duration comes from, the fixed duration marked while it has one; a state
    /// chosen there makes the wait last as long as it holds, and the link asked again marks that state.
    /// </summary>
    [Fact]
    public void AWaitsLinkAsksWhereItsDurationComesFrom()
    {
        var screen = StateEditingTests.OnSequence(Blueprint + "    sequence 1 {\n        wait 1s\n    }\n}\n", out var sequence);
        var editor = screen.Editor;
        var texts = editor.Texts;
        var chip = Assert.IsType<Chip>(editor.StepRows()[0].ChipOf(editor.StepRows()[0].Slots.OfType<DurationSlot>().Single()));
        Assert.True(chip.End.IsVisible);
        chip.End.Command!.Execute();
        screen.Run(1);

        Assert.Same(editor.Screen.Answers.Single(answer => answer.Text == texts.ValueFixed), editor.Screen.Default);
        Assert.Contains(editor.Screen.Answers, answer => answer.Text == texts.ValueSetting);
        Assert.Contains(editor.Screen.Answers, answer => answer.Text == texts.ValueExpression);
        editor.Screen.Answers.Single(answer => answer.Text == texts.ValueState).Within.Single(answer => answer.Text == "pause").Command!.Execute();
        screen.Run(2);
        Assert.Equal("pause", Assert.IsType<StateOperand>(Assert.IsType<Wait>(Assert.Single(sequence.Steps)).Expression).Name);

        chip = Assert.IsType<Chip>(editor.StepRows()[0].ChipOf(editor.StepRows()[0].Slots.OfType<DurationSlot>().Single()));
        chip.End.Command!.Execute();
        screen.Run(1);
        var pause = editor.Screen.Answers.Single(answer => answer.Text == texts.ValueState).Within.Single(answer => answer.Text == "pause");
        Assert.Same(pause, editor.Screen.Default);
    }

    /// <summary>
    /// A wait lasting as long as a state, pressed, offers the states that hold a duration; a fixed value chosen under its link
    /// opens the panel its duration is given in, on the state's starting duration, and a duration given there takes the state's place.
    /// </summary>
    [Fact]
    public void AWaitLastingAsLongAsAStateOpensOnTheStatesDuration()
    {
        var screen = StateEditingTests.OnSequence(Blueprint + "    sequence 1 {\n        wait pause\n    }\n}\n", out var sequence);
        var editor = screen.Editor;
        var part = editor.StepRows()[0].Slots.OfType<DurationSlot>().Single();
        part.Opens!.Execute();
        screen.Run(2);
        Assert.Equal("pause", editor.Screen.Default!.Text);
        Assert.True(editor.HasAnswer(editor.Texts.ValueNewState), "the states are not offered");
        editor.Unask();

        part.Sources!.Execute();
        screen.Run(2);
        editor.PressAnswer(editor.Texts.ValueFixed);
        screen.Run(2);
        Assert.Equal(Duration.OfSeconds(2), Assert.IsType<SequencePage>(editor.Current).Durations!.Duration);

        editor.GiveDuration("3");
        screen.Run(2);
        var wait = Assert.IsType<Wait>(Assert.Single(sequence.Steps));
        Assert.Null(wait.Expression);
        Assert.Equal(Duration.OfSeconds(3), wait.Duration);
    }

    /// <summary>A wait in a logic system that is not a blueprint lasts as long as a state too, its mark offering the states but no setting.</summary>
    [Fact]
    public void AWaitInAPlainSystemLastsAsLongAsAState()
    {
        var screen = StateEditingTests.OnSequence("sprocket 3\n\nsystem \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as Airlock {\n"
            + "    let pause = 2s\n\n    sequence 1 {\n        wait 1s\n    }\n}\n", out var sequence);
        var editor = screen.Editor;
        editor.Program.Systems[0].IsBlueprint = false;
        editor.StepRows()[0].Slots.OfType<DurationSlot>().Single().Opens!.Execute();
        screen.Run(2);
        var mark = Assert.IsType<SequencePage>(editor.Current).Durations!.Mark;
        Assert.True(mark.IsVisible);
        mark.Command!.Execute();
        screen.Run(1);

        Assert.DoesNotContain(editor.Screen.Answers, answer => answer.Text == editor.Texts.ValueSetting);
        Assert.Contains(editor.Screen.Answers, answer => answer.Text == editor.Texts.ValueExpression);
        var states = editor.Screen.Answers.Single(answer => answer.Text == editor.Texts.ValueState).Within.Where(answer => answer.Mark == Symbols.State).ToList();
        states.Single(answer => answer.Text == "pause").Command!.Execute();
        screen.Run(2);

        Assert.Equal("pause", Assert.IsType<StateOperand>(Assert.IsType<Wait>(Assert.Single(sequence.Steps)).Expression).Name);
    }

    /// <summary>A wait in a logic system with no state holding a duration still offers a state, a new one, made at once and read by the wait.</summary>
    [Fact]
    public void AWaitMakesANewStateWhereNoneHoldsADuration()
    {
        var screen = StateEditingTests.OnSequence("sprocket 3\n\nsystem blueprint \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as Malware.Hatch\n{\n"
            + "    let ready = off\n\n    sequence 1 {\n        wait 1s\n    }\n}\n", out var sequence);
        var editor = screen.Editor;
        var system = sequence.System;
        editor.StepRows()[0].Slots.OfType<DurationSlot>().Single().Opens!.Execute();
        screen.Run(2);
        Assert.IsType<SequencePage>(editor.Current).Durations!.Mark.Command!.Execute();
        screen.Run(1);

        editor.PressAnswer(editor.Texts.ValueNewState);
        screen.Run(2);
        Assert.IsType<ValuesQuestion>(editor.Panels.Topmost()).Done();
        screen.Run(2);

        var made = Assert.Single(system.States, state => state.Name != "ready");
        Assert.Equal("duration", made.Type);
        Assert.Equal(made.Name, Assert.IsType<StateOperand>(Assert.IsType<Wait>(Assert.Single(sequence.Steps)).Expression).Name);
    }

    /// <summary>A state made under a value's mark in the selector is made with the step Done adds, as one change, and left out where the selector is backed out of.</summary>
    [Fact]
    public void AStateMadeInASelectorIsMadeWithItsStep()
    {
        var screen = StateEditingTests.OnSequence(Blueprint + "    sequence 1 {\n    }\n}\n", out var sequence);
        var editor = screen.Editor;
        var system = sequence.System;
        var states = system.States.Count;
        void MakeOne()
        {
            editor.PressAdd(SentenceText.SetStateWords);
            screen.Run(1);
            editor.Pick().Stages[0].Entries().First(entry => entry.Text == "pause").Pick(Framework.Ui.Shell.HeldModifier.Alone, 1);
            screen.Run(1);
            var form = Assert.IsType<StatePage>(editor.Current).Form;
            form.MarkOf(form.Count - 1)!.Command!.Execute();
            screen.Run(1);
            editor.PressAnswer(editor.Texts.ValueNewState);
            screen.Run(2);
            Assert.IsType<ValuesQuestion>(editor.Panels.Topmost()).Done();
            screen.Run(2);
            Assert.Equal(states, system.States.Count);
        }

        MakeOne();
        editor.Leave();
        screen.Run(2);
        Assert.Empty(sequence.Steps);
        Assert.Equal(states, system.States.Count);

        MakeOne();
        editor.PressPrimary();
        screen.Run(2);
        var set = Assert.IsType<SetState>(Assert.Single(sequence.Steps));
        var made = set.From;
        Assert.Equal("duration", system.FindState(made)!.Type);

        editor.Undo(system, sequence);
        Assert.Empty(sequence.Steps);
        Assert.Equal(states, system.States.Count);
    }

    /// <summary>
    /// The link of a wait lasting as long as a state asks at one press where its duration comes from, the state marked, and
    /// opens neither a panel nor the expression page; a fixed value chosen there opens the panel its duration is given in.
    /// </summary>
    [Fact]
    public void AWaitOnAStatesLinkAsksWhereItsDurationComesFrom()
    {
        var screen = StateEditingTests.OnSequence(Blueprint + "    sequence 1 {\n        wait pause\n    }\n}\n", out var sequence);
        var editor = screen.Editor;
        editor.StepRows()[0].Slots.OfType<DurationSlot>().Single().Sources!.Execute();
        screen.Run(1);

        var page = Assert.IsType<SequencePage>(editor.Current);
        Assert.Null(page.Durations);
        Assert.Equal(new[] { editor.Texts.ValueFixed, editor.Texts.ValueSetting, editor.Texts.ValueState, editor.Texts.ValueExpression }, editor.Answers().ToArray());
        Assert.Equal("pause", editor.Screen.Default!.Text);

        editor.PressAnswer(editor.Texts.ValueFixed);
        screen.Run(2);
        page.Durations!.Put(Duration.OfSeconds(4));
        Assert.IsType<DurationQuestion>(editor.Panels.Topmost()).Finish(false);
        screen.Run(2);

        var wait = Assert.IsType<Wait>(Assert.Single(sequence.Steps));
        Assert.Null(wait.Expression);
        Assert.Equal(4.0, wait.Duration.Seconds);
    }

    /// <summary>A state alone built for a wait on the expression page is saved and read back as that state.</summary>
    [Fact]
    public void AStateBuiltAloneForAWaitIsSavedAndReadBack()
    {
        var screen = StateEditingTests.OnSequence(Blueprint + "    sequence 1 {\n        wait 1s\n    }\n}\n", out var sequence);
        var editor = screen.Editor;
        editor.StepRows()[0].Slots.OfType<DurationSlot>().Single().Opens!.Execute();
        screen.Run(2);
        Assert.IsType<SequencePage>(editor.Current).Durations!.Mark.Command!.Execute();
        screen.Run(1);
        editor.PressAnswer(editor.Texts.ValueExpression);
        screen.Run(2);
        var draft = Assert.IsType<ExpressionPage>(editor.Current).Panel.Draft;
        draft.Replace(draft.Root, new DraftValue(new StateOperand("rest")));
        screen.Run(2);
        editor.PressPrimary();
        screen.Run(2);

        Assert.Equal("rest", Assert.IsType<StateOperand>(Assert.IsType<Wait>(Assert.Single(sequence.Steps)).Expression).Name);
        Reread(screen, "wait rest\n");
    }

    /// <summary>An every's rate on its row offers the states holding a duration; one chosen is how often it fires.</summary>
    [Fact]
    public void AnEverysRateTakesAState()
    {
        var screen = StateEditingTests.OnSystem(Blueprint + "    every 1s run 1\n\n    sequence 1 {\n    }\n}\n", out var system);
        var editor = screen.Editor;
        editor.Triggers()[0].Starts.OfType<DurationSlot>().Single().Opens!.Execute();
        screen.Run(2);
        editor.RateDurations().Mark.Command!.Execute();
        screen.Run(1);
        editor.PressAnswer("rest");
        screen.Run(2);

        Assert.Equal("rest", Assert.IsType<StateOperand>(Assert.IsType<EveryTrigger>(Assert.Single(system.Triggers)).IntervalExpression).Name);
        Reread(screen, "every rest run 1\n");
    }

    /// <summary>An abort's mark offers the states holding text; one chosen is what it says, saved and read back by name.</summary>
    [Fact]
    public void AnAbortSaysWhatAStateHolds()
    {
        var screen = StateEditingTests.OnSequence(Blueprint + "    let note = \"jammed\"\n\n    sequence 1 {\n        abort saying \"stuck\"\n    }\n}\n", out var sequence);
        var editor = screen.Editor;
        editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().First().Opens!.Execute();
        screen.Run(2);
        var form = Assert.IsType<SequencePage>(editor.Current).Aborting!;

        form.MarkOf(0)!.Command!.Execute();
        screen.Run(1);
        editor.PressAnswer("note");
        screen.Run(1);
        form.Parent!.Within().OfType<Lumel.Controls.Button>().Single(button => button.Text == editor.Texts.ChromeDone).Command!.Execute();
        screen.Run(2);

        Assert.Equal("note", Assert.IsType<StateOperand>(Assert.IsType<Abort>(Assert.Single(sequence.Steps)).Expression).Name);
        Reread(screen, "abort saying note\n");
    }

    /// <summary>An action's option offers the states holding what it takes; one chosen gives the option, saved and read back by name.</summary>
    [Fact]
    public void AnActionsOptionTakesAState()
    {
        var sim = Arm("    let reach = 4.0\n    let count = 2\n    let note = \"x\"\n", "call sprocket.move_to(10, 0.3) on [ arm ]", out var sequence);
        sim.Editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().First().Opens!.Execute();
        sim.Tick();
        var giving = Assert.IsType<SequencePage>(sim.Editor.Current).Giving!;

        giving.Form.MarkOf(0)!.Command!.Execute();
        sim.Tick();
        var states = sim.Editor.Screen.Answers.Single(answer => answer.Text == sim.Editor.Texts.ValueState).Within.Where(answer => answer.Mark == Symbols.State).ToList();
        Assert.Equal(new[] { "reach", "count" }, states.Select(answer => answer.Text).ToArray());
        states[0].Command!.Execute();
        sim.Tick();
        giving.Done();
        sim.Tick();

        var act = Assert.IsType<Act>(Assert.Single(sequence.Steps));
        Assert.Equal("reach", Assert.IsType<StateOperand>(act.Arguments[0].Tree).Name);
        var saved = Framework.Language.Writing.ProgramWriter.Save(sim.Editor.Program, sim.World.Values);
        Assert.Contains("call sprocket.move_to(reach, 0.3) on [ arm ]", saved);
        var read = new Automation();
        Assert.Equal("", Framework.Language.Reading.ProgramReader.Load(saved, read, sim.World.Values));
        Assert.Equal("reach", Assert.IsType<StateOperand>(Assert.IsType<Act>(read.Systems[0].Sequences[0].Steps[0]).Arguments[0].Tree).Name);
    }

    /// <summary>The selector's title says the state it sets, and the state its value is taken from, on their pills, as a sentence says them.</summary>
    [Fact]
    public void TheSelectorsTitleSaysItsNamesOnPills()
    {
        var screen = StateEditingTests.OnSequence(Blueprint + "    sequence 1 {\n    }\n}\n", out _);
        var editor = screen.Editor;
        editor.PressAdd(SentenceText.SetStateWords);
        screen.Run(1);
        editor.Pick().Stages[0].Entries().First(entry => entry.Text == "pause").Pick(Framework.Ui.Shell.HeldModifier.Alone, 1);
        screen.Run(1);
        var form = Assert.IsType<StatePage>(editor.Current).Form;
        form.MarkOf(form.Count - 1)!.Command!.Execute();
        screen.Run(1);
        editor.PressAnswer("rest");
        screen.Run(70);

        Assert.Equal("Set pause to rest", editor.Screen.Title());
        var names = screen.Scene.View.Within().OfType<Framework.Ui.Shell.HeadingRow>().Single().Within().OfType<MarkedName>().ToList();
        Assert.Equal(new[] { "pause", "rest" }, names.Select(name => name.Name).ToArray());
        Assert.All(names, name => Assert.Equal(Symbols.State, name.Mark));
        Assert.All(names, name => Assert.True(name.Pill));
    }

    /// <summary>A title that comes to say a name on its pill stands as tall as the plain title before it, so nothing under it moves.</summary>
    [Fact]
    public void ATitleGainingAPillKeepsItsHeight()
    {
        var screen = StateEditingTests.OnSequence(Blueprint + "    sequence 1 {\n    }\n}\n", out _);
        var editor = screen.Editor;
        editor.PressAdd(SentenceText.SetStateWords);
        screen.Run(3);
        var heading = screen.Scene.View.Within().OfType<Framework.Ui.Shell.HeadingRow>().Single();
        var plain = heading.Bounds.Height;

        editor.Pick().Stages[0].Entries().First(entry => entry.Text == editor.Texts.PickNewState).Pick(Framework.Ui.Shell.HeldModifier.Alone, 1);
        screen.Run(3);

        Assert.NotEmpty(heading.Within().OfType<MarkedName>());
        Assert.Equal(plain, heading.Bounds.Height);
    }

    /// <summary>The expression page built for a state's value says under its title the state it is for on its pill.</summary>
    [Fact]
    public void TheExpressionPagesSubtitleSaysTheStateOnItsPill()
    {
        var screen = StateEditingTests.OnSequence(Blueprint + "    sequence 1 {\n        set pause to 3s\n    }\n}\n", out _);
        var editor = screen.Editor;
        PressDuration(screen).Panel.AskSource();
        screen.Run(1);
        editor.PressAnswer(editor.Texts.ValueExpression);
        screen.Run(3);

        Assert.Equal("for pause", Assert.IsType<ExpressionPage>(editor.Current).Subtitle);
        var name = Assert.Single(screen.Scene.View.Within().OfType<SlotPieces>().Where(pieces => pieces.IsVisible && pieces.Within().OfType<Label>().Any(words => words.Text.StartsWith("for")))
            .SelectMany(pieces => pieces.Within().OfType<MarkedName>()));
        Assert.Equal("pause", name.Name);
        Assert.Equal(Symbols.State, name.Mark);
        Assert.True(name.Pill);
    }

    /// <summary>The subtitle of the expression page is split where its template places the value, though the name is also in the template's own words.</summary>
    [Fact]
    public void TheSubtitleSplitsWhereTheValueIsPlaced()
    {
        var screen = StateEditingTests.OnSequence(Blueprint + "    let fo = 2s\n\n    sequence 1 {\n        set fo to 3s\n    }\n}\n", out _);
        var editor = screen.Editor;
        PressDuration(screen).Panel.AskSource();
        screen.Run(1);
        editor.PressAnswer(editor.Texts.ValueExpression);
        screen.Run(3);

        var page = Assert.IsType<ExpressionPage>(editor.Current);
        Assert.Equal("for fo", page.Subtitle);
        var pieces = page.SubtitlePieces!;
        Assert.Equal(new[] { "for ", "fo" }, pieces.Select(piece => piece.Text).ToArray());
        Assert.Equal(Symbols.State, pieces[1].Mark);
    }

    /// <summary>The program as the screen's editor saves it, which says <paramref name="said" />, read back into a program of its own and saved the same.</summary>
    static Automation Reread(Screen screen, string said)
    {
        var saved = Framework.Language.Writing.ProgramWriter.Save(screen.Editor.Program, screen.Editor.World.Values);
        Assert.Contains(said, saved);
        var read = new Automation();
        Assert.Equal("", Framework.Language.Reading.ProgramReader.Load(saved, read, screen.Editor.World.Values));
        Assert.Equal(saved, Framework.Language.Writing.ProgramWriter.Save(read, screen.Editor.World.Values));
        return read;
    }

    /// <summary>The arm's blueprint holding <paramref name="states" />, its one sequence doing <paramref name="step" />, open on its page.</summary>
    static Simulation Arm(string states, string step, out Sequence sequence)
    {
        var sim = Simulation.Fresh();
        sim.Machine.Piston(50, "Arm Piston");
        sim.Tick();
        var program = "sprocket 3\n\n"
            + "let 'Arm Piston' = block 'ExtendedPistonBase/LargePistonBase' [ 50, [ (50 0 0) ], \"Arm Piston\" ]\n\n"
            + "system blueprint \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as Malware.Arm\n{\n"
            + "    required slot arm expects ExtendedPistonBase\n"
            + "    optional slot Reach expects real = 5\n"
            + "    optional slot Armed expects flag = off\n\n"
            + states + "\n"
            + "    sequence 1 {\n        " + step + "\n    }\n}\n\n"
            + "instance 1 of \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as 'Installation 1' {\n    arm = [ 'Arm Piston' ]\n}\n";
        Assert.Equal("", Framework.Language.Reading.ProgramReader.Load(program, sim.Editor.Program, sim.World.Values));
        var system = sim.Editor.Program.Systems[0];
        sequence = system.Sequences[0];
        system.Enabled = false;
        sim.Editor.Program.Edited();
        sim.Editor.Invalidate();
        sim.Tick();
        sim.Editor.Push(new SequencePage(sim.Editor, sequence));
        for (var i = 0; i < 5; i++)
            sim.Tick();

        return sim;
    }

    const string Choices = "sprocket 3\n\n"
        + "system blueprint \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as Malware.Hatch\n{\n"
        + "    optional slot Home expects side = outside\n\n"
        + "    type side = inside | outside\n\n"
        + "    let where = inside\n"
        + "    let there = outside\n\n";

    /// <summary>Expression… explains in its tip what an expression does, in the menu a value's mark opens and in the plus entry's submenu.</summary>
    [Fact]
    public void ExpressionSaysWhatItDoesInItsTip()
    {
        var screen = StateEditingTests.OnSequence(Choices + "    sequence 1 {\n    }\n}\n", out _);
        var editor = screen.Editor;
        var texts = editor.Texts;
        editor.PressAdd(SentenceText.SetStateWords);
        screen.Run(1);
        editor.Pick().Stages[0].Entries().First(entry => entry.Text == "where").Pick(Framework.Ui.Shell.HeldModifier.Alone, 1);
        screen.Run(1);
        var form = Assert.IsType<StatePage>(editor.Current).Form;
        var mark = ExpressionBuilderTests.Middle(form.MarkOf(form.Count - 1)!);
        screen.Do(ExpressionBuilderTests.Say(mark.X), ExpressionBuilderTests.Say(mark.Y), "tick", "2");

        var item = Target.Within(editor.Windows!.Top!).OfType<Lumel.Menus.MenuItem>().Single(entry => entry.Text == texts.ValueExpression);
        var at = ExpressionBuilderTests.Middle(item);
        screen.Do("move", ExpressionBuilderTests.Say(at.X), ExpressionBuilderTests.Say(at.Y), "tick", Styles.TipDelay.ToString());
        Assert.Same(item, screen.Scene.CodexTip!.Owner);
        Assert.Equal(texts.Codex.ValueExpressionAbout, screen.Scene.CodexTip.Page!.Text);

        var offered = Features.Selector.SourceSwitch.Options(texts, true, true, _ => null!, true).Single(option => option.Text == texts.ValueExpression);
        Assert.Equal(texts.Codex.ValueExpressionAbout, offered.About);
    }

    // Presses the value the first step sets a state holding a duration to, and returns the duration being given.
    static DurationQuestion PressDuration(Screen screen)
    {
        screen.Editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.NewValue).Opens!.Execute();
        screen.Run(1);
        return Assert.IsType<SequencePage>(screen.Editor.Current).StateDuration!;
    }

    /// <summary>Presses the part of the first step's row saying the value it sets, and returns the panel it opens.</summary>
    static ValuesQuestion PressValue(Screen screen)
    {
        screen.Editor.StepRows()[0].Slots.OfType<ArgumentsSlot>().Single(part => part.Holds == ArgumentRole.NewValue).Opens!.Execute();
        screen.Run(1);
        return Assert.IsType<SequencePage>(screen.Editor.Current).Giving!;
    }
}
