using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Language.Format;
using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Running;
using Sprocket.Host.SpaceEngineers.Framework.Storage.Memory;
using Sprocket.Sim.Fakes;
using Xunit;

namespace Sprocket.Tests;

/// <summary>
/// Every sentence that runs, in every form it takes, allocates nothing on its repeating path: each step as a sequence that holds
/// it runs again and again, and each trigger as it watches. The forms come from one table of the types a value holds and the
/// sources it comes from, so a type or a source added to the table is measured in every place a value stands; and a step,
/// trigger, test, quantifier or relation the language has that no row runs fails the guard.
/// </summary>
/// <remarks>Counted apart from what the simulator's stand-ins for the game's blocks allocate, which the game's own blocks do not.</remarks>
public class SentenceCostTests
{
    const int Doors = 10;
    // Long enough for every rota list a row uses to have taken a shift once, which makes its array once.
    const int Warm = 600;
    const int Ticks = 1000;

    static readonly Values Store = new Values();

    readonly ITestOutputHelper _said;

    /// <summary>The tests, saying what they measured to <paramref name="said" />.</summary>
    public SentenceCostTests(ITestOutputHelper said)
    {
        _said = said;
    }

    /// <summary>A type a value holds, with the way of writing it from each source: fixed, a setting, a state and an expression; null where it has none.</summary>
    sealed class Typed
    {
        /// <summary>The type <paramref name="name" />, with its state and its value from each source.</summary>
        public Typed(string name, string state, string fixedValue, string setting, string? expression, string other)
        {
            Name = name;
            State = state;
            Fixed = fixedValue;
            Setting = setting;
            Expression = expression;
            Other = other;
        }

        /// <summary>The type, as a setting or a state is declared with it.</summary>
        public string Name { get; }

        /// <summary>The state of the type every row sets and tests.</summary>
        public string State { get; }

        /// <summary>A value of the type written out.</summary>
        public string Fixed { get; }

        /// <summary>The setting of the type that a value comes from.</summary>
        public string Setting { get; }

        /// <summary>An expression that comes to a value of the type, or null where the type has none.</summary>
        public string? Expression { get; }

        /// <summary>Another state of the type, which the state is set to and compared with.</summary>
        public string Other { get; }

        /// <summary>Each source of a value of the type, by name, as it is written.</summary>
        public IEnumerable<(string Source, string Written)> Sources()
        {
            yield return ("fixed", Fixed);
            yield return ("setting", Setting);
            yield return ("state", Other);
            if (Expression != null)
                yield return ("expression", Expression);
        }
    }

    // Every type a setting or a state holds, each with its value from every source.
    static readonly Typed[] Types =
    {
        new Typed("flag", "cycling", "on", "setting(Lit)", "not armed", "armed"),
        new Typed("integer", "count", "4", "setting(Limit)", "count + 1", "most"),
        new Typed("real", "level", "2.5", "setting(Level)", "level * 2", "share"),
        new Typed("text", "label", "\"Shut\"", "setting(Note)", "title + \"!\"", "title"),
        new Typed("duration", "pause", "2s", "setting(Pause)", "pause + 1s", "rest"),
        new Typed("side", "where", "outside", "setting(Side)", null, "home"),
        new Typed("sprocket.door_status", "status", "open", "setting(Wanted)", null, "seen")
    };

    static readonly string[] Quantifiers = { "any", "all", "sum", "average", "min", "max" };

    static readonly string[] Relations = { "==", "!=", ">", ">=", "<", "<=" };

