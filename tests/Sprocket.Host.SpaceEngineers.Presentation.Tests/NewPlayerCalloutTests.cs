using Sprocket.Host.SpaceEngineers.Features.Callouts;
using Sprocket.Host.SpaceEngineers.Framework.Game.Players;
using Sprocket.Host.SpaceEngineers.Framework.Versioning;
using VRage.Game.ModAPI.Ingame.Utilities;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>A player this machine holds nothing of, as on a fresh installation, explores without callouts; a player it holds anything of is offered what is new.</summary>
public class NewPlayerCalloutTests
{
    static string[] LogicSystem => new[] { "press", "+ logic system", "type", "Airlock", "enter" };

    static readonly ModRelease Earlier = new ModRelease(ModVersion.Major, ModVersion.Minor - 1);

    static readonly ModRelease Later = new ModRelease(ModVersion.Major, ModVersion.Minor + 1);

    /// <summary>The file <paramref name="text" /> as the game reads it.</summary>
    static MyIni Ini(string text)
    {
        var ini = new MyIni();
        Assert.True(ini.TryParse(text));
        return ini;
    }

    /// <summary>A callout of each release, around the current one.</summary>
    static Callout[] AroundNow => new[]
    {
        new Callout("old", Earlier, _ => "", _ => "", CalloutPlace.HeaderShare),
        new Callout("now", ModVersion.Release, _ => "", _ => "", CalloutPlace.HeaderShare),
        new Callout("other", ModVersion.Release, _ => "", _ => "", CalloutPlace.LibraryImport)
    };

    /// <summary>A book of <paramref name="all" /> whose player's choices live in <paramref name="held" />, as the game keeps them in the file.</summary>
    static CalloutBook Book(Callout[] all, PlayerSettings[] held)
    {
        var book = new CalloutBook(all);
        book.Saving(() => held[0], kept => held[0] = kept);
        return book;
    }

    /// <summary>A screen on the page the script ends on, opened again for the player <paramref name="player" />.</summary>
    static Screen OpenedFor(PlayerSettings player, params string[] script)
    {
        var screen = Screen.Fresh(script);
        screen.Scene.OpenFor(player);
        return screen.Run(3);
    }

    /// <summary>No file, an empty file, and a file with only the settings for every world all hold nothing of the player.</summary>
    [Fact]
    public void AFileWithoutThePlayersSectionMeansANewPlayer()
    {
        Assert.True(PlayerSettings.From(null).IsNewPlayer);
        Assert.True(PlayerSettings.From(Ini("")).IsNewPlayer);
        Assert.True(PlayerSettings.From(Ini("[Sprocket]\ndeveloperMode=true\n")).IsNewPlayer);
        Assert.True(PlayerSettings.NewPlayer.IsNewPlayer);
        Assert.True(PlayerSettings.NewPlayer.Tips);
        Assert.Null(PlayerSettings.NewPlayer.Seen);
        Assert.Empty(PlayerSettings.NewPlayer.Dismissed);
    }

    /// <summary>Any line of the player's own, even an empty section of it, means a player who has used Sprocket before.</summary>
    [Theory]
    [InlineData("[Player]\n")]
    [InlineData("[Player]\ntips=false\n")]
    [InlineData("[Player]\ntips=true\n")]
    [InlineData("[Player]\ndismissed=share\n")]
    [InlineData("[Player]\nseen=1\n")]
    [InlineData("[Player]\nseen=1.1\n")]
    [InlineData("[Player]\ncallouts=false\n")]
    [InlineData("[Sprocket]\ndeveloperMode=true\n[Player]\ntips=false\n")]
    public void AnyLineOfThePlayersOwnMeansAnExistingPlayer(string text)
    {
        Assert.False(PlayerSettings.From(Ini(text)).IsNewPlayer);
    }

    /// <summary>Choices made from a new player's are a known player's.</summary>
    [Fact]
    public void ChoicesMadeAreNoLongerANewPlayers()
    {
        Assert.False(PlayerSettings.NewPlayer.WithTips(false).IsNewPlayer);
        Assert.False(PlayerSettings.NewPlayer.WithTips(true).IsNewPlayer);
        Assert.False(PlayerSettings.NewPlayer.WithSeen(ModVersion.Release).IsNewPlayer);
        Assert.False(PlayerSettings.NewPlayer.WithDismissed("share").IsNewPlayer);
    }

