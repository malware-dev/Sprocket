using Sprocket.Host.SpaceEngineers.Features.Callouts;
using Sprocket.Host.SpaceEngineers.Framework.Game.Players;
using Sprocket.Host.SpaceEngineers.Framework.Versioning;
using System.IO;
using Sandbox.ModAPI;
using Sprocket.Sim.Fakes;
using VRage.Game.ModAPI;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>
/// A change an admin makes is kept in the file of its level alone, the global file for every world and the world's own for this
/// world, and leaves whatever else that file says as it was.
/// </summary>
public class SettingsFilesTests
{
    const string Global = "global";
    const string World = "world";

    readonly Dictionary<string, string> _files = new Dictionary<string, string>();
    readonly List<string> _written = new List<string>();

    /// <summary>A change to this world writes the world's file, and the global file is left untouched.</summary>
    [Fact]
    public void AChangeToThisWorldWritesTheWorldsFileAlone()
    {
        _files[Global] = "[Sprocket]\nfastestUpdate=10\n";
        _files[World] = "[Sprocket]\ndeveloperMode=true\n";

        Storing(() =>
        {
            var was = Settings.Read();
            was.WithWorld(was.World.WithFastestUpdate(100)).Save(was);
        });

        Assert.Equal(new[] { World }, _written);
        var read = Settings.From(_files[Global], _files[World]);
        Assert.Equal(100, read.FastestUpdate);
        Assert.True(read.DeveloperMode);
        Assert.Equal(10, read.DefaultFastestUpdate);
    }

    /// <summary>A change to every world writes the global file, and the world's file is left untouched.</summary>
    [Fact]
    public void AChangeToEveryWorldWritesTheGlobalFileAlone()
    {
        _files[Global] = "[Sprocket]\nfastestUpdate=10\n";

        Storing(() =>
        {
            var was = Settings.Read();
            was.WithGlobal(was.Global.WithDeveloperMode(true)).Save(was);
        });

        Assert.Equal(new[] { Global }, _written);
        Assert.False(_files.ContainsKey(World));
        var read = Settings.From(_files[Global], null);
        Assert.True(read.DeveloperMode);
        Assert.Equal(10, read.FastestUpdate);
    }

    /// <summary>The default under this world takes the setting out of the world's file, and the rest of the file stays as written.</summary>
    [Fact]
    public void TheDefaultTakesTheSettingOutOfTheFile()
    {
        _files[World] = "[Sprocket]\nfastestUpdate=100\ndeveloperMode=true\n\n[Other]\nkept=yes\n";

        Storing(() =>
        {
            var was = Settings.Read();
            was.WithWorld(was.World.WithFastestUpdate(null)).Save(was);
        });

        Assert.DoesNotContain("fastestUpdate", _files[World]);
        Assert.Contains("developerMode=true", _files[World]);
        Assert.Contains("kept=yes", _files[World]);
    }

    /// <summary>The editor opening as the game opens it, reading the player's choices from the global file and keeping them there.</summary>
    static void EditorOpens()
    {
        var book = new CalloutBook();
        book.Saving(PlayerSettings.Read, kept => kept.Save());
        book.Begin();
        Assert.Empty(book.Due);
    }

    /// <summary>With no global file, the editor's first opening writes one that records the current release as seen, and offers nothing.</summary>
    [Fact]
    public void ANewPlayersFirstOpeningWritesTheReleaseSeen()
    {
        Storing(() =>
        {
            Assert.True(PlayerSettings.Read().IsNewPlayer);
            EditorOpens();
        });

        Assert.Equal(new[] { Global }, _written);
        Assert.Contains("[Player]", _files[Global]);
        Assert.Contains($"seen={ModVersion.Release.Text}", _files[Global]);

        // The next opening reads a player who has caught up, and writes nothing more.
        _written.Clear();
        Storing(() =>
        {
            Assert.False(PlayerSettings.Read().IsNewPlayer);
            EditorOpens();
        });
        Assert.Empty(_written);
    }

