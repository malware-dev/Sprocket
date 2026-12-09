using Sprocket.Host.SpaceEngineers.Framework.Versioning;
using System;
using System.Collections.Generic;
using VRage.Game.ModAPI.Ingame.Utilities;

namespace Sprocket.Host.SpaceEngineers.Framework.Game.Players
{
    /// <summary>What the player at this machine has chosen for themselves, for every world they play: whether the screens show tips, whether callouts are offered, which they have dismissed, and what the news has shown them.</summary>
    /// <remarks>Stored in a section of its own in the global file on the player's own machine, read there and never sent to a server.</remarks>
    public sealed class PlayerSettings
    {
        // Persisted: the section of the global file the player's own choices are stored in, and the key of each.
        const string Section = "Player";

        const string TipsKey = "tips";

        // The highest release whose callouts have all been dismissed, written as 1.1; a file of release 1 has it as an integer.
        const string SeenKey = "seen";

        // The ids of the callouts the player has dismissed, separated by commas.
        const string DismissedKey = "dismissed";

        // Whether the editor offers callouts at all. Read only: written by hand, never by Sprocket, so a file without it offers them.
        const string CalloutsKey = "callouts";

        // The newest release the news window has shown, written as 1.2.
        const string NewsShownKey = "newsshown";

        // Whether the news window opens by itself after an update, written only while the player has it not.
        const string NewsKey = "news";

        const char Separator = ',';

        static readonly string[] NoIds = new string[0];

        readonly string[] _dismissed;

        /// <summary>The player's choices: tips shown where <paramref name="tips" /> says, callouts dismissed up to release <paramref name="seen" /> where it has a value, those named by <paramref name="dismissed" /> dismissed, and callouts offered where <paramref name="callouts" /> says, the news shown up to release <paramref name="newsShown" /> where it has a value, and the news window opening by itself after an update where <paramref name="news" /> says.</summary>
        public PlayerSettings(bool tips, ModRelease? seen = null, IEnumerable<string> dismissed = null, bool callouts = true, ModRelease? newsShown = null,
            bool news = true) : this(tips, seen, dismissed, callouts, newsShown, news, false)
        {
        }

        PlayerSettings(bool tips, ModRelease? seen, IEnumerable<string> dismissed, bool callouts, ModRelease? newsShown, bool news, bool isNewPlayer)
        {
            NewsShown = newsShown;
            News = news;
            IsNewPlayer = isNewPlayer;
            Tips = tips;
            Callouts = callouts;
            Seen = seen;
            _dismissed = dismissed == null ? NoIds : new List<string>(dismissed).ToArray();
        }

        /// <summary>The choices of a player this machine holds nothing of: tips shown and no callout dismissed.</summary>
        public static PlayerSettings NewPlayer => new PlayerSettings(true, null, null, true, null, true, true);

        /// <summary>Whether this machine holds nothing of the player, as on a fresh installation: no file, or no section of the player's in it.</summary>
        public bool IsNewPlayer { get; }

        /// <summary>Whether the screens show tips, and terms look like terms; on until the player turns them off.</summary>
        public bool Tips { get; }

        /// <summary>Whether the editor offers callouts; on unless the player's file says <c>callouts=false</c>.</summary>
        public bool Callouts { get; }

        /// <summary>The newest release the news window has shown, or null where it has shown none.</summary>
        public ModRelease? NewsShown { get; }

        /// <summary>Whether the news window opens by itself after an update; on unless the player turned it off in the window.</summary>
        public bool News { get; }

        /// <summary>The highest release whose callouts have all been dismissed, or null where none has.</summary>
        public ModRelease? Seen { get; }

        /// <summary>The ids of the callouts the player has dismissed.</summary>
        public IEnumerable<string> Dismissed => _dismissed;

