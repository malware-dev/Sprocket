using Lumel;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>
/// A condition built as an expression reads in a row as a test of a state does: each comparison in its words, and each
/// state among the words on its pill under its mark, as a value built as an expression shows them.
/// </summary>
public class ConditionWordsTests
{
    const string Head = "sprocket 3 alpha 6\n\n"
        + "system \"3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43\" as Airlock\n{\n"
        + "    let count = 0\n"
        + "    let limit = 3\n"
        + "    let ready = off\n\n";

    /// <summary>An if comparing a state with a calculation says "is" and shows both states on their pills.</summary>
    [Fact]
    public void AnIfsComparisonReadsInWordsWithItsStatesOnPills()
    {
        var screen = StateEditingTests.OnSequence(Head + "    sequence 1 {\n        if count == limit + 1 then {\n        }\n    }\n}\n", out _);
        var editor = screen.Editor;

        Assert.Equal("if count is limit + 1", editor.Reads(0));
        AssertSays(Condition(editor.StepRows()[0]), "count is limit + 1", "count", "limit");
    }

    /// <summary>A when comparing a state with a calculation reads as an if does.</summary>
    [Fact]
    public void AWhensComparisonReadsInWordsWithItsStatesOnPills()
    {
        var screen = StateEditingTests.OnSystem(Head + "    when count == limit + 1 then run 1\n\n    sequence 1 {\n    }\n}\n", out _);
        var editor = screen.Editor;

        Assert.Equal("When count is limit + 1", editor.Says(0));
        AssertSays(Condition(editor.Triggers()[0]), "count is limit + 1", "count", "limit");
    }

    /// <summary>Comparisons joined by and each say their own words, and every state among them is on its pill.</summary>
    [Fact]
    public void AJoinedConditionSaysEachComparisonInWords()
    {
        var screen = StateEditingTests.OnSequence(Head + "    sequence 1 {\n        if count > limit and ready == on then {\n        }\n    }\n}\n", out _);
        var editor = screen.Editor;

        Assert.Equal("if count is above limit and ready is on", editor.Reads(0));
        AssertSays(Condition(editor.StepRows()[0]), "count is above limit and ready is on", "count", "limit", "ready");
    }

    /// <summary>An ordering reads in the words a test of a state asks it in: below, at least.</summary>
    [Theory]
    [InlineData("count < limit * 2", "count is below limit × 2")]
    [InlineData("count >= limit - 1", "count is at least limit - 1")]
    public void AnOrderingReadsInItsWords(string condition, string reads)
    {
        var screen = StateEditingTests.OnSequence(Head + "    sequence 1 {\n        if " + condition + " then {\n        }\n    }\n}\n", out _);
        var editor = screen.Editor;

        Assert.Equal("if " + reads, editor.Reads(0));
        AssertSays(Condition(editor.StepRows()[0]), reads, "count", "limit");
    }

    /// <summary>The first chip of <paramref name="row" /> that says names in pieces, which is its condition.</summary>
    static SlotPieces Condition(Element row)
    {
        return row.Within().OfType<SlotChip>().First(chip => chip.IsVisible && chip.Pieces.Children.OfType<MarkedName>().Any()).Pieces;
    }

    /// <summary>Asserts <paramref name="pieces" /> read <paramref name="reads" />, naming <paramref name="states" /> in order, each a state on its pill.</summary>
    internal static void AssertSays(SlotPieces pieces, string reads, params string[] states)
    {
        Assert.Equal(reads, pieces.Text);
        var named = pieces.Children.OfType<MarkedName>().ToList();
        Assert.Equal(states, named.Select(name => name.Name));
        foreach (var name in named)
        {
            Assert.Equal(Symbols.State, name.Mark);
            Assert.True(name.Pill, $"{name.Name} is not on a pill");
        }
    }
}
