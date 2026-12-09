using Sprocket.Host.SpaceEngineers.Framework.Language.Format;
using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Host.SpaceEngineers.Framework.Language.Writing;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Xunit;

namespace Sprocket.Tests;

/// <summary>
/// <c>missing</c> stands for a part not given yet: it reads, is written back as it was, and marks its step or trigger as
/// unfinished; a program from a draft before it names things <c>missing</c> as with any other word.
/// </summary>
public class MissingPartsTests
{
    const string Identity = "3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43";

    static string Head(string version) => version + "\n\nsystem blueprint \"" + Identity + "\" as MalTek.Airlock\n{\n"
        + "    required slot pad expects InteriorLight\n"
        + "    optional slot Delay expects duration = 1s\n\n"
        + "    type side = inside | outside\n\n"
        + "    let lit = off\n\n";

    static string Program(string step, string? version = null) =>
        Head(version ?? ScriptFormat.Line) + "    sequence 1 {\n        " + step + "\n    }\n}\n";

    readonly Values _store = new();

    Automation Read(string text)
    {
        var program = new Automation();
        Assert.Equal("", ProgramReader.Load(text, program, _store));
        return program;
    }

    string Written(string step)
    {
        var saved = ProgramWriter.Save(Read(Program(step)), _store);
        var lines = saved.Split('\n');
        var at = Array.IndexOf(lines, "    sequence 1 {");
        return lines[at + 1].Trim();
    }

    /// <summary>A step holding <c>missing</c> where it takes a value or an operand reads back as the same text.</summary>
    [Theory]
    [InlineData("set Radius on [ pad ] to missing")]
    [InlineData("set Radius on [ pad ] to missing + 2")]
    [InlineData("call sprocket.label(missing) on [ pad ]")]
    [InlineData("call sprocket.label(\"Level \" + missing) on [ pad ]")]
    [InlineData("wait missing")]
    [InlineData("wait missing * 2")]
    [InlineData("set lit to missing")]
    [InlineData("set lit to flag(missing)")]
    [InlineData("set Radius on [ pad ] to round(missing, 0)")]
    [InlineData("if missing then {")]
    [InlineData("if lit == missing and missing then {")]
    [InlineData("if (count > missing) then {")]
    [InlineData("if (missing < 3) then {")]
    [InlineData("if any missing on [ pad ] == on then {")]
    public void MissingIsWrittenBackAsItIsRead(string step)
    {
        var text = step.EndsWith("{") ? step + "\n        }" : step;
        var written = Written(text);
        Assert.Equal(step, written);
    }

    /// <summary>A comparison written without parentheses with <c>missing</c> on a side reads as the condition it is.</summary>
    [Theory]
    [InlineData("if lit == missing then {", "if (lit == missing) then {")]
    [InlineData("if missing != on then {", "if (missing != on) then {")]
    public void AComparisonWithMissingReadsAsItsCondition(string step, string written)
    {
        Assert.Equal(written, Written(step + "\n        }"));
    }

    /// <summary>A step whose member or sequence is not given yet reads back as the same text, and is unfinished.</summary>
    [Theory]
    [InlineData("call missing on [ pad ]")]
    [InlineData("call missing on []")]
    [InlineData("set missing on [ pad ] to on")]
    [InlineData("run missing")]
    [InlineData("stop missing")]
    [InlineData("set missing to 3")]
    [InlineData("set missing to lit")]
    [InlineData("set missing to missing")]
    public void AStepMissingItsMemberOrSequenceIsWrittenBack(string step)
    {
        Assert.Equal(step, Written(step));
        Assert.True(MissingParts.In(Read(Program(step)).Systems[0].Sequences[0].Steps[0]));
    }

    /// <summary>A trigger whose signal, member or sequence is not given yet reads back as the same text, and is unfinished. One naming no signal at all is a trigger with nothing in it yet, checked as one.</summary>
    [Theory]
    [InlineData("whenever missing then run 1", false)]
    [InlineData("whenever missing on [ pad ] then run 1", true)]
    [InlineData("whenever missing then run missing", true)]
    [InlineData("when missing then run 1", true)]
    [InlineData("when (count > missing) then run 1", true)]
    [InlineData("every missing run 1", true)]
    [InlineData("every 1s run missing", true)]
    public void ATriggerMissingAPartIsWrittenBack(string trigger, bool unfinished)
    {
        var text = Program("wait 1s").Replace("    sequence 1 {", "    " + trigger + "\n\n    sequence 1 {");
        var program = Read(text);
        Assert.Equal(unfinished, MissingParts.In(program.Systems[0].Triggers[0]));
        Assert.Contains("    " + trigger + "\n", ProgramWriter.Save(program, _store));
    }

