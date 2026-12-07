using Sprocket.Host.SpaceEngineers.Framework.Game.Blocks;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Language.Format;
using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Host.SpaceEngineers.Framework.Language.Writing;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Running;
using Xunit;

namespace Sprocket.Tests;

/// <summary>A value of any type used where text is expected is converted to text, and <c>format</c> writes a number with the decimals asked for.</summary>
public class TextFromAnyValueTests
{
    /// <summary>A real is written with at most two decimals and no trailing zeros, halves away from zero, never as -0.</summary>
    [Theory]
    [InlineData(0.0279, "0.03")]
    [InlineData(12.5, "12.5")]
    [InlineData(3.0, "3")]
    [InlineData(0.125, "0.13")]
    [InlineData(-0.125, "-0.13")]
    [InlineData(-0.001, "0")]
    [InlineData(1234567.891, "1234567.89")]
    public void ARealIsTextWithAtMostTwoDecimals(double real, string text)
    {
        Assert.Equal(text, Literal.Of(real).AsText);
    }

    /// <summary>Every other kind of value is written as a player reads it, the same in every language.</summary>
    [Fact]
    public void EveryKindIsTextAsAPlayerReadsIt()
    {
        Assert.Equal("1250", Literal.Of(1250L).AsText);
        Assert.Equal("On", Literal.Of(true).AsText);
        Assert.Equal("Off", Literal.Of(false).AsText);
        Assert.Equal("1.5s", Literal.Of(Duration.OfTicks(90)).AsText);
        Assert.Equal("0.25s", Literal.Of(Duration.OfSeconds(0.25)).AsText);
        Assert.Equal("Airlock", Literal.Of("Airlock").AsText);
        Assert.Equal("inside", Literal.Name("inside").AsText);
    }

    /// <summary>A choice of a host type is written as the editor shows it: Sprocket's own with spaces for its hyphens, a mod's by the name it gives.</summary>
    [Fact]
    public void AChoiceIsTextByTheNameAPlayerReads()
    {
        Assert.Equal("ready to lock", Literal.Name("ready-to-lock", ChoiceTypes.LockStatus).AsText);

        var named = new ChoiceType("hover", "drive_mode", ["hold", "free-fall"], [() => "Holding", () => ""]);
        Assert.Equal("Holding", Literal.Name("hold", named).AsText);
        Assert.Equal("free-fall", Literal.Name("free-fall", named).AsText);
    }

    /// <summary>format gives text with exactly as many decimals as it is asked for, halves away from zero.</summary>
    [Theory]
    [InlineData(3.0, 2, "3.00")]
    [InlineData(0.0279, 4, "0.0279")]
    [InlineData(0.125, 2, "0.13")]
    [InlineData(2.5, 0, "3")]
    [InlineData(-2.5, 0, "-3")]
    public void FormatGivesExactlyTheDecimalsAskedFor(double given, long decimals, string text)
    {
        var format = new Function(FunctionKind.Format, new Expression[] { new Operand(Literal.Of(given)), new Operand(Literal.Of(decimals)) });

        Literal value;
        Assert.Equal(ExpressionFailure.None, format.Evaluate(null!, out value));
        Assert.Equal(ValueKind.Text, value.Kind);
        Assert.Equal(text, value.Text);

        ValueKind? kind;
        Assert.True(format.TypeOf(null!, out kind));
        Assert.Equal(ValueKind.Text, kind);
    }

    /// <summary>A number state shown on a screen, alone, joined to text or formatted, is shown as text.</summary>
    [Theory]
    [InlineData("count", "1250")]
    [InlineData("\"Rate: \" + rate", "Rate: 0.03")]
    [InlineData("format(rate, 4)", "0.0279")]
    [InlineData("busy", "On")]
    public void ANumberStateIsShownOnAScreen(string shown, string text)
    {
        var ship = new Rigged();
        var panel = ship.Rig.TextPanel(1, "Panel");
        var program = new Automation();
        Assert.Equal("", ProgramReader.Load(ScriptFormat.Line + "\n\n"
            + "let panel = block 'TextPanel/LargeTextPanel' [ 1 ]\n\n"
            + "system \"3c8f1a62-9d4e-4b07-a5c1-7e2b9f6d4a83\" as Works\n{\n"
            + "    let count = 1250\n"
            + "    let rate = 0.0279\n"
            + "    let busy = on\n\n"
            + "    every 1s run 1\n\n"
            + "    sequence 1 {\n"
            + "        call sprocket.show_text(" + shown + ") on [ panel ]\n"
            + "    }\n}\n", program, ship.World.Values));
        var runner = new AutomationRunner(program, ship.World);
        for (var frame = 1; frame <= 90; frame++)
        {
            ship.Tick();
            runner.Tick(frame);
        }

        Assert.Equal(text, panel.Text);
    }

