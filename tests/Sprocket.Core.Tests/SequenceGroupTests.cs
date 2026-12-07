using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Host.SpaceEngineers.Framework.Language.Writing;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Running;
using Sprocket.Host.SpaceEngineers.Framework.Storage.Memory;
using Sprocket.Sim.Machine;
using Xunit;

namespace Sprocket.Tests;

/// <summary>
/// Only one sequence of a group runs at a time in each instance. In an <c>exclusive group</c> a start while another of them
/// runs is rejected; in a <c>preemptive group</c> it stops the one running, waits for its finally, and starts.
/// </summary>
public class SequenceGroupTests
{
    const string Version = "sprocket 3 alpha 7\n\n";

    const string Drills = Version
        + "system \"9b1d0e7a-4c2f-4a8e-b3d5-6f7a8c9e0d12\" as Drill\n{\n"
        + "    let cleaned = off\n\n"
        + "    MODE group Drilling\n\n"
        + "    #@ category: \"Drilling\"\n"
        + "    sequence 1 as Shallow in Drilling {\n        wait 10s\n    }\n\n"
        + "    #@ category: \"Drilling\"\n"
        + "    sequence 2 as Deep in Drilling {\n        wait 10s\n    }\n\n"
        + "    sequence 3 as Stow {\n        wait 10s\n    }\n"
        + "}\n";

    // A program from before groups were declared: each sequence names the group it runs one at a time with.
    const string Older = "sprocket 2\n\n"
        + "system \"9b1d0e7a-4c2f-4a8e-b3d5-6f7a8c9e0d12\" as Drill\n{\n"
        + "    #@ category: \"Drilling\"\n"
        + "    sequence 1 as Shallow exclusive Drilling {\n        wait 10s\n    }\n\n"
        + "    #@ category: \"Drilling\"\n"
        + "    sequence 2 as Deep exclusive Drilling {\n        wait 10s\n    }\n\n"
        + "    sequence 3 as Stow {\n        wait 10s\n    }\n"
        + "}\n";

    // The running sequence cleans up for 30 ticks once it is stopped.
    const string Cleaning = "    sequence 1 as Shallow in Drilling {\n        wait 10s\n    }\n\n";

    const string Cleans = "    sequence 1 as Shallow in Drilling {\n        wait 10s\n        finally {\n            wait 30t\n            set cleaned to on\n        }\n    }\n\n";

    static readonly Values Store = new Values();

    static string Exclusive => Drills.Replace("MODE", "exclusive");

    static string Preemptive => Drills.Replace("MODE", "preemptive");

    static (Automation Program, AutomationRunner Runner) Running(string text)
    {
        var program = new Automation();
        Assert.Equal("", ProgramReader.Load(text, program, Store));
        var runner = new AutomationRunner(program, new Rigged().World);
        runner.Tick(1);
        return (program, runner);
    }

    /// <summary>Runs <paramref name="runner" /> from tick <paramref name="from" /> through tick <paramref name="to" />.</summary>
    static void Ticks(AutomationRunner runner, int from, int to)
    {
        for (var tick = from; tick <= to; tick++)
            runner.Tick(tick);
    }

    /// <summary>The group is read with its mode, written back before the sequences, and copied with the system.</summary>
    [Fact]
    public void AGroupIsReadAndWrittenBack()
    {
        var (program, _) = Running(Preemptive);
        var system = program.Systems[0];
        Assert.Equal(GroupMode.Preemptive, system.FindGroup("Drilling")!.Mode);
        Assert.Equal("Drilling", system.FindSequence(1)!.Group);
        Assert.Equal("", system.FindSequence(3)!.Group);

        var written = ProgramWriter.Save(program, Store);
        Assert.Contains("    preemptive group Drilling\n", written);
        Assert.Contains("    sequence 1 as Shallow in Drilling {\n", written);
        Assert.Contains("    sequence 3 as Stow {\n", written);
        Assert.True(written.IndexOf("preemptive group", StringComparison.Ordinal) < written.IndexOf("sequence 1", StringComparison.Ordinal));

        var copy = new Automation();
        ProgramCopy.Into(program, Store, copy, new Values());
        Assert.Equal(GroupMode.Preemptive, copy.Systems[0].FindGroup("Drilling")!.Mode);
        Assert.Equal("Drilling", copy.Systems[0].FindSequence(2)!.Group);
    }

