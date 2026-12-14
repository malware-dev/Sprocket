using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>A form's values, given as values, are what its line of values reads back as, and an expression stays whole.</summary>
public class FieldValuesTests
{
    static Field Text(string name)
    {
        var field = Field.Called(name);
        field.Entry = FieldInput.Text;
        return field;
    }

    static Field Word(string name) => Field.Among(name, new[] { "each", "in total" }, new[] { "each", "total" });

    static Field Duration(string name)
    {
        var field = Field.Called(name);
        field.Edits = FieldEditor.Duration;
        return field;
    }

    static FieldSet Form(IList<Field> fields, params string[] typed)
    {
        var form = new FieldSet { Sourced = _ => true };
        form.Show(fields, typed, new ColorOffer(new Hsv[0], null, null), new Texts());
        return form;
    }

    static void SameAsTheLine(FieldSet form, IList<Field> fields)
    {
        var line = FieldSet.Read(form.Answer, fields, form.Holding());
        var values = form.Values;
        Assert.True(line.Count == values.Count, "line: " + string.Join(" | ", line.ConvertAll(v => v.Kind + ":" + v.Said)) + " form: " + string.Join(" | ", values.ConvertAll(v => v.Kind + ":" + v.Said)) + " answer: " + form.Answer);
        for (var i = 0; i < line.Count; i++)
        {
            Assert.True(StateMentions.Same(line[i], values[i]), $"value {i}: the line reads {line[i].Kind} {line[i].Said}, the form gives {values[i].Kind} {values[i].Said}");
            Assert.Equal(line[i].Value.Bits, values[i].Value.Bits);
        }
    }

    /// <summary>Numbers, text, a chosen word, a duration and a value left empty are given as the line reads them.</summary>
    [Theory]
    [InlineData("3", "Open \"now\"", "in total", "2s")]
    [InlineData("2.5", "42", "each", "30t")]
    [InlineData("", "", "", "")]
    [InlineData("-1", "a, b", "each", "")]
    [InlineData("first bin, second", "x", "each", "1s")]
    public void ValuesAreWhatTheLineReads(string number, string text, string word, string duration)
    {
        var fields = new[] { Field.Called("speed"), Text("words"), Word("speed for"), Duration("delay") };
        SameAsTheLine(Form(fields, number, text, word, duration), fields);
    }

    /// <summary>A color is given as the channels the line spells it in, and a form of one value as that value alone, or none.</summary>
    [Theory]
    [InlineData("#FF8000", "Shut")]
    [InlineData("", "Shut")]
    [InlineData("#102030", "")]
    public void AColorAndALoneValueAreWhatTheLineReads(string color, string text)
    {
        var colored = new[] { Field.Holding("color", FieldEditor.Color, 3), Text("words") };
        SameAsTheLine(Form(colored, color, text), colored);

        var alone = new[] { Text("words") };
        SameAsTheLine(Form(alone, text), alone);
    }

    /// <summary>A setting standing in for a value is given as that setting, written with its kind, as the line writes it.</summary>
    [Fact]
    public void ASettingIsGivenAsTheLineGivesIt()
    {
        var fields = new[] { Field.Called("speed"), Text("words") };
        var form = Form(fields, "3", "Shut");
        form.Choose(0, "Speed", "1");
        SameAsTheLine(form, fields);
        Assert.Equal(ValueKind.Setting, form.Values[0].Kind);
    }

    /// <summary>An expression the form holds is given whole, whatever text beside it says the same words.</summary>
    [Fact]
    public void AnExpressionIsGivenWhole()
    {
        var fields = new[] { Text("before"), Field.Called("speed") };
        var tree = new Arithmetic(Operator.Add,
            new Operand(Literal.Setting("Count")), new Operand(Literal.Of(1L)));
        var form = Form(fields, tree.Written, "");
        form.Hold(1, Literal.Worked(tree), tree.Written);

        var values = form.Values;
        Assert.Equal(2, values.Count);
        Assert.Equal(ValueKind.Text, values[0].Kind);
        Assert.Equal(tree.Written, values[0].Text);
        Assert.True(values[1].IsExpression);
        Assert.Same(tree, values[1].Tree);
    }
}