    /// <summary>A text state set to a number holds the number as text.</summary>
    [Fact]
    public void ATextStateSetToANumberHoldsItAsText()
    {
        var ship = new Rigged();
        var program = new Automation();
        Assert.Equal("", ProgramReader.Load(ScriptFormat.Line + "\n\n"
            + "system \"7b2e4d91-3a6c-4f58-9e0d-2c5a8f1b6e47\" as Works\n{\n"
            + "    let count = 12.5\n"
            + "    let label = \"\"\n\n"
            + "    every 1s run 1\n\n"
            + "    sequence 1 {\n"
            + "        set label to count\n"
            + "    }\n}\n", program, ship.World.Values));
        var runner = new AutomationRunner(program, ship.World);
        for (var frame = 1; frame <= 90; frame++)
        {
            ship.Tick();
            runner.Tick(frame);
        }

        var system = program.Systems[0];
        var label = runner.States.Read(system, system.First, system.FindState("label")!);
        Assert.Equal(ValueKind.Text, label.Kind);
        Assert.Equal("12.5", label.Text);
    }

    /// <summary>
    /// A number written where a text state is set is read as its text, and a value written with the kind text, <c>text(4)</c>,
    /// is still trouble: the kind says what the value is, and 4 is no text.
    /// </summary>
    [Fact]
    public void ANumberWrittenForATextStateIsReadAsText()
    {
        const string body = "\n\nsystem \"4e9a2c71-5b3d-4f86-a1e7-9c0d3b5f2a68\" as Works\n{\n"
            + "    let label = \"Idle\"\n\n"
            + "    sequence 1 {\n"
            + "        set label to 2.50\n"
            + "    }\n}\n";
        var program = new Automation();
        Assert.Equal("", ProgramReader.Load(ScriptFormat.Line + body, program, new Values()));
        var set = (SetState)program.Systems[0].FindSequence(1)!.Steps[0];
        Assert.Equal(ValueKind.Text, set.Value.Kind);
        Assert.Equal("2.5", set.Value.Text);

        Assert.NotEqual("", ProgramReader.Load(ScriptFormat.Line + body.Replace("2.50", "text(4)"), new Automation(), new Values()));
    }

    /// <summary>
    /// A version 3 alpha 6 program has no <c>format</c>: a type of that name written as a kind, <c>format(short)</c>, reads as
    /// the type and is written in the current format quoted, which reads back as it was.
    /// </summary>
    [Fact]
    public void ATypeNamedFormatStaysATypeInAnOlderProgram()
    {
        const string body = "\n\nsystem \"1d7a3e5c-8b2f-4c69-a0e4-6f9b2d8c1a57\" as MalTek.Labels {\n"
            + "    type format = short | long\n"
            + "    type size = short | long\n\n"
            + "    let style = format(short)\n\n"
            + "    sequence 1 {\n"
            + "        set style to long\n"
            + "    }\n"
            + "}\n";
        var program = new Automation();
        var values = new Values();
        Assert.Equal("", ProgramReader.Load("sprocket 3 alpha 6" + body, program, values));
        Assert.Equal("format", program.Systems[0].FindState("style")!.Type);

        var written = ProgramWriter.Save(program, values);
        Assert.StartsWith(ScriptFormat.Line, written);
        Assert.Contains("    let style = 'format'(short)\n", written);

        var again = new Automation();
        Assert.Equal("", ProgramReader.Load(written, again, values));
        Assert.Equal(written, ProgramWriter.Save(again, values));

        Assert.NotEqual("", ProgramReader.Load(ScriptFormat.Line + body, new Automation(), new Values()));
    }
}