    /// <summary>A program writes <c>missing</c> with the type its place has no other way to say: a state's starting value.</summary>
    [Fact]
    public void AStateStartingMissingKeepsItsType()
    {
        var text = Head(ScriptFormat.Line).Replace("let lit = off", "let count = integer(missing)\n    let where = side(missing)") + "}\n";
        var program = Read(text);
        var saved = ProgramWriter.Save(program, _store);
        Assert.Contains("let count = integer(missing)", saved);
        Assert.Contains("let where = side(missing)", saved);
    }

    /// <summary><c>missing</c> with a type that is neither built in nor declared is trouble.</summary>
    [Fact]
    public void MissingWithAnUnknownTypeIsTrouble()
    {
        var program = new Automation();
        Assert.NotEqual("", ProgramReader.Load(Program("set Radius on [ pad ] to gearbox(missing)"), program, _store));
    }

    /// <summary>A step or a trigger holding <c>missing</c> anywhere is unfinished; one without it is not.</summary>
    [Fact]
    public void MissingMarksItsStepAndTriggerUnfinished()
    {
        var text = Program("wait missing * 2").Replace("    sequence 1 {", "    every missing run 1\n\n    sequence 1 {");
        var system = Read(text).Systems[0];
        Assert.True(MissingParts.In(system.Sequences[0].Steps[0]));
        Assert.True(MissingParts.In(system.Triggers[0]));

        var whole = Read(Program("wait 2s")).Systems[0];
        Assert.False(MissingParts.In(whole.Sequences[0].Steps[0]));
    }

    /// <summary>
    /// A setting or slot a player named <c>missing</c> in a draft before the keyword is written back quoted wherever a name
    /// stands bare, so it reads again as that name and never as a part not given yet.
    /// </summary>
    [Theory]
    [InlineData("    optional slot missing expects duration = 1s\n", "wait missing", "wait 'missing'")]
    [InlineData("    optional slot missing expects text = \"Jammed\"\n", "abort saying missing", "abort saying 'missing'")]
    [InlineData("    optional slot missing expects duration = 1s\n", "every missing run 1", "every 'missing' run 1")]
    [InlineData("    optional slot missing expects signal\n", "whenever missing then run 1", "whenever 'missing' then run 1")]
    public void ANameSpelledMissingIsWrittenQuoted(string declared, string line, string written)
    {
        var step = !line.StartsWith("every", StringComparison.Ordinal) && !line.StartsWith("whenever", StringComparison.Ordinal);
        var text = "sprocket 3 alpha 3\n\nsystem blueprint \"" + Identity + "\" as MalTek.Airlock\n{\n" + declared + "\n"
            + (step ? "" : "    " + line + "\n\n")
            + "    sequence 1 {\n" + (step ? "        " + line + "\n" : "        wait 2s\n") + "    }\n}\n";

        var saved = ProgramWriter.Save(Read(text), _store);
        Assert.Contains(written, saved);

        var again = Read(saved).Systems[0];
        Assert.DoesNotContain(again.Sequences[0].Steps, MissingParts.In);
        Assert.DoesNotContain(again.Triggers, MissingParts.In);
    }

    /// <summary>A program from the draft before <c>missing</c> reads the word as a name: here the state it names.</summary>
    [Fact]
    public void AnEarlierDraftReadsMissingAsAName()
    {
        var text = Program("set lit to missing", "sprocket 3 alpha 3").Replace("let lit = off", "let lit = off\n    let missing = on");
        var program = Read(text);
        var step = (SetState)program.Systems[0].Sequences[0].Steps[0];
        Assert.False(step.Expression != null && MissingParts.Holds(step.Expression));

        var saved = ProgramWriter.Save(program, _store);
        Assert.Equal("set lit to 'missing'", saved.Split('\n').Single(line => line.Contains("set lit")).Trim());
        var again = (SetState)Read(saved).Systems[0].Sequences[0].Steps[0];
        Assert.False(again.Expression != null && MissingParts.Holds(again.Expression));
    }
}