    // The program: ten doors, a panel, a seat, a light and a piston given to one installation of a blueprint with a setting
    // and two states of every type, the trigger given, a first sequence of the steps given and a second for run and stop.
    static string Program(string line, string steps)
    {
        var text = ScriptFormat.Line + "\n\n";
        var doors = new List<string>();
        for (var i = 1; i <= Doors; i++)
        {
            text += "let door" + i + " = block 'Door/LargeBlockDoor' [ " + (1000 + i) + " ]\n";
            doors.Add("door" + i);
        }

        text += "let panel1 = block 'TextPanel/LargeTextPanel' [ 2000 ]\n"
            + "let seat1 = block 'Cockpit/LargeBlockCockpitSeat' [ 3000 ]\n"
            + "let light1 = block 'InteriorLight/LargeBlockLight_1corner' [ 4000 ]\n"
            + "let piston1 = block 'ExtendedPistonBase/LargePistonBase' [ 5000 ]\n";

        return text + "\nsystem blueprint \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as Works.All\n{\n"
            + "    optional slot Lit expects flag = off\n"
            + "    optional slot Limit expects integer = 3\n"
            + "    optional slot Level expects real = 2.5\n"
            + "    optional slot Note expects text = \"Shut\"\n"
            + "    optional slot Pause expects duration = 1s\n"
            + "    optional slot Side expects type(side) = inside\n"
            + "    optional slot Wanted expects sprocket.door_status = closed\n"
            + "    required slot doors expects Door\n"
            + "    required slot door expects Door\n"
            + "    required slot panel expects TextPanel\n"
            + "    required slot seat expects Cockpit\n"
            + "    required slot light expects InteriorLight\n"
            + "    required slot piston expects ExtendedPistonBase\n"
            + "    optional slot press expects signal\n\n"
            + "    type side = inside | outside\n\n"
            + "    let cycling = off\n    let armed = on\n"
            + "    let count = 0\n    let most = 5\n"
            + "    let level = 1.5\n    let share = 2.0\n"
            + "    let label = \"\"\n    let title = \"Doors\"\n"
            + "    let pause = 1s\n    let rest = 2s\n"
            + "    let where = inside\n    let home = outside\n"
            + "    let status = sprocket.door_status(closed)\n    let seen = sprocket.door_status(open)\n\n"
            + "    " + line + "\n\n"
            + "    sequence 1 {\n" + steps + "    }\n\n"
            + "    sequence 2 {\n        wait 600t\n    }\n}\n\n"
            + "instance 1 of Works.All {\n"
            + "    doors = [ " + string.Join(", ", doors) + " ]\n"
            + "    door = [ door1 ]\n"
            + "    panel = [ panel1 ]\n"
            + "    seat = [ seat1 ]\n"
            + "    light = [ light1 ]\n"
            + "    piston = [ piston1 ]\n"
            + "}\n";
    }

    const string Repeating = "every 60t run 1";

    const string Waiting = "        wait 1t\n";

    // A branch of the steps given, as an if writes it.
    static string Branch(string test) => "if " + test + " then {\n            wait 1t\n        }";

    /// <summary>Every step in every form: each row a name, the trigger, and the steps of the first sequence.</summary>
    public static IEnumerable<object[]> Steps()
    {
        foreach (var type in Types)
        {
            foreach (var (source, written) in type.Sources())
            {
                yield return Row($"set {type.Name} state to {source}", Repeating, $"set {type.State} to {written}");
                yield return Row($"if {type.Name} state == {source}", Repeating, Branch($"{type.State} == {written}"));
                yield return Row($"if {type.Name} state != {source}", Repeating, Branch($"{type.State} != {written}"));
                yield return Row($"show {type.Name} from {source}", Repeating, $"call sprocket.show_text({written}) on [ panel ]");
            }
        }

        foreach (var quantifier in Quantifiers)
        {
            foreach (var relation in Relations)
                yield return Row($"if {quantifier} how far open {relation} fixed", Repeating, Branch($"{quantifier} sprocket.how_far_open on [ doors ] {relation} 50"));

            foreach (var (source, written) in Number().Sources())
                yield return Row($"if {quantifier} how far open > {source}", Repeating, Branch($"{quantifier} sprocket.how_far_open on [ doors ] > {written}"));
        }

        foreach (var quantifier in new[] { "any", "all" })
        {
            foreach (var (source, written) in Statuses())
            {
                yield return Row($"if {quantifier} status == {source}", Repeating, Branch($"{quantifier} sprocket.status on [ doors ] == {written}"));
                yield return Row($"if {quantifier} status != {source}", Repeating, Branch($"{quantifier} sprocket.status on [ doors ] != {written}"));
            }
        }

        yield return Row("if one block's value", Repeating, Branch("sprocket.how_far_open on [ door ] > count + 1"));
        yield return Row("if an expression", Repeating, Branch("cycling or count > 1"));
        yield return Row("if a namespace is installed", Repeating, Branch("sprocket is installed"));
        yield return Row("if a namespace is not installed", Repeating, Branch("nowhere.mod is not installed"));
        yield return Row("if a reading in an expression", Repeating, Branch("sum sprocket.how_far_open on [ doors ] + count > 3"));
        yield return Row("if, else if and else", Repeating,
            "if any sprocket.status on [ doors ] == open then {\n            wait 1t\n        }\n"
            + "        else if count > 2 then {\n            wait 2t\n        }\n"
            + "        else {\n            wait 3t\n        }");

        yield return Row("call an action", Repeating, "call sprocket.open on [ doors ]");
        yield return Row("call an action and await it", Repeating, "call sprocket.open on [ doors ]\n        await\n        call sprocket.close on [ doors ]\n        await");
        foreach (var (source, written) in Number().Sources())
            yield return Row($"move a piston to {source}", Repeating, $"call sprocket.move_to({written}, 0.3) on [ piston ]");

        foreach (var (source, written) in Types[2].Sources())
            yield return Row($"set a block value to {source}", Repeating, $"set Radius on [ light ] to {written}");

        foreach (var (source, written) in Types[0].Sources())
            yield return Row($"switch a block to {source}", Repeating, $"set sprocket.power on [ light ] to {written}");

        foreach (var (source, written) in Types[4].Sources())
            yield return Row($"wait {source}", Repeating, $"wait {written}");

        yield return Row("wait ticks", Repeating, "wait 10t");
        yield return Row("run", Repeating, "run 2");
        yield return Row("run and stop", Repeating, "run 2\n        stop 2");
        yield return Row("abort silently", Repeating, "wait 1t\n        abort");
        foreach (var (source, written) in Types[3].Sources())
            yield return Row($"abort saying {source}", Repeating, $"wait 1t\n        abort saying {written}");

        yield return Row("abort as a warning", Repeating, "wait 1t\n        abort saying \"Stuck\" as warning");

        yield return Row("catch and finally", Repeating, "wait 1t\n        catch {\n            set cycling to on\n        }\n        finally {\n            set cycling to off\n        }");
    }

