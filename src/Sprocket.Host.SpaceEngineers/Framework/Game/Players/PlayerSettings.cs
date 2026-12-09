using Sprocket.Host.SpaceEngineers.Framework.Versioning;
using System;
using System.Collections.Generic;
using VRage.Game.ModAPI.Ingame.Utilities;

namespace Sprocket.Host.SpaceEngineers.Framework.Game.Players
{
    /// <summary>What the player at this machine has chosen for themselves, for every world they play: whether the screens show tips, and which callouts they have dismissed.</summary>
    /// <remarks>Kept in a section of its own in the global file on the player's own machine, read there and never sent to a server.</remarks>
    public sealed class PlayerSettings
    {
        // Persisted: the section of the global file the player's own choices are kept in, and the key of each.
        const string Section = "Player";

        const string TipsKey = "tips";

        // The highest release whose callouts have all been dismissed, written as 1.1; a file of release 1 has it as a whole number.
        const string SeenKey = "seen";

        // The ids of the callouts the player has dismissed, separated by commas.
        const string DismissedKey = "dismissed";

        const char Separator = ',';

        static readonly string[] NoIds = new string[0];

        readonly string[] _dismissed;

        /// <summary>The player's choices: tips shown where <paramref name="tips" /> says, callouts dismissed up to release <paramref name="seen" /> where it has a value, and those named by <paramref name="dismissed" /> dismissed.</summary>
        public PlayerSettings(bool tips, ModRelease? seen = null, IEnumerable<string> dismissed = null) : this(tips, seen, dismissed, false)
        {
        }

        PlayerSettings(bool tips, ModRelease? seen, IEnumerable<string> dismissed, bool isNewPlayer)
        {
            IsNewPlayer = isNewPlayer;
            Tips = tips;
            Seen = seen;
            _dismissed = dismissed == null ? NoIds : new List<string>(dismissed).ToArray();
        }

        /// <summary>The choices of a player this machine holds nothing of: tips shown and no callout dismissed.</summary>
        public static PlayerSettings NewPlayer => new PlayerSettings(true, null, null, true);

        /// <summary>Whether this machine holds nothing of the player, as on a fresh installation: no file, or no section of the player's in it.</summary>
        public bool IsNewPlayer { get; }

        /// <summary>Whether the screens show tips, and terms look like terms; on until the player turns them off.</summary>
        public bool Tips { get; }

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

            return new PlayerSettings(tips, seen, dismissed);
        }

        /// <summary>What the global file on this machine says.</summary>
        public static PlayerSettings Read()
        {
            return From(Settings.GlobalFile());
        }

        /// <summary>These choices with tips shown where <paramref name="on" /> says.</summary>
        public PlayerSettings WithTips(bool on)
        {
            return new PlayerSettings(on, Seen, _dismissed);
        }

        /// <summary>These choices with the callouts of every release up to <paramref name="release" /> dismissed.</summary>
        public PlayerSettings WithSeen(ModRelease release)
        {
            return new PlayerSettings(Tips, release, _dismissed);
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
            return new PlayerSettings(Tips, Seen, more);
        }

        /// <summary>Writes these choices into <paramref name="ini" />, leaving every other section as it was.</summary>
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
        }

        /// <summary>Keeps these choices in the global file on this machine, leaving the rest of the file as it was, and writing nothing where the file is there but will not read.</summary>
        public void Keep()
        {
            var ini = Settings.GlobalFileToChange();
            if (ini == null)
                return;

            Write(ini);
            Settings.KeepGlobal(ini);
        }
    }
}