    /// <summary>A group's name that needs quoting is written quoted, and read back as it was.</summary>
    [Fact]
    public void AGroupNameWithASpaceIsQuoted()
    {
        var (program, _) = Running(Exclusive.Replace("Drilling", "'Deep Work'"));
        Assert.Equal("Deep Work", program.Systems[0].FindSequence(1)!.Group);
        var written = ProgramWriter.Save(program, Store);
        Assert.Contains("    exclusive group 'Deep Work'\n", written);
        Assert.Contains("    sequence 1 as Shallow in 'Deep Work' {\n", written);
    }

    /// <summary>
    /// A program written before groups were declared reads each sequence's <c>exclusive</c> as being in that exclusive group,
    /// runs as it did, and is written in the new form.
    /// </summary>
    [Fact]
    public void AnOlderProgramsExclusiveBecomesAGroup()
    {
        var (program, runner) = Running(Older);
        var system = program.Systems[0];
        Assert.Equal(GroupMode.Exclusive, system.FindGroup("Drilling")!.Mode);
        Assert.Equal("Drilling", system.FindSequence(2)!.Group);

        var written = ProgramWriter.Save(program, Store);
        Assert.Contains("    exclusive group Drilling\n", written);
        Assert.Contains("    sequence 2 as Deep in Drilling {\n", written);
        Assert.DoesNotContain("as Deep exclusive", written);

        runner.Call(system.FindSequence(1)!, system.Uses[0]);
        runner.Call(system.FindSequence(2)!, system.Uses[0]);
        Assert.False(runner.Get(system.FindSequence(2)!, system.Uses[0])!.IsRunning);
    }

    /// <summary>Each way a group is written wrong is an error that says what goes there.</summary>
    [Theory]
    [InlineData("as Stow {", "as Stow in {", "after 'in'")]
    [InlineData("as Stow {", "as Stow in Mining {", "no group called 'Mining'")]
    [InlineData("as Stow {", "as Stow exclusive Drilling {", "unexpected")]
    [InlineData("    exclusive group Drilling\n", "    exclusive group Drilling\n    preemptive group Drilling\n", "'Drilling' is already declared")]
    [InlineData("    exclusive group Drilling\n", "    exclusive group\n", "after 'exclusive group'")]
    public void AGroupWrittenWrongIsAnError(string from, string to, string error)
    {
        var program = new Automation();
        var said = ProgramReader.Load(Exclusive.Replace(from, to), program, Store);
        Assert.Contains(error, said);
    }

    /// <summary>In an exclusive group, a start while another sequence of it runs is rejected, and says which one held it; one in no group starts.</summary>
    [Fact]
    public void AnExclusiveGroupRejectsAStartWhileOneRuns()
    {
        var (program, runner) = Running(Exclusive);
        var system = program.Systems[0];
        var self = system.Uses[0];
        var shallow = system.FindSequence(1)!;
        var deep = system.FindSequence(2)!;

        runner.Call(shallow, self);
        runner.Call(deep, self);
        runner.Call(system.FindSequence(3)!, self);

        var held = runner.Get(deep, self)!;
        Assert.False(held.IsRunning);
        Assert.Equal(1, held.SkippedCount);
        Assert.Same(shallow, held.HeldBy);
        Assert.True(runner.Get(shallow, self)!.IsRunning);
        Assert.True(runner.Get(system.FindSequence(3)!, self)!.IsRunning);
    }

    /// <summary>Once the one running has ended, another of the group starts, and no longer says it was held.</summary>
    [Fact]
    public void AStartAfterTheOneRunningEndsGoesAhead()
    {
        var (program, runner) = Running(Exclusive);
        var system = program.Systems[0];
        var self = system.Uses[0];
        var shallow = system.FindSequence(1)!;
        var deep = system.FindSequence(2)!;

        runner.Call(shallow, self);
        runner.Call(deep, self);
        runner.Get(shallow, self)!.Stop();
        runner.Call(deep, self);

        var run = runner.Get(deep, self)!;
        Assert.True(run.IsRunning);
        Assert.Null(run.HeldBy);
    }