    /// <summary>Every trigger in every form: each row a name, the trigger, and a sequence it runs.</summary>
    public static IEnumerable<object[]> Triggers()
    {
        foreach (var (source, written) in Types[4].Sources())
            yield return Row($"every {source}", $"every {written} run 1", Waiting);

        yield return Row("every ticks", "every 30t run 1", Waiting);

        foreach (var quantifier in Quantifiers)
        {
            foreach (var relation in Relations)
                yield return Row($"when {quantifier} how far open {relation} fixed", $"when {quantifier} sprocket.how_far_open on [ doors ] {relation} 50 then run 1", Waiting);

            foreach (var (source, written) in Number().Sources())
                yield return Row($"when {quantifier} how far open > {source}", $"when {quantifier} sprocket.how_far_open on [ doors ] > {written} then run 1", Waiting);

            yield return Row($"when {quantifier} how far open, looked at every 30t", $"when {quantifier} sprocket.how_far_open on [ doors ] > 50 every 30t then run 1", Waiting);
        }

        foreach (var quantifier in new[] { "any", "all" })
        {
            foreach (var (source, written) in Statuses())
                yield return Row($"when {quantifier} status == {source}", $"when {quantifier} sprocket.status on [ doors ] == {written} then run 1", Waiting);
        }

        foreach (var type in Types)
        {
            foreach (var (source, written) in type.Sources())
                yield return Row($"when {type.Name} state == {source}", $"when {type.State} == {written} then run 1", Waiting);
        }

        yield return Row("when an expression", "when count + 1 > 3 then run 1", Waiting);
        yield return Row("when a reading in an expression", "when any sprocket.status on [ doors ] == open or cycling then run 1", Waiting);
        yield return Row("when a block with no answer", "when altitude on [ seat ] < 1500 then run 1", Waiting);
        yield return Row("whenever a block's event", "whenever sprocket.finishes_opening on [ doors ] then run 1", Waiting);
        yield return Row("whenever a signal slot", "whenever press then run 1", Waiting);
    }

    static Typed Number() => Types[1];

    // Each source of a door's status, as it is written.
    static IEnumerable<(string Source, string Written)> Statuses() => Types[6].Sources();

    static object[] Row(string name, string line, string steps) => new object[] { name, line, steps.EndsWith("\n") ? steps : "        " + steps + "\n" };

    /// <summary>A step in a sequence an every runs again and again allocates nothing as it runs, and nothing as it waits.</summary>
    [Theory]
    [MemberData(nameof(Steps))]
    public void EveryStepAllocatesNothing(string name, string line, string steps)
    {
        var own = Measured(line, steps, out var program, out var runner);

        var system = program.Systems[0];
        var fired = runner.Get(system.FindSequence(1)!, system.Uses[0])!.FiredCount;
        _said.WriteLine($"{name}: {own} bytes of its own over {Ticks} ticks, run {fired} times");
        var run = runner.Get(system.FindSequence(1)!, system.Uses[0])!;
        Assert.True(fired >= (Warm + Ticks) / 120, $"the sequence ran {fired} times, held by {SequenceSummary.Fault(run).Problem}");
        Assert.Equal(0, own);
    }

    /// <summary>A trigger allocates nothing as it watches.</summary>
    [Theory]
    [MemberData(nameof(Triggers))]
    public void EveryTriggerAllocatesNothing(string name, string line, string steps)
    {
        var own = Measured(line, steps, out _, out _);

        _said.WriteLine($"{name}: {own} bytes of its own over {Ticks} ticks");
        Assert.Equal(0, own);
    }

