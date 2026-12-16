using Sprocket.Host.SpaceEngineers.Features.Sequences;
using Sprocket.Host.SpaceEngineers.Framework.Game.Blocks;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Sim.Machine;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>
/// The power family as the picker and a step show it: a battery's members in Sprocket's words and a recharge that may move
/// on, a thruster's override and a jump drive's distance set by a step.
/// </summary>
public class PowerTests
{
    /// <summary>The picker lists a battery's toggles and charge mode in Sprocket's words, and leaves out what they stand for.</summary>
    [Fact]
    public void ABatteryIsListedInSprocketsWords()
    {
        var screen = OnABattery();

        foreach (var words in new[] { "recharge", "toggle recharge", "toggle discharge", "charge mode" })
            Assert.True(screen.Shows(words), "the battery does not offer \"" + words + "\"");

        Assert.False(screen.Shows("recharge on"), "the game's own recharge is listed beside Sprocket's");
        Assert.False(screen.Shows("enable auto"), "auto is listed beside charge mode");
    }

    /// <summary>A recharge told to move on is written so, and its sentence says it.</summary>
    [Fact]
    public void ARechargeThatMovesOnSaysSo()
    {
        var screen = OnABattery();
        screen.Editor.PressChoice("recharge");
        screen.Run(2);
        screen.Do("press", "\"move", "on\"");
        screen.Editor.PressPrimary();
        screen.Run(2);

        var act = screen.Editor.Program.Sequences.SelectMany(sequence => sequence.Steps).OfType<Act>()
            .Single(step => step.ActionId == Framework.Game.Blocks.Battery.Recharge);
        Assert.False(Assert.Single(act.Arguments).Flag);
        Assert.Contains(screen.Editor.StepRows(), row => screen.Editor.Says(row).EndsWith("and move on"));
    }

    /// <summary>A recharge left as it starts waits, and its sentence leaves the waiting unsaid.</summary>
    [Fact]
    public void ARechargeLeftAloneWaits()
    {
        var screen = OnABattery();
        screen.Editor.PressChoice("recharge");
        screen.Run(2);
        screen.Editor.PressPrimary();
        screen.Run(2);

        var act = screen.Editor.Program.Sequences.SelectMany(sequence => sequence.Steps).OfType<Act>()
            .Single(step => step.ActionId == Framework.Game.Blocks.Battery.Recharge);
        Assert.True(Assert.Single(act.Arguments).Flag);
        Assert.DoesNotContain(screen.Editor.StepRows(), row => screen.Editor.Says(row).EndsWith("and wait"));
    }

    /// <summary>
    /// Whether a recharge waits is an advanced option: said, it opens the panel of advanced options holding it alone, and its
    /// link offers the sources an on or off value has, a fixed value first, as any other option's does.
    /// </summary>
    [Fact]
    public void ARechargesWaitingOffersTheSourcesOfAnOnOrOff()
    {
        var screen = OnABattery();
        screen.Editor.PressChoice("recharge");
        screen.Run(2);
        screen.Do("press", "\"move", "on\"");
        screen.Editor.PressPrimary();
        screen.Run(2);

        var row = screen.Editor.StepRows().Single(step => screen.Editor.Reads(screen.Editor.StepRows().IndexOf(step)).Contains("move on"));
        var waits = row.Slots.OfType<Framework.Ui.Parts.ArgumentsSlot>().Single(part => part.Holds == Framework.Ui.Parts.ArgumentRole.Options);
        waits.Opens!.Execute();
        screen.Run(1);
        var page = Assert.IsType<SequencePage>(screen.Editor.Current);
        Assert.Single(page.Giving!.Form.Fields);

        page.Giving.Finish(true);
        screen.Run(1);
        waits.Sources!.Execute();
        screen.Run(1);
        Assert.Equal(new[] { screen.Editor.Texts.ValueFixed, screen.Editor.Texts.ValueSetting, screen.Editor.Texts.ValueState, screen.Editor.Texts.ValueExpression }, screen.Editor.Screen.Answers.Select(answer => answer.Text).ToArray());
    }

    /// <summary>
    /// A thruster's override is offered in percent, held to nought to a hundred, and set in Sprocket's namespace; the game's
    /// override in newtons, its setter and its steps are not listed.
    /// </summary>
    [Fact]
    public void AThrustersOverrideIsSetInPercent()
    {
        var screen = OnA(rig => rig.Thruster(30, "Main Thruster"), "Main Thruster");

        Assert.False(screen.Shows("thrust override"), "the game's override in newtons is listed beside Sprocket's");
        Assert.False(screen.Shows("set override"), "the game's setter is listed beside Sprocket's override");
        Assert.False(screen.Shows("increase thrust override"), "the game's step is listed beside Sprocket's override");

        screen.Editor.PressChoice("override");
        screen.Run(2);
        var field = Assert.Single(screen.Editor.Picking().Fields);
        Assert.Equal("override (0 - 100)", field.Label(new Texts()));
        Assert.Equal("This value is 101, but Override can only hold a value between 0 and 100. You can give a value within that.", field.Refuses(new Texts(), "Override", "101"));

        screen.Editor.Typed("40");
        screen.Run(2);

        var set = screen.Editor.Program.Sequences.SelectMany(sequence => sequence.Steps).OfType<Act>()
            .Single(step => step.ActionId == "override");
        Assert.Equal(BlockKinds.Own, set.Provider);
        Assert.Equal(40.0, Assert.Single(set.Arguments).Number);
    }

    /// <summary>A system with a step being added on the block <paramref name="name" /> that <paramref name="fit" /> puts on the rig, its members on screen.</summary>
    static Screen OnA(Action<Rig> fit, string name)
    {
        var rig = new Rig();
        rig.Panel(1, "Airlock Button");
        fit(rig);
        var screen = Screen.On(rig);
        screen.Editor.NewButtonSystem("Power");
        screen.Run(2);
        screen.Editor.PressAdd("task");
        screen.Editor.PressBlock(name);
        return screen.Run(2);
    }

    /// <summary>A system with a step being added on a battery, its members on screen.</summary>
    /// <remarks>A rig of its own, because the demonstration rig's battery is a plain block of the same definition.</remarks>
    static Screen OnABattery()
    {
        return OnA(rig => rig.Battery(30, "Main Battery"), "Main Battery");
    }
}