    /// <summary>A global file with only every world's settings and no section of the player's is a new player's, and the release seen is written beside the settings, which stay as they were.</summary>
    [Fact]
    public void ANewPlayersReleaseIsWrittenBesideEveryWorldsSettings()
    {
        _files[Global] = "[Sprocket]\nfastestUpdate=10\ndeveloperMode=true\n";

        Storing(() =>
        {
            Assert.True(PlayerSettings.Read().IsNewPlayer);
            EditorOpens();
        });

        Assert.Contains("fastestUpdate=10", _files[Global]);
        Assert.Contains("developerMode=true", _files[Global]);
        Assert.Contains($"seen={ModVersion.Release.Text}", _files[Global]);
        Assert.Equal(10, Settings.From(_files[Global], null).FastestUpdate);
    }

    /// <summary>An empty global file is a new player's, and is written with the release seen.</summary>
    [Fact]
    public void AnEmptyGlobalFileIsANewPlayers()
    {
        _files[Global] = "";

        Storing(EditorOpens);

        Assert.Contains($"seen={ModVersion.Release.Text}", _files[Global]);
    }

    /// <summary>A global file that is there but will not read, or will not open, is never written over: the editor offers nothing and leaves it as it is.</summary>
    [Theory]
    [InlineData("[Sprocket\nfastestUpdate=10\n")]
    [InlineData("fastestUpdate=10\n[Sprocket]\n")]
    [InlineData(null)]
    public void AGlobalFileThatWillNotReadIsNeverWrittenOver(string? text)
    {
        _files[Global] = text!;

        Storing(() =>
        {
            EditorOpens();
            PlayerSettings.Read().WithTips(false).Save();
            PlayerSettings.Read().WithDismissed("share").Save();
        });

        Assert.Empty(_written);
        Assert.Equal(text, _files[Global]);
    }

    /// <summary>A global file with a section of the player's is an existing player's: the current release's callouts are due, and nothing is written as the editor opens.</summary>
    [Fact]
    public void AnExistingPlayersOpeningWritesNothing()
    {
        _files[Global] = "[Sprocket]\nfastestUpdate=10\n\n[Player]\ntips=false\n";

        Storing(() =>
        {
            Assert.False(PlayerSettings.Read().IsNewPlayer);
            var book = new CalloutBook();
            book.Saving(PlayerSettings.Read, kept => kept.Save());
            book.Begin();
            Assert.Equal(CalloutBook.All.Where(callout => callout.Hangs && callout.Release == ModVersion.Release).Select(callout => callout.Id), book.Due.Select(callout => callout.Id));
        });

        Assert.Empty(_written);
    }

    /// <summary>Runs <paramref name="act" /> with the game's mod storage holding <see cref="_files" />, writes noted in <see cref="_written" />.</summary>
    void Storing(Action act)
    {
        var was = MyAPIGateway.Utilities;
        MyAPIGateway.Utilities = Pretend.To<IMyUtilities>()
            .Does("FileExistsInGlobalStorage", _ => _files.ContainsKey(Global))
            .Does("FileExistsInWorldStorage", _ => _files.ContainsKey(World))
            .Does("ReadFileInGlobalStorage", _ => Open(Global))
            .Does("ReadFileInWorldStorage", _ => new StringReader(_files[World]))
            .Does("WriteFileInGlobalStorage", _ => new Kept(this, Global))
            .Does("WriteFileInWorldStorage", _ => new Kept(this, World))
            .Done();
        try
        {
            act();
        }
        finally
        {
            MyAPIGateway.Utilities = was;
        }
    }

    /// <summary>The file <paramref name="name" /> opened to be read, which fails as a locked file does where it holds null.</summary>
    TextReader Open(string name)
    {
        var text = _files[name];
        if (text == null)
            throw new IOException("The file is in use.");

        return new StringReader(text);
    }

    /// <summary>A file being written, which takes the place of the old one as it closes.</summary>
    sealed class Kept : StringWriter
    {
        readonly SettingsFilesTests _owner;
        readonly string _name;

        public Kept(SettingsFilesTests owner, string name)
        {
            _owner = owner;
            _name = name;
        }

        protected override void Dispose(bool disposing)
        {
            _owner._files[_name] = ToString();
            _owner._written.Add(_name);
            base.Dispose(disposing);
        }
    }
}
