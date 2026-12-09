using Lumel.Text;
using Sprocket.Host.SpaceEngineers.Features.Callouts;
using Sprocket.Host.SpaceEngineers.Framework.Game.Players;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Versioning;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>The news window: when it opens by itself, what it lists, and the mark in the heading bar that opens it again.</summary>
public class NewsTests
{
    static readonly ModRelease Before = new ModRelease(1, 0);

    /// <summary>A screen on the home page, opened again for a player last shown the news of release 1.0, as one is after an update.</summary>
    static Screen AfterAnUpdate()
    {
        var screen = Screen.Fresh();
        screen.Scene.MeetNews();
        return screen.Run(3);
    }

    /// <summary>Presses the cross in the news window's corner, the one way it is closed.</summary>
    internal static void CloseNews(Screen screen)
    {
        var cross = Target.Within(screen.Editor.News!).OfType<Lumel.Images.Glyph>().Single(glyph => glyph.Symbol == Symbols.Close);
        var at = ExpressionBuilderTests.Middle(cross);
        screen.Do(ExpressionBuilderTests.Say(at.X), ExpressionBuilderTests.Say(at.Y), "tick", "3");
    }

    /// <summary>After an update the news opens by itself, before any callout, and records the current release as shown.</summary>
    [Fact]
    public void TheNewsOpensByItselfAfterAnUpdateBeforeTheCallouts()
    {
        var screen = AfterAnUpdate();
        var texts = screen.Editor.Texts;

        Assert.NotNull(screen.Editor.News);
        Assert.True(screen.Shows(texts.NewsTitle), screen.Dump);
        Assert.Null(screen.Editor.Callouts.Shown);
        Assert.Equal(ModVersion.Release, screen.Player().NewsShown);
    }

    /// <summary>Closing the news lets the callouts hang.</summary>
    [Fact]
    public void TheCalloutsFollowOnceTheNewsCloses()
    {
        var screen = AfterAnUpdate();
        NewsTests.CloseNews(screen);

        Assert.Null(screen.Editor.News);
        Assert.Equal("exit", screen.Editor.Callouts.Shown?.Id);
    }

    /// <summary>Every release is listed, newest first, each line its own news text, and those not shown before are marked new.</summary>
    [Fact]
    public void TheNewsListsEveryReleaseNewestFirstWithTheUnreadMarked()
    {
        var screen = AfterAnUpdate();
        var texts = screen.Editor.Texts;

        Assert.Equal(new[] { new ModRelease(1, 2), new ModRelease(1, 1) }, screen.Editor.Callouts.Releases);
        Assert.True(screen.Shows(texts.NewsUnread), screen.Dump);
        var page = screen.Editor.News!.Within().OfType<RichText>().Select(text => text.Markdown).Single(text => text != null && text.Contains("- "));
        Assert.True(page.IndexOf(texts.NewsExit, StringComparison.Ordinal) < page.IndexOf(texts.NewsShare, StringComparison.Ordinal), page);
        foreach (var news in CalloutBook.All)
            Assert.Contains("- " + news.News(texts) + "\n", page);
    }

    /// <summary>The news never says what a callout says: each has a line of its own.</summary>
    [Fact]
    public void NoNewsLineIsACalloutsText()
    {
        var texts = Screen.Fresh().Editor.Texts;
        foreach (var news in CalloutBook.All)
        {
            foreach (var place in news.Places)
                Assert.NotEqual(news.Said(texts, place), news.News(texts));
        }
    }

    /// <summary>The news opens once: opened again by the same player, it stays shut.</summary>
    [Fact]
    public void TheNewsOpensByItselfOnce()
    {
        var screen = AfterAnUpdate();
        NewsTests.CloseNews(screen);
        screen.Scene.OpenFor(screen.Player());
        screen.Run(3);

        Assert.Null(screen.Editor.News);
    }

    /// <summary>The box at its foot stops it opening by itself after an update, and the mark still opens it, its dot saying something is unread until it does.</summary>
    [Fact]
    public void TheBoxStopsOnlyTheOpeningByItself()
    {
        var screen = AfterAnUpdate();
        var texts = screen.Editor.Texts;
        screen.Do("press", texts.NewsQuiet);
        CloseNews(screen);
        Assert.False(screen.Player().News);

        screen.Scene.OpenFor(new PlayerSettings(true, Before, newsShown: Before, news: false));
        screen.Run(3);
        Assert.Null(screen.Editor.News);
        Assert.Equal("exit", screen.Editor.Callouts.Shown?.Id);
        Assert.Single(screen.Marks(Symbols.News));
        Assert.Single(screen.Marks(Symbols.Disc));

        screen.Do("press", Symbols.News).Run(3);
        Assert.NotNull(screen.Editor.News);
        Assert.Empty(screen.Marks(Symbols.Disc));
    }

    /// <summary>A player new to Sprocket meets no news: the current release is recorded as shown.</summary>
    [Fact]
    public void APlayerNewToSprocketMeetsNoNews()
    {
        var screen = Screen.Fresh();
        screen.Scene.OpenFor(PlayerSettings.NewPlayer);
        screen.Run(3);

        Assert.Null(screen.Editor.News);
        Assert.Equal(ModVersion.Release, screen.Player().NewsShown);
    }
}
