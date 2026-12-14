using Sprocket.Host.SpaceEngineers.Framework.Language.Format;
using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Host.SpaceEngineers.Framework.Language.Writing;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Running;
using Xunit;

namespace Sprocket.Tests;

/// <summary>Settings and states that hold a choice of a host's type, such as a door's status, read and written back.</summary>
public class HostChoiceStateTests
{
    static readonly Values Store = new Values();

    static string Load(string text, Automation program) => ProgramReader.Load(text, program, Store);

    static string Save(Automation program) => ProgramWriter.Save(program, Store);

    static string Program(string body) => ScriptFormat.Line + "\n\n"
        + "system blueprint \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as MalTek.Doors\n{\n"
        + "    optional slot wanted expects sprocket.door_status = closed\n"
        + "\n"
        + body
        + "}\n";

    const string Doors = "    let door = sprocket.door_status(closed)\n\n"
        + "    when door == open then run 1\n\n"
        + "    sequence 1 as Shut {\n"
        + "        set door to closing\n"
        + "        if door == wanted then {\n"
        + "            set door to wanted\n"
        + "        }\n"
        + "    }\n";

    /// <summary>A setting and a state holding a door's status read with their type and choices, and are written back as they were.</summary>
    [Fact]
    public void ASettingAndAStateHoldingAHostsTypeReadAndWriteBack()
    {
        var program = new Automation();
        var text = Program(Doors);
        Assert.Equal("", Load(text, program));

        var system = program.Systems[0];
        var wanted = system.FindPart("wanted")!;
        Assert.True(wanted.IsSetting);
        Assert.Equal("sprocket.door_status", wanted.Setting);
        Assert.Equal(Literal.Name("closed"), wanted.Default);

        var door = system.FindState("door")!;
        Assert.Equal("sprocket.door_status", door.Type);
        Assert.True(door.IsChoice);
        Assert.Equal(Literal.Name("closed"), door.Start);

        var watched = Assert.IsType<StateTrigger>(Assert.Single(system.Triggers));
        Assert.Equal(Literal.Name("open"), watched.Test.Value);
        Assert.Equal(Literal.Name("closing"), Assert.IsType<SetState>(system.FindSequence(1)!.Steps[0]).Value);

        Assert.Equal(text, Save(program));
    }

    /// <summary>A choice of a host's type written by its position, or with its type where a state is set, is read as the choice.</summary>
    [Theory]
    [InlineData("sprocket.door_status(1)")]
    [InlineData("sprocket.door_status(closed)")]
    public void AChoiceIsReadByItsPositionOrWithItsType(string written)
    {
        var program = new Automation();
        Assert.Equal("", Load(Program("    let door = sprocket.door_status(open)\n\n    sequence 1 {\n        set door to " + written + "\n    }\n"), program));

        Assert.Equal(Literal.Name("closed"), Assert.IsType<SetState>(program.Systems[0].FindSequence(1)!.Steps[0]).Value);
    }

    /// <summary>A choice with a space or a hyphen is quoted as it needs, and comes back as written.</summary>
    [Fact]
    public void AChoiceThatNeedsQuotesComesBackAsWritten()
    {
        var program = new Automation();
        var text = Program("    let lock = sprocket.lock_status('ready-to-lock')\n    let shows = sprocket.screen_content('text and images')\n\n"
            + "    sequence 1 {\n        set lock to locked\n        set shows to 'text and images'\n    }\n");
        Assert.Equal("", Load(text, program));

        Assert.Equal(Literal.Name("ready-to-lock"), program.Systems[0].FindState("lock")!.Start);
        Assert.Equal(text, Save(program));
    }

    /// <summary>A state or a setting starting before its value is given says its host type.</summary>
    [Fact]
    public void AStateNotStartedYetSaysItsHostType()
    {
        var program = new Automation();
        var text = Program("    let door = sprocket.door_status(missing)\n");
        Assert.Equal("", Load(text, program));

        Assert.Equal("sprocket.door_status", program.Systems[0].FindState("door")!.Type);
        Assert.Equal(text, Save(program));
    }

    /// <summary>A host's type the host does not provide, one saying how a step behaves included, or a choice not of it, is trouble where it is written.</summary>
    [Theory]
    [InlineData("    let door = sprocket.door_state(closed)\n", "no type 'sprocket.door_state' the host provides.")]
    [InlineData("    let stuck = sprocket.when_stuck(hold)\n", "no type 'sprocket.when_stuck' the host provides.")]
    [InlineData("    let split = sprocket.speed_split(each)\n", "no type 'sprocket.speed_split' the host provides.")]
    [InlineData("    let answer = sprocket.no_answer('stop')\n", "no type 'sprocket.no_answer' the host provides.")]
    [InlineData("    let door = sprocket.door_status(ajar)\n", "no choice 'ajar' in type 'sprocket.door_status'.")]
    [InlineData("    let door = sprocket.door_status(9)\n", "")]
    [InlineData("    let door = sprocket.door_status(closed)\n\n    sequence 1 {\n        set door to sprocket.piston_status(stopped)\n    }\n", "is of type sprocket.piston_status")]
    public void AHostTypeOrChoiceThatIsNotThereIsTrouble(string body, string said)
    {
        var program = new Automation();
        var trouble = Load(Program(body), program);

        Assert.NotEqual("", trouble);
        Assert.Contains(said, trouble);
    }

