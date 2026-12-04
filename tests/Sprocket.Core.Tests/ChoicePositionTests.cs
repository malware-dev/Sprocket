using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Host.SpaceEngineers.Framework.Language.Writing;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Xunit;

namespace Sprocket.Tests;

/// <summary>A choice written as its position in its type, a whole number from 0, reads as that choice wherever the type is known.</summary>
public class ChoicePositionTests
{
    readonly Values _store = new();

    static string Program(string lets, string steps) => "sprocket 3 alpha 7\n\n"
        + "system blueprint \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as Positions\n{\n"
        + "    type side = inside | outside\n\n"
        + lets
        + "    let where = inside\n"
        + "    let lit = off\n\n"
        + "    sequence 1 {\n" + steps + "    }\n}\n";

    string Load(string text, out AutomationSystem system)
    {
        var program = new Automation();
        var problems = ProgramReader.Load(text, program, _store);
        system = program.Systems.Count > 0 ? program.Systems[0] : null!;
        return problems;
    }

    string Written(string steps, string lets = "")
    {
        Assert.Equal("", Load(Program(lets, steps), out var system));
        return ProgramWriter.Blueprint(system);
    }

    /// <summary>A state given or compared with a position holds the choice at it, and is written with the choice.</summary>
    [Theory]
    [InlineData("        set where to 1\n", "set where to outside")]
    [InlineData("        set where to side(1)\n", "set where to outside")]
    [InlineData("        set lit to 1\n", "set lit to on")]
    [InlineData("        set lit to flag(0)\n", "set lit to off")]
    [InlineData("        if where == 0 then {\n            set lit to on\n        }\n", "if where == inside then {")]
    public void AStateTakesTheChoiceAtAPosition(string steps, string written)
    {
        Assert.Contains(written, Written(steps));
    }

    /// <summary>Inside an expression, a position stands for the choice where a flag or the type of what it is compared with is taken.</summary>
    [Theory]
    [InlineData("        if where == 1 and lit then {\n            set lit to off\n        }\n", "if where == outside and lit then {")]
    [InlineData("        if not 0 or lit then {\n            set lit to off\n        }\n", "if not off or lit then {")]
    [InlineData("        set lit to where != 0 and 1\n", "set lit to where != inside and on")]
    public void AnExpressionTakesTheChoiceAtAPosition(string steps, string written)
    {
        Assert.Contains(written, Written(steps));
    }

    /// <summary>A condition that is a position alone is the flag at it.</summary>
    [Fact]
    public void AConditionTakesTheFlagAtAPosition()
    {
        Assert.Contains("if on then {", Written("        if 1 then {\n            set lit to off\n        }\n"));
    }

    /// <summary>A setting's value given as a position is the choice at it.</summary>
    [Fact]
    public void ASettingTakesTheChoiceAtAPosition()
    {
        var written = Written("        set lit to setting(Home) == inside\n", "    optional slot Home expects side = 1\n\n");
        Assert.Contains("expects side = outside", written);
    }

    /// <summary>A position no choice is at is an error that says so.</summary>
    [Theory]
    [InlineData("        set where to 2\n", "no choice at position 2 in side.")]
    [InlineData("        set where to side(5)\n", "no choice at position 5 in side.")]
    [InlineData("        set lit to 2\n", "no choice at position 2 in flag.")]
    public void APositionWithNoChoiceIsAnError(string steps, string said)
    {
        Assert.Contains(said, Load(Program("", steps), out _));
    }

    /// <summary>A choice of one type is never another's, whatever its position.</summary>
    [Fact]
    public void AChoiceOfAnotherTypeIsNotTakenByPosition()
    {
        Assert.NotEqual("", Load(Program("", "        set where to flag(1)\n"), out _));
    }
}