        /// <summary>What <paramref name="ini" /> says, or a new player's choices where it has no section of the player's or is null.</summary>
        public static PlayerSettings From(MyIni ini)
        {
            if (ini == null || !ini.ContainsSection(Section))
                return NewPlayer;

            bool tips;
            if (!ini.Get(Section, TipsKey).TryGetBoolean(out tips))
                tips = true;

            ModRelease? seen = null;
            ModRelease release;
            if (ModRelease.TryRead(ini.Get(Section, SeenKey).ToString(""), out release))
                seen = release;

            var dismissed = ini.Get(Section, DismissedKey).ToString("").Split(new[] { Separator }, StringSplitOptions.RemoveEmptyEntries);

            bool callouts;
            if (!ini.Get(Section, CalloutsKey).TryGetBoolean(out callouts))
                callouts = true;

            ModRelease? newsShown = null;
            if (ModRelease.TryRead(ini.Get(Section, NewsShownKey).ToString(""), out release))
                newsShown = release;

            bool news;
            if (!ini.Get(Section, NewsKey).TryGetBoolean(out news))
                news = true;

            return new PlayerSettings(tips, seen, dismissed, callouts, newsShown, news);
        }

        /// <summary>What the global file on this machine says.</summary>
        public static PlayerSettings Read()
        {
            return From(Settings.GlobalFile());
        }

        /// <summary>These choices with tips shown where <paramref name="on" /> says.</summary>
        public PlayerSettings WithTips(bool on)
        {
            return new PlayerSettings(on, Seen, _dismissed, Callouts, NewsShown, News);
        }

        /// <summary>These choices with the callouts of every release up to <paramref name="release" /> dismissed.</summary>
        public PlayerSettings WithSeen(ModRelease release)
        {
            return new PlayerSettings(Tips, release, _dismissed, Callouts, NewsShown, News);
        }

        /// <summary>These choices with the news of every release up to <paramref name="release" /> shown.</summary>
        public PlayerSettings WithNewsShown(ModRelease release)
        {
            return new PlayerSettings(Tips, Seen, _dismissed, Callouts, release, News);
        }

        /// <summary>These choices with the news window opening by itself after an update where <paramref name="on" /> says.</summary>
        public PlayerSettings WithNews(bool on)
        {
            return new PlayerSettings(Tips, Seen, _dismissed, Callouts, NewsShown, on);
        }

        /// <summary>Whether the callout <paramref name="id" /> has been dismissed.</summary>
        public bool HasDismissed(string id)
        {
            return Array.IndexOf(_dismissed, id) >= 0;
        }

        /// <summary>These choices with the callout <paramref name="id" /> dismissed.</summary>
        public PlayerSettings WithDismissed(string id)
        {
            if (HasDismissed(id))
                return this;

            var more = new List<string>(_dismissed) { id };
            return new PlayerSettings(Tips, Seen, more, Callouts, NewsShown, News);
        }

        /// <summary>Writes these choices into <paramref name="ini" />, leaving every other section as it was.</summary>
        /// <remarks>Leaves <c>callouts</c> as the file has it, or has it not: only a player writes that line.</remarks>
        public void Write(MyIni ini)
        {
            ini.Set(Section, TipsKey, Tips);

            if (Seen.HasValue)
                ini.Set(Section, SeenKey, Seen.Value.Text);
            else
                ini.Delete(Section, SeenKey);

            if (_dismissed.Length > 0)
                ini.Set(Section, DismissedKey, string.Join(Separator.ToString(), _dismissed));
            else
                ini.Delete(Section, DismissedKey);

            if (NewsShown.HasValue)
                ini.Set(Section, NewsShownKey, NewsShown.Value.Text);
            else
                ini.Delete(Section, NewsShownKey);

            if (News)
                ini.Delete(Section, NewsKey);
            else
                ini.Set(Section, NewsKey, false);
        }

        /// <summary>Saves these choices in the global file on this machine, leaving the rest of the file as it was, and writing nothing where the file is there but will not read.</summary>
        public void Save()
        {
            var ini = Settings.GlobalFileToChange();
            if (ini == null)
                return;

            Write(ini);
            Settings.SaveGlobal(ini);
        }
    }
}
