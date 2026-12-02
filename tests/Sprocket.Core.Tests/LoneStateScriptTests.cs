using Sprocket.Host.SpaceEngineers.Framework.Language.Format;
using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Host.SpaceEngineers.Framework.Language.Writing;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Xunit;

namespace Sprocket.Tests;

/// <summary>
/// A state named alone is its value wherever a value goes, as it is inside an expression: read as the expression reading that
/// state, and written back as it was read.
/// </summary>
public class LoneStateScriptTests
{
    const string Head = "system blueprint \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as MalTek.Airlock\n{\n"
        + "    required slot pad expects InteriorLight\n"
        + "    optional slot Delay expects duration = 1s\n"
        + "    optional slot shared expects duration = 1s\n\n"
        + "    let pause = 2s\n"
        + "    let note = \"stuck\"\n"
        + "    let reach = 4.0\n"
        + "    let shared = 3s\n\n";

    readonly Values _store = new();

    /// <summary>A program in the current format holding <paramref name="triggers" /> and one sequence doing <paramref name="step" />.</summary>
    static string Program(string step, string triggers = "") =>
        ScriptFormat.Line + "\n\n" + Head + triggers + "    sequence 1 {\n        " + step + "\n    }\n}\n";

    string Load(string text, Automation program) => ProgramReader.Load(text, program, _store);

    /// <summary>A step naming a state alone where a value goes reads as that state's value and is written back as it was read.</summary>
    [Theory]
    [InlineData("wait pause")]
    [InlineData("abort saying note")]
    [InlineData("call sprocket.label(note) on [ pad ]")]
    [InlineData("set Radius on [ pad ] to reach")]
    [InlineData("if Radius on [ pad ] > reach then {\n        }")]
    public void AStateAloneInAStepIsItsValue(string step)
    {
        var program = new Automation();
        var text = Program(step);
        Assert.Equal("", Load(text, program));
        Assert.Contains(Lone(program.Systems[0].Sequences[0].Steps[0]), new[] { "pause", "note", "reach" });

        var saved = ProgramWriter.Save(program, _store);
        Assert.Contains(step, saved);
        var again = new Automation();
        Assert.Equal("", Load(saved, again));
        Assert.Equal(saved, ProgramWriter.Save(again, _store));
    }

    /// <summary>A trigger's rate naming a state alone reads as that state's value and is written back as it was read.</summary>
    [Theory]
    [InlineData("    every pause run 1\n\n")]
    [InlineData("    when Radius on [ pad ] > reach every pause then run 1\n\n")]
    public void AStateAloneInATriggerIsItsValue(string trigger)
    {
        var program = new Automation();
        Assert.Equal("", Load(Program("wait 1s", trigger), program));
        var saved = ProgramWriter.Save(program, _store);
        Assert.Contains(trigger, saved);
        var again = new Automation();
        Assert.Equal("", Load(saved, again));
        Assert.Equal(saved, ProgramWriter.Save(again, _store));

        var every = program.Systems[0].Triggers[0] as EveryTrigger;
        if (every != null)
            Assert.Equal("pause", Assert.IsType<StateOperand>(every.IntervalExpression).Name);
    }

    /// <summary>A state named with its kind reads as its value too, and a setting alone still reads as the setting.</summary>
    [Fact]
    public void AStateWithItsKindIsItsValueAndASettingStaysASetting()
    {
        var program = new Automation();
        Assert.Equal("", Load(Program("wait state(pause)"), program));
        Assert.Equal("pause", Assert.IsType<StateOperand>(((Wait)program.Systems[0].Sequences[0].Steps[0]).Expression).Name);

        program = new Automation();
        Assert.Equal("", Load(Program("wait Delay"), program));
        var wait = (Wait)program.Systems[0].Sequences[0].Steps[0];
        Assert.Equal("Delay", wait.Setting);
        Assert.Null(wait.Expression);
    }

    /// <summary>A bare name a setting and a state share is ambiguous where a value goes, and each reads written with its kind.</summary>
    [Fact]
    public void ANameASettingAndAStateShareIsAmbiguous()
    {
        Assert.Contains("'shared' could be", Load(Program("wait shared"), new Automation()));

        var program = new Automation();
        Assert.Equal("", Load(Program("wait setting(shared)"), program));
        Assert.Equal("shared", ((Wait)program.Systems[0].Sequences[0].Steps[0]).Setting);
        var saved = ProgramWriter.Save(program, _store);
        Assert.Contains("wait setting(shared)", saved);

        program = new Automation();
        Assert.Equal("", Load(Program("wait state(shared)"), program));
        Assert.Contains("wait state(shared)", ProgramWriter.Save(program, _store));
    }

    /// <summary>A bare name a state shares with a choice of the type a value takes is ambiguous where that value goes, and each reads written with its kind.</summary>
    [Fact]
    public void ANameAStateAndAChoiceShareIsAmbiguous()
    {
        Assert.Contains("'outside' could be", Load(Choosing("set where to outside"), new Automation()));

        var program = new Automation();
        Assert.Equal("", Load(Choosing("set where to side(outside)"), program));
        Assert.Contains("set where to side(outside)", ProgramWriter.Save(program, _store));

        program = new Automation();
        Assert.Equal("", Load(Choosing("set where to state(outside)"), program));
        Assert.Equal("outside", ((SetState)program.Systems[0].Sequences[0].Steps[0]).From);
        Assert.Contains("set where to state(outside)", ProgramWriter.Save(program, _store));
    }

    /// <summary>A program in the current format declaring a type whose choice <c>outside</c> a state of that type also names, with one sequence doing <paramref name="step" />.</summary>
    static string Choosing(string step) =>
        ScriptFormat.Line + "\n\nsystem blueprint \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as MalTek.Airlock\n{\n"
        + "    type side = inside | outside\n\n"
        + "    let where = inside\n"
        + "    let outside = side(inside)\n\n"
        + "    sequence 1 {\n        " + step + "\n    }\n}\n";

    /// <summary>The state an expression reading one state alone in <paramref name="step" /> reads, or empty.</summary>
    static string Lone(Step step)
    {
        var wait = step as Wait;
        if (wait != null)
            return (wait.Expression as StateOperand)?.Name ?? "";

        var abort = step as Abort;
        if (abort != null)
            return (abort.Expression as StateOperand)?.Name ?? "";

        var act = step as Act;
        if (act != null)
            return act.Arguments.Count > 0 ? (act.Arguments[0].Tree as StateOperand)?.Name ?? "" : "";

        var worked = new List<Expression>();
        step.Worked(worked);
        var read = "";
        foreach (var tree in worked)
            tree.Walk(each => read = each is StateOperand state ? state.Name : read);
        return read;
    }
}
