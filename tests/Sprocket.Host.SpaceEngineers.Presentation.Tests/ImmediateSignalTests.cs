using Sandbox.ModAPI;
using SpaceEngineers.Game.ModAPI;
using Sprocket.Host.SpaceEngineers.Features.LogicSystems;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Sprocket.Sim.Machine;
using Xunit;
using LandingGearMode = SpaceEngineers.Game.ModAPI.Ingame.LandingGearMode;
using MergeState = SpaceEngineers.Game.ModAPI.Ingame.MergeState;
using MyShipConnectorStatus = Sandbox.ModAPI.Ingame.MyShipConnectorStatus;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>
/// A signal that can take the construct's power with it, such as a connector unlocking from the grid that powered it, starts
/// what waits on it inside the game's own change, while the programmable block still works.
/// </summary>
public class ImmediateSignalTests
{
    /// <summary>A connector unlocking, whose change goes on to take the programmable block's power, still starts what waits on it.</summary>
    [Fact]
    public void AConnectorUnlockingStartsWhatWaitsOnItThoughThePowerGoes()
    {
        var rig = Rig.Demo();
        var connector = rig.Connector(60, "Dock Connector");
        connector.Lock(MyShipConnectorStatus.Connected);
        StartsThoughThePowerGoes(rig, "Dock Connector", "unlocks",
            () => ((IMyShipConnector)connector.Block).IsConnectedChanged += _ => rig.Sprocket.Enabled = false,
            () => connector.Lock(MyShipConnectorStatus.Connectable));
    }

    /// <summary>A magnetic plate unlocking, whose change goes on to take the programmable block's power, still starts what waits on it.</summary>
    [Fact]
    public void APlateUnlockingStartsWhatWaitsOnItThoughThePowerGoes()
    {
        var rig = Rig.Demo();
        var plate = rig.MagneticPlate(60, "Dock Plate");
        plate.Lock(LandingGearMode.Locked);
        StartsThoughThePowerGoes(rig, "Dock Plate", "unlocks",
            () => ((IMyLandingGear)plate.Block).LockModeChanged += (_, _) => rig.Sprocket.Enabled = false,
            () => plate.Lock(LandingGearMode.Unlocked));
    }

    /// <summary>A merge block letting go, which goes on to take the programmable block's power, still starts what waits on it.</summary>
    [Fact]
    public void AMergeBlockUnmergingStartsWhatWaitsOnItThoughThePowerGoes()
    {
        var rig = Rig.Demo();
        var merge = rig.MergeBlock(60, "Dock Merge");
        merge.Merge(MergeState.Locked);
        StartsThoughThePowerGoes(rig, "Dock Merge", "unmerges",
            () => ((IMyShipMergeBlock)merge.Block).MergeStateChanged += _ => rig.Sprocket.Enabled = false,
            () => merge.Merge(MergeState.None));
    }

    /// <summary>A connector locking is answered at the next look, so a change that takes the power with it lets the lock go by.</summary>
    [Fact]
    public void AConnectorLockingWaitsForTheNextLook()
    {
        var rig = Rig.Demo();
        var connector = rig.Connector(60, "Dock Connector");
        connector.Lock(MyShipConnectorStatus.Connectable);
        var light = rig.Light(61, "Dock Light");
        var sim = Simulation.On(rig);
        Waits(sim, "Dock Connector", "locks");
        Ticks(sim);
        ((IMyShipConnector)connector.Block).IsConnectedChanged += _ => rig.Sprocket.Enabled = false;

        connector.Lock(MyShipConnectorStatus.Connected);
        Ticks(sim);

        Assert.True(light.Enabled, "a lock answered inside the game's change, where only the moments that can take the power are");
    }

    /// <summary>
    /// A connector unlocked by a sequence's own step starts what waits on it once that sequence has done its steps, not in the
    /// middle of them.
    /// </summary>
    [Fact]
    public void AnUnlockByAStepStartsWhatWaitsOnItAfterTheSteps()
    {
        var rig = Rig.Demo();
        var connector = rig.Connector(60, "Dock Connector");
        connector.Lock(MyShipConnectorStatus.Connectable);
        var light = rig.Light(61, "Dock Light");
        var sim = Simulation.On(rig);
        var editor = sim.Editor;

        editor.NewSystem("Dock");
        editor.PressStart(SentenceText.WhenWord);
        editor.PressBlock("Dock Connector");
        editor.PressChoice("locks");
        editor.PressPrimary();
        sim.Tick();
        Task(sim, "Dock Connector", "unlock", null);
        Task(sim, "Dock Light", "power", "off");

        editor.GoToRoot();
        sim.Tick();
        editor.Push(new LogicSystemPage(editor, editor.Program.Systems[0]));
        sim.Tick();
        editor.PressStart(SentenceText.WhenWord);
        editor.PressBlock("Dock Connector");
        editor.PressChoice("unlocks");
        editor.PressPrimary();
        sim.Tick();
        Task(sim, "Dock Light", "power", "on");
        editor.SwitchOn();
        Ticks(sim);

        light.Enabled = false;
        connector.Lock(MyShipConnectorStatus.Connected);
        Ticks(sim);

        Assert.Equal(MyShipConnectorStatus.Connectable, ((IMyShipConnector)connector.Block).Status);
        Assert.True(light.Enabled, "the sequence waiting on the unlock ran inside the steps of the one that unlocked it");
    }

    /// <summary>
    /// Builds a logic system on <paramref name="rig" /> whose sequence turns a light off when <paramref name="block" /> gives
    /// <paramref name="signal" />, has <paramref name="cut" /> make the block's announcement go on to take the programmable
    /// block's power, as the game works out the power after it, then has <paramref name="change" /> happen, and checks the
    /// light went off though the power went in the same change.
    /// </summary>
    static void StartsThoughThePowerGoes(Rig rig, string block, string signal, Action cut, Action change)
    {
        var light = rig.Light(61, "Dock Light");
        var sim = Simulation.On(rig);
        Waits(sim, block, signal);
        Ticks(sim);
        cut();

        Assert.True(light.Enabled, "the light went off before the block changed");

        change();
        Ticks(sim);

        Assert.False(rig.Sprocket.Enabled, "the change never took the programmable block's power");
        Assert.False(light.Enabled, $"{block} changing never started what waits on {signal} before the power went");
    }

    /// <summary>A logic system whose sequence turns the light Dock Light off when <paramref name="block" /> gives <paramref name="signal" />, switched on.</summary>
    static void Waits(Simulation sim, string block, string signal)
    {
        sim.Editor.NewSystem("Dock");
        sim.Editor.PressStart(SentenceText.WhenWord);
        sim.Editor.PressBlock(block);
        sim.Editor.PressChoice(signal);
        sim.Editor.PressPrimary();
        sim.Tick();
        Task(sim, "Dock Light", "power", "off");
        sim.Editor.SwitchOn();
    }

    /// <summary>Adds a task to the sequence open: <paramref name="choice" /> of <paramref name="block" />, given <paramref name="value" /> where it is not null.</summary>
    static void Task(Simulation sim, string block, string choice, string? value)
    {
        sim.Editor.PressAdd("task");
        sim.Editor.PressBlock(block);
        sim.Tick();
        sim.Editor.PressChoice(choice);
        sim.Tick();
        if (value != null)
            sim.Editor.Pick().Arguments!.Form.Fields[0].Text = value;
        sim.Editor.PressPrimary();
        sim.Tick();
    }

    static void Ticks(Simulation sim)
    {
        for (var i = 0; i < 5; i++)
            sim.Tick();
    }
}