    /// <summary>In a preemptive group, a start stops the one running and starts at once, where that one has no finally.</summary>
    [Fact]
    public void APreemptiveGroupStopsTheOneRunning()
    {
        var (program, runner) = Running(Preemptive);
        var system = program.Systems[0];
        var self = system.Uses[0];
        var shallow = system.FindSequence(1)!;
        var deep = system.FindSequence(2)!;

        runner.Call(shallow, self);
        runner.Call(deep, self);

        var stopped = runner.Get(shallow, self)!;
        Assert.False(stopped.IsRunning);
        Assert.Equal(StopCause.Sequence, stopped.StoppedBy);
        var run = runner.Get(deep, self)!;
        Assert.True(run.IsRunning);
        Assert.False(run.AwaitsGroup);
        Assert.Equal(0, run.SkippedCount);
    }

    /// <summary>
    /// A start in a preemptive group waits while the sequence it stopped runs its finally, and goes ahead once that ends; the
    /// finally is never cut short.
    /// </summary>
    [Fact]
    public void APreemptiveStartWaitsForTheFinally()
    {
        var (program, runner) = Running(Preemptive.Replace(Cleaning, Cleans));
        var system = program.Systems[0];
        var self = system.Uses[0];
        var shallow = runner.Get(system.FindSequence(1)!, self)!;
        var deep = runner.Get(system.FindSequence(2)!, self)!;

        runner.Call(system.FindSequence(1)!, self);
        Ticks(runner, 2, 5);
        runner.Call(system.FindSequence(2)!, self);

        Assert.Equal(-1, deep.CurrentStep);
        Assert.True(shallow.Cleaning);
        Assert.True(deep.AwaitsGroup);
        Ticks(runner, 6, 20);
        Assert.True(shallow.Cleaning);
        Assert.True(deep.AwaitsGroup);

        Ticks(runner, 21, 45);
        Assert.False(shallow.IsRunning);
        Assert.Equal(Literal.Of(true), runner.States.Read(system, self, system.FindState("cleaned")!));
        Assert.True(deep.IsRunning);
        Assert.False(deep.AwaitsGroup);
    }

    /// <summary>A start while one waits for its group stops the waiting one, finally unrun, and waits in its place: the newest start wins.</summary>
    [Fact]
    public void TheNewestStartWins()
    {
        var text = Preemptive.Replace(Cleaning, Cleans)
            .Replace("    sequence 3 as Stow {", "    #@ category: \"Drilling\"\n    sequence 3 as Stow in Drilling {");
        var (program, runner) = Running(text);
        var system = program.Systems[0];
        var self = system.Uses[0];

        runner.Call(system.FindSequence(1)!, self);
        Ticks(runner, 2, 5);
        runner.Call(system.FindSequence(2)!, self);
        runner.Call(system.FindSequence(3)!, self);

        Assert.False(runner.Get(system.FindSequence(2)!, self)!.IsRunning);
        Assert.True(runner.Get(system.FindSequence(3)!, self)!.AwaitsGroup);
        Ticks(runner, 6, 45);
        Assert.True(runner.Get(system.FindSequence(3)!, self)!.IsRunning);
        Assert.False(runner.Get(system.FindSequence(3)!, self)!.AwaitsGroup);
        Assert.False(runner.Get(system.FindSequence(2)!, self)!.IsRunning);
    }