    /// <summary>
    /// A block's choice is compared with a state holding one of its type, a set of such a state is held, and a when on it
    /// starts its sequence.
    /// </summary>
    [Fact]
    public void AStateHoldingAHostsTypeRunsLikeAnyState()
    {
        var rig = new Rigged();
        rig.Door(1, "Inner Door");
        var program = new Automation();
        Assert.Equal("", Load(ScriptFormat.Line + "\n\n"
            + "let door1 = block 'Door/LargeBlockDoor' [ 1, \"Inner Door\" ]\n\n"
            + "system \"9b1d0e7a-4c2f-4a8e-b3d5-6f7a8c9e0d12\" as MalTek.Door\n{\n"
            + "    let want = sprocket.door_status(closed)\n"
            + "    let seen = sprocket.door_status(open)\n"
            + "    let hits = off\n"
            + "    let fired = off\n\n"
            + "    when seen == closed then run 3\n\n"
            + "    sequence 1 {\n        if all sprocket.status on [ door1 ] == want then {\n            set hits to on\n        }\n    }\n\n"
            + "    sequence 2 {\n        set seen to want\n    }\n\n"
            + "    sequence 3 {\n        set fired to on\n    }\n"
            + "}\n", program));
        var runner = new AutomationRunner(program, rig.World);
        for (var frame = 1; frame <= 3; frame++)
        {
            rig.Tick();
            runner.Tick(frame);
        }

        var system = program.Systems[0];
        var self = system.Uses[0];
        runner.Call(system.FindSequence(1)!, self);
        runner.Call(system.FindSequence(2)!, self);

        Assert.Equal(Literal.Of(true), runner.States.Read(system, self, system.FindState("hits")!));
        Assert.Equal(Literal.Name("closed"), runner.States.Read(system, self, system.FindState("seen")!));
        Assert.Equal(Literal.Of(true), runner.States.Read(system, self, system.FindState("fired")!));
    }

    /// <summary>
    /// The check finds a state of another type or kind compared with a block's choice, and a step on a state whose type's namespace the
    /// host lacks; a state of the block's own type is no fault.
    /// </summary>
    [Theory]
    [InlineData("    let want = sprocket.door_status(closed)\n", "        if all sprocket.status on [ door1 ] == want then {\n        }\n", SequenceProblem.None)]
    [InlineData("    let want = sprocket.piston_status(stopped)\n", "        if all sprocket.status on [ door1 ] == want then {\n        }\n", SequenceProblem.Mistyped)]
    [InlineData("    type side = inside | outside\n\n    let want = inside\n", "        if all sprocket.status on [ door1 ] == want then {\n        }\n", SequenceProblem.Mistyped)]
    [InlineData("    let want = 3\n", "        if all sprocket.status on [ door1 ] == want then {\n        }\n", SequenceProblem.Mistyped)]
    [InlineData("    let want = nowhere.lifts.lift_mode(rising)\n", "        set want to falling\n", SequenceProblem.Unoffered)]
    public void TheCheckFindsAStateOfTheWrongTypeOrAMissingNamespace(string state, string step, SequenceProblem problem)
    {
        var rig = new Rigged();
        rig.Door(1, "Inner Door");
        var program = new Automation();
        Assert.Equal("", Load(ScriptFormat.Line + "\n\n"
            + "let door1 = block 'Door/LargeBlockDoor' [ 1, \"Inner Door\" ]\n\n"
            + "system \"9b1d0e7a-4c2f-4a8e-b3d5-6f7a8c9e0d12\" as MalTek.Door\n{\n"
            + state + "\n"
            + "    every 600t run 1\n\n"
            + "    sequence 1 {\n" + step + "    }\n"
            + "}\n", program));
        var runner = new AutomationRunner(program, rig.World);
        rig.Tick();
        runner.Tick(1);

        var sequence = program.Systems[0].FindSequence(1)!;
        var found = SequenceSummary.Checked(rig.World, runner.Bindings, sequence, sequence.System.Uses[0]);
        Assert.Equal(problem, found.Problem);
        Assert.Equal(problem == SequenceProblem.Unoffered, found.AwaitsNamespace);
    }

    /// <summary>
    /// A type of a namespace the host does not have, a mod's not loaded, is kept as it is written: its choices by name read,
    /// and the program is written back unchanged.
    /// </summary>
    [Fact]
    public void AMissingNamespacesTypeIsKeptAsItIsWritten()
    {
        var program = new Automation();
        var text = ScriptFormat.Line + "\n\n"
            + "system blueprint \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as MalTek.Lift\n{\n"
            + "    optional slot mode expects nowhere.lifts.lift_mode = rising\n\n"
            + "    let now = nowhere.lifts.lift_mode(rising)\n\n"
            + "    sequence 1 {\n        set now to falling\n        if now == setting(mode) then {\n        }\n    }\n"
            + "}\n";
        Assert.Equal("", Load(text, program));

        Assert.Equal("nowhere.lifts.lift_mode", program.Systems[0].FindState("now")!.Type);
        Assert.Equal(text, Save(program));
    }
}