    /// <summary>
    /// Every kind of step, trigger and test the language has, every quantifier and relation, and every type a state holds, is
    /// run by a row; a new one with no row fails here, naming it.
    /// </summary>
    [Fact]
    public void EveryKindOfSentenceHasARow()
    {
        var seen = new HashSet<string>();
        foreach (var row in Steps().Concat(Triggers()))
        {
            var program = new Automation();
            Assert.Equal("", ProgramReader.Load(Program((string)row[1], (string)row[2]), program, Store));
            var system = program.Systems[0];
            foreach (var trigger in system.Triggers)
            {
                seen.Add(trigger.GetType().Name);
                Saw(seen, (trigger as WhenTrigger)?.Quantifier, (trigger as WhenTrigger)?.Relation);
            }

            foreach (var sequence in system.Sequences)
            {
                foreach (var step in sequence.Steps)
                {
                    seen.Add(step.GetType().Name);
                    var test = (step as Branch)?.Test;
                    if (test != null)
                        seen.Add(test.GetType().Name);

                    var compared = (step as Branch)?.Compared;
                    if (compared != null)
                        Saw(seen, compared.Quantifier, compared.Relation);
                }
            }
        }

        var model = typeof(Step).Assembly.GetTypes();
        var wanted = model.Where(t => !t.IsAbstract && (typeof(Step).IsAssignableFrom(t) || typeof(Trigger).IsAssignableFrom(t)
                || t.Namespace == typeof(Step).Namespace && t.Name.EndsWith("Test") && t.IsClass))
            .Select(t => t.Name)
            .Concat(Enum.GetNames(typeof(Quantifier)).Select(q => "quantifier " + q))
            .Concat(Enum.GetNames(typeof(Relation)).Select(r => "relation " + r));
        var missing = wanted.Where(name => !seen.Contains(name)).OrderBy(name => name).ToArray();
        Assert.True(missing.Length == 0, "no row runs: " + string.Join(", ", missing));

        var typed = new HashSet<string>(Types.Select(type => type.Name));
        Assert.True(typed.Contains("flag") && State.BuiltIn.All(typed.Contains), "the table lacks a built-in type");
    }

    /// <summary>
    /// A run that ends the same way every time it runs, a block's trouble with it, stores why in the objects it stored it in the
    /// last time; and one that ends without fault stores nothing.
    /// </summary>
    [Fact]
    public void AReasonStoredAgainAndAgainAllocatesNothing()
    {
        var fault = new SequenceFault(SequenceProblem.Unable, 2, BlockTrouble.Stored(Cause.VentNoOxygen, "Oxygen"), "Outer Door");
        FaultMemory? spare = null;
        TroubleMemory? spareTrouble = null;
        var first = StoredReasons.Stored(fault, ref spare, ref spareTrouble);

        var before = GC.GetAllocatedBytesForCurrentThread();
        FaultMemory? again = null;
        for (var i = 0; i < 100; i++)
        {
            Assert.Null(StoredReasons.Stored(SequenceFault.None, ref spare, ref spareTrouble));
            again = StoredReasons.Stored(fault, ref spare, ref spareTrouble);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Same(first, again);
        Assert.True(fault.Same(StoredReasons.Fault(again)));
    }

    static void Saw(HashSet<string> seen, Quantifier? quantifier, Relation? relation)
    {
        if (quantifier != null)
            seen.Add("quantifier " + quantifier);

        if (relation != null)
            seen.Add("relation " + relation);
    }

    // The bytes the runner allocates of its own over the measured ticks, after it has settled.
    static long Measured(string line, string steps, out Automation program, out AutomationRunner runner)
    {
        var ship = new Rigged();
        for (var i = 1; i <= Doors; i++)
            ship.Door(1000 + i, "Door " + i);
        ship.Rig.TextPanel(2000, "Panel");
        ship.Rig.Cockpit(3000, "Seat");
        ship.Light(4000, "Light").Carrying("Radius", "Radius", ValueKind.Real).Carrying("OnOff", "On", ValueKind.Flag);
        ship.Piston(5000, "Piston");

        program = new Automation();
        Assert.Equal("", ProgramReader.Load(Program(line, steps), program, Store));
        runner = new AutomationRunner(program, ship.World);
        var frame = 0;
        for (; frame < Warm; frame++)
        {
            ship.Tick();
            runner.Tick(frame + 1);
        }

        long own = 0;
        var running = runner;
        for (var end = frame + Ticks; frame < end; frame++)
        {
            ship.Tick();
            var tick = frame + 1;
            own += StandInLedger.Own(() => running.Tick(tick));
        }

        return own;
    }
}