    /// <summary>A run of a sequence with no steps that waits for its group is stopped by a newer start, as any waiting run is.</summary>
    [Fact]
    public void AnEmptySequenceWaitingIsStoppedByANewerStart()
    {
        var text = Preemptive.Replace(Cleaning, Cleans)
            .Replace("    sequence 2 as Deep in Drilling {\n        wait 10s\n    }", "    sequence 2 as Deep in Drilling {\n    }")
            .Replace("    sequence 3 as Stow {", "    #@ category: \"Drilling\"\n    sequence 3 as Stow in Drilling {");
        var (program, runner) = Running(text);
        var system = program.Systems[0];
        var self = system.Uses[0];

        runner.Call(system.FindSequence(1)!, self);
        Ticks(runner, 2, 5);
        runner.Call(system.FindSequence(2)!, self);
        Assert.True(runner.Get(system.FindSequence(2)!, self)!.AwaitsGroup);
        runner.Call(system.FindSequence(3)!, self);

        Assert.False(runner.Get(system.FindSequence(2)!, self)!.IsRunning);
        Assert.True(runner.Get(system.FindSequence(3)!, self)!.AwaitsGroup);
    }

    /// <summary>A run waiting for its group that is stopped ends at once: it never started its steps, its finally included.</summary>
    [Fact]
    public void AWaitingRunStoppedEndsAtOnce()
    {
        var text = Preemptive.Replace(Cleaning, Cleans)
            .Replace("    sequence 2 as Deep in Drilling {\n        wait 10s\n    }", "    sequence 2 as Deep in Drilling {\n        wait 10s\n        finally {\n            set cleaned to on\n        }\n    }");
        var (program, runner) = Running(text);
        var system = program.Systems[0];
        var self = system.Uses[0];

        runner.Call(system.FindSequence(1)!, self);
        Ticks(runner, 2, 5);
        runner.Call(system.FindSequence(2)!, self);
        var deep = runner.Get(system.FindSequence(2)!, self)!;
        deep.Stop();

        Assert.False(deep.IsRunning);
        Assert.Equal(Literal.Of(false), runner.States.Read(system, self, system.FindState("cleaned")!));
    }

    /// <summary>A run waiting for its group is kept as the world saves, and goes ahead once the finally it waits for ends after the world loads.</summary>
    [Fact]
    public void AWaitIsStoredWithTheWorld()
    {
        var text = Preemptive.Replace(Cleaning, Cleans);
        var (program, runner) = Running(text);
        var system = program.Systems[0];
        runner.Call(system.FindSequence(1)!, system.Uses[0]);
        Ticks(runner, 2, 5);
        runner.Call(system.FindSequence(2)!, system.Uses[0]);
        Ticks(runner, 6, 10);

        program.Memory.Storage = 42;
        runner.States.Settle();
        var packed = new Memories(new ProtoBinary()).Write(100, new List<ConstructMemory> { program.Memory });
        var loaded = new Memories(new ProtoBinary());
        loaded.Read(packed, 100);
        var again = new Automation { Memory = loaded.Claim(42) };
        Assert.Equal("", ProgramReader.Load(text, again, Store));
        var rerun = new AutomationRunner(again, new Rigged().World);
        var restored = again.Systems[0];
        var self = restored.Uses[0];

        Ticks(rerun, 11, 12);
        Assert.True(rerun.Get(restored.FindSequence(2)!, self)!.AwaitsGroup);
        Ticks(rerun, 13, 160);
        Assert.False(rerun.Get(restored.FindSequence(1)!, self)!.IsRunning);
        Assert.True(rerun.Get(restored.FindSequence(2)!, self)!.IsRunning);
        Assert.False(rerun.Get(restored.FindSequence(2)!, self)!.AwaitsGroup);
    }

    /// <summary>Each installation runs its own group: one running in one does not hold the other back.</summary>
    [Fact]
    public void EachInstallationHoldsApartOnItsOwn()
    {
        var text = Exclusive.Replace("system \"9b1d0e7a-4c2f-4a8e-b3d5-6f7a8c9e0d12\" as Drill", "system blueprint \"9b1d0e7a-4c2f-4a8e-b3d5-6f7a8c9e0d12\" as MalTek.Drill")
            + "\ninstance 1 of MalTek.Drill {\n}\n\ninstance 2 of MalTek.Drill {\n}\n";
        var (program, runner) = Running(text);
        var system = program.Systems[0];
        var first = system.Instances[0];
        var second = system.Instances[1];

        runner.Call(system.FindSequence(1)!, first);
        runner.Call(system.FindSequence(2)!, second);

        Assert.True(runner.Get(system.FindSequence(2)!, second)!.IsRunning);
    }
}