    /// <summary>A new player has no callout due, of any release, and the current release is recorded as seen at once.</summary>
    [Fact]
    public void ANewPlayerHasNoCalloutDueAndTheReleaseIsRecorded()
    {
        var held = new[] { PlayerSettings.NewPlayer };
        var book = Book(AroundNow, held);

        book.Begin();

        Assert.Empty(book.Due);
        Assert.Equal(ModVersion.Release, held[0].Seen);
        Assert.False(held[0].IsNewPlayer);
        Assert.Equal(ModVersion.Release, held[0].NewsShown);
        Assert.False(book.NewsDue);
        Assert.Empty(held[0].Dismissed);
        Assert.True(held[0].Tips);
    }

    /// <summary>A new player who opens the editor again still has nothing due.</summary>
    [Fact]
    public void ANewPlayerOpeningAgainStillHasNothingDue()
    {
        var held = new[] { PlayerSettings.NewPlayer };
        var book = Book(AroundNow, held);

        book.Begin();
        book.Begin();
        book.Begin();

        Assert.Empty(book.Due);
        Assert.Equal(ModVersion.Release, held[0].Seen);
    }

    /// <summary>A new player who turns tips off after the editor first opens keeps tips off and the release recorded, with nothing due.</summary>
    [Fact]
    public void ANewPlayersTipsChoiceSurvivesTheRecord()
    {
        var held = new[] { PlayerSettings.NewPlayer };
        var book = Book(AroundNow, held);

        book.Begin();
        held[0] = held[0].WithTips(false);
        book.Begin();

        Assert.Empty(book.Due);
        Assert.False(held[0].Tips);
        Assert.Equal(ModVersion.Release, held[0].Seen);
    }

    /// <summary>A player new on this release is offered the next release's callouts once it arrives, as any player who has caught up is.</summary>
    [Fact]
    public void ANewPlayerIsOfferedTheNextRelease()
    {
        var all = new[]
        {
            new Callout("now", ModVersion.Release, _ => "", _ => "", CalloutPlace.HeaderShare),
            new Callout("next", Later, _ => "", _ => "", CalloutPlace.HeaderShare)
        };
        var held = new[] { PlayerSettings.NewPlayer };
        var book = Book(all, held);

        // Opening on this release records it and offers nothing, the next release's callout included.
        book.Begin();
        Assert.Empty(book.Due);

        // What the file then holds is a player who has seen this release, who is offered only what came later.
        book.Begin();
        Assert.Equal(new[] { "next" }, book.Due.Select(callout => callout.Id));
    }

    /// <summary>An existing player with no release recorded is offered the current release's callouts, and only those not dismissed.</summary>
    [Fact]
    public void AnExistingPlayerWithNoReleaseRecordedIsOfferedTheCurrentOne()
    {
        var tipsOnly = new[] { PlayerSettings.From(Ini("[Player]\ntips=false\n")) };
        var book = Book(AroundNow, tipsOnly);
        book.Begin();
        Assert.Equal(new[] { "now", "other" }, book.Due.Select(callout => callout.Id));
        Assert.Null(tipsOnly[0].Seen);

        var oneDismissed = new[] { PlayerSettings.From(Ini("[Player]\ndismissed=now\n")) };
        book = Book(AroundNow, oneDismissed);
        book.Begin();
        Assert.Equal(new[] { "other" }, book.Due.Select(callout => callout.Id));

        var allDismissed = new[] { PlayerSettings.From(Ini("[Player]\ndismissed=now,other\n")) };
        book = Book(AroundNow, allDismissed);
        book.Begin();
        Assert.Empty(book.Due);
        Assert.Equal(ModVersion.Release, allDismissed[0].Seen);
    }

    /// <summary>An existing player who has seen an earlier release is offered everything since, and one who has seen this one or a later one nothing.</summary>
    [Fact]
    public void AnExistingPlayerIsOfferedWhatCameAfterTheReleaseSeen()
    {
        var earlier = new[] { PlayerSettings.From(Ini($"[Player]\nseen={Earlier.Text}\n")) };
        var book = Book(AroundNow, earlier);
        book.Begin();
        Assert.Equal(new[] { "now", "other" }, book.Due.Select(callout => callout.Id));

        var current = new[] { PlayerSettings.From(Ini($"[Player]\nseen={ModVersion.Release.Text}\n")) };
        book = Book(AroundNow, current);
        book.Begin();
        Assert.Empty(book.Due);

        var later = new[] { PlayerSettings.From(Ini($"[Player]\nseen={Later.Text}\n")) };
        book = Book(AroundNow, later);
        book.Begin();
        Assert.Empty(book.Due);
        Assert.Equal(Later, later[0].Seen);
    }

