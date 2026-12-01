using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>A name a player gave reads as a name in any sentence, whatever it is called.</summary>
public class NamedTextTests
{
    /// <summary>A name is a span of its kind's class, which the screens draw with the kind's mark.</summary>
    [Fact]
    public void ANameIsASpanOfItsKind()
    {
        var said = NamedText.Fill("{state} had no starting value.", NamedText.Name("state", MarkImages.State, "nothing"));

        Assert.Equal("[nothing]{.state} had no starting value\\.", said);
        Assert.Equal("\"nothing\" had no starting value.", NamedText.Plain(said));
    }

    /// <summary>A name holding Markdown's own characters shows as written, and its quotes go around the whole of it.</summary>
    [Fact]
    public void ANameWithMarkupInItShowsAsWritten()
    {
        var said = NamedText.Fill("{block} was lost.", NamedText.Name("block", MarkImages.Block, "a*b_[c]`d"));

        Assert.Equal("\"a*b_[c]`d\" was lost.", NamedText.Plain(said));
    }

    /// <summary>A name that reads like a place in the template is never filled again.</summary>
    [Fact]
    public void ANameLikeAPlaceIsNotFilledAgain()
    {
        var said = NamedText.Fill("{block} stops {sequence}.", NamedText.Name("block", MarkImages.Block, "{sequence}"),
            NamedText.Name("sequence", MarkImages.Sequence, "Cycle"));

        Assert.Equal("\"{sequence}\" stops \"Cycle\".", NamedText.Plain(said));
    }

    /// <summary>A place no part fills keeps its braces, shown as written.</summary>
    [Fact]
    public void APlaceNothingFillsStaysAsWritten()
    {
        Assert.Equal("Step {step} of 3.", NamedText.Plain(NamedText.Fill("Step {step} of 3.")));
    }

    /// <summary>An empty name leaves its place empty, with no mark.</summary>
    [Fact]
    public void AnEmptyNameLeavesNothing()
    {
        Assert.Equal("Lost.", NamedText.Plain(NamedText.Fill("{block}Lost.", NamedText.Name("block", MarkImages.Block, ""))));
    }
}