    /// <summary>What a new player's first opening writes is the release seen, beside every other section of the file, and reads back as an existing player who has caught up.</summary>
    [Fact]
    public void TheRecordIsWrittenBesideTheRestOfTheFile()
    {
        var file = Ini("[Sprocket]\ndeveloperMode=true\n");
        var held = new[] { PlayerSettings.From(file) };
        Assert.True(held[0].IsNewPlayer);

        Book(AroundNow, held).Begin();
        held[0].Write(file);

        var text = file.ToString();
        Assert.Contains("developerMode=true", text);
        Assert.Contains($"seen={ModVersion.Release.Text}", text);
        Assert.DoesNotContain("dismissed", text);

        var back = PlayerSettings.From(Ini(text));
        Assert.False(back.IsNewPlayer);
        Assert.Equal(ModVersion.Release, back.Seen);

        var again = new[] { back };
        var book = Book(AroundNow, again);
        book.Begin();
        Assert.Empty(book.Due);
    }

    /// <summary>A new player meets no callout on the home page, where the first callout due hangs, and the release is recorded as seen.</summary>
    [Fact]
    public void ANewPlayerMeetsNoCalloutOnTheScreen()
    {
        var screen = OpenedFor(PlayerSettings.NewPlayer);
        var texts = screen.Editor.Texts;

        Assert.Empty(screen.Editor.Callouts.Due);
        Assert.Null(screen.Editor.Callouts.Shown);
        Assert.False(screen.Shows(texts.CalloutShare), screen.Dump);
        Assert.Equal(ModVersion.Release, screen.Player().Seen);
        Assert.False(screen.Player().IsNewPlayer);
    }

    /// <summary>A new player who goes on to the library and the installation panel, where the other callouts hang, meets none there either, in this opening or the next.</summary>
    [Fact]
    public void ANewPlayerMeetsNoCalloutAnywhere()
    {
        var screen = OpenedFor(PlayerSettings.NewPlayer, LogicSystem);
        var texts = screen.Editor.Texts;

        screen.Do("press", "Installation panel").Run(3);
        Assert.Null(screen.Editor.Callouts.Shown);
        Assert.False(screen.Shows(texts.CalloutSettings), screen.Dump);

        screen.Do("escape").Run(2).Do("escape").Run(3);
        Assert.Null(screen.Editor.Callouts.Shown);

        screen.Do("press", "Library").Run(3);
        Assert.Null(screen.Editor.Callouts.Shown);
        Assert.False(screen.Shows(texts.CalloutImport), screen.Dump);

        screen.Scene.Reopen();
        screen.Run(3);
        Assert.Empty(screen.Editor.Callouts.Due);
        Assert.Null(screen.Editor.Callouts.Shown);
    }

    /// <summary>A file with only the settings for every world is a new player's, who meets no callout.</summary>
    [Fact]
    public void AFileWithOnlyWorldSettingsMeetsNoCallout()
    {
        var screen = OpenedFor(PlayerSettings.From(Ini("[Sprocket]\ndeveloperMode=true\n")));

        Assert.Null(screen.Editor.Callouts.Shown);
        Assert.False(screen.Shows(screen.Editor.Texts.CalloutShare), screen.Dump);
        Assert.Equal(ModVersion.Release, screen.Player().Seen);
    }

    /// <summary>A player whose file has a line of their own and no release seen meets the current release's callout once the news has closed, as after the update that brought callouts.</summary>
    [Fact]
    public void AnExistingPlayerMeetsTheCalloutOnTheScreen()
    {
        var screen = OpenedFor(PlayerSettings.From(Ini("[Player]\ntips=false\n")));
        Assert.NotNull(screen.Editor.News);
        Assert.Null(screen.Editor.Callouts.Shown);
        screen.Do("press", screen.Editor.Texts.AdminClose).Run(3);

        var shown = screen.Editor.Callouts.Shown;
        Assert.NotNull(shown);
        Assert.Equal(ModVersion.Release, shown.Release);
        Assert.Null(screen.Player().Seen);
    }
}
