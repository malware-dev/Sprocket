using Sprocket.Host.SpaceEngineers.Framework.Game.Players;
using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Versioning;
using System;
using System.Collections.Generic;
using Lumel;
using Lumel.Text;
using Lumel.Windows;

namespace Sprocket.Host.SpaceEngineers.Features.Callouts
{
    /// <summary>The callouts one editor offers a player: which are due, the one hanging now, and what the player has dismissed.</summary>
    /// <remarks>Decides only when the editor opens, when a screen changes and when a place comes into view, and never on a tick.</remarks>
    public sealed class CalloutBook
    {
        /// <summary>Everything a release brought that the news lists, in the order it lists them, each with the callouts pointing it out where it has any.</summary>
        /// <remarks>A static: the one list, the same for every editor.</remarks>
        public static readonly IList<Callout> All = new[]
        {
            new Callout("share", new ModRelease(1, 1), texts => texts.NewsShare, texts => texts.CalloutShare, CalloutPlace.HeaderShare, CalloutPlace.HomeShare, CalloutPlace.LibraryShare),
            new Callout("import", new ModRelease(1, 1), texts => texts.NewsImport, texts => texts.CalloutImport, CalloutPlace.LibraryImport),
            new Callout("settings", new ModRelease(1, 1), texts => texts.NewsSettings, texts => texts.CalloutSettings, CalloutPlace.SlotAdd),
            new Callout("exit", new ModRelease(1, 2), texts => texts.NewsExit, texts => texts.CalloutExit, CalloutPlace.HeaderClose),
            new Callout("expressions", new ModRelease(1, 2), texts => texts.NewsExpressions, texts => texts.CalloutExpressions, CalloutPlace.ExpressionEntry),
            new Callout("valuesources", new ModRelease(1, 2), texts => texts.NewsValueSources, texts => texts.CalloutValueSources, CalloutPlace.ValueSource),
            new Callout("statevalues", new ModRelease(1, 2), texts => texts.NewsStateValues, texts => texts.CalloutStateValues, CalloutPlace.StateAdd),
            new Callout("runs", new ModRelease(1, 2), texts => texts.NewsRuns, (texts, place) => place == CalloutPlace.CategoryName ? texts.CalloutRuns : texts.CalloutRunsAdd,
                CalloutPlace.CategoryName, CalloutPlace.CategoryAdd),
            new Callout("modapi", new ModRelease(1, 2), texts => texts.NewsModApi),
            new Callout("altitude", new ModRelease(1, 2), texts => texts.NewsAltitude),
            new Callout("farms", new ModRelease(1, 2), texts => texts.NewsFarms),
            new Callout("unlocks", new ModRelease(1, 2), texts => texts.NewsUnlocks)
        };

        readonly IList<Callout> _all;
        readonly List<Callout> _due = new List<Callout>();

        PlayerSettings _held = new PlayerSettings(true);
        Func<PlayerSettings> _read;
        Action<PlayerSettings> _save;
        CoachMark _mark;
        Callout _hung;
        CalloutPlace _hungAt;

        /// <summary>A book of every callout there is, with nothing stored beyond this object, as a host with no player file has them.</summary>
        public CalloutBook() : this(All)
        {
        }

        /// <summary>A book of <paramref name="all" />, for a test about which callouts fall due.</summary>
        public CalloutBook(IList<Callout> all)
        {
            _all = all;
            _read = () => _held;
            _save = choices => _held = choices;
        }

        /// <summary>The callouts due and not yet dismissed in this editor's session, in the order they are offered.</summary>
        public IList<Callout> Due => _due;

        /// <summary>Raised when a callout has been dismissed, or a place one hangs from may have come into view, so the next may hang.</summary>
        public event Action Changed;

        /// <summary>The callout hanging now, or null where none is.</summary>
        public Callout Shown => _mark != null && _mark.IsOpen ? _hung : null;

        /// <summary>The words of the callout hanging now, as its place has them, or null where none is hanging.</summary>
        public string ShownSaid(Texts texts)
        {
            return Shown?.Said(texts, _hungAt);
        }

        /// <summary>The player's choices as they stand.</summary>
        public PlayerSettings Choices => _read();

        /// <summary>Has the callouts read and save the player's choices through <paramref name="read" /> and <paramref name="save" />.</summary>
        public void Saving(Func<PlayerSettings> read, Action<PlayerSettings> save)
        {
            _read = read;
            _save = save;
        }

        /// <summary>Works out which callouts are due as the editor opens.</summary>
        /// <remarks>A callout is due where its release is newer than the one recorded as seen, or, for a player with none recorded, is the current one; and it has not been dismissed. The current release is recorded as seen once none is due. None is due while the player has callouts off. The news window is due where the current release is unread and the player has not turned it off. A new player has neither: the current release is recorded as seen and its news as shown at once, in one write.</remarks>
        public void Begin()
        {
            Close();
            _due.Clear();

            var choices = _read();
            if (choices.IsNewPlayer)
            {
                NewsDue = false;
                _save(choices.WithSeen(ModVersion.Release).WithNewsShown(ModVersion.Release));
                return;
            }

            NewsDue = choices.News && IsUnread(ModVersion.Release);

            // Turned off, nothing is offered and nothing recorded as seen, so turning them on again offers what is still new.
            if (!choices.Callouts)
                return;

            for (var i = 0; i < _all.Count; i++)
            {
                var callout = _all[i];
                if (!callout.Hangs)
                    continue;

                var newer = choices.Seen.HasValue ? callout.Release > choices.Seen.Value : callout.Release == ModVersion.Release;
                if (newer && !choices.HasDismissed(callout.Id))
                    _due.Add(callout);
            }

            if (_due.Count == 0)
                RecordSeen();
        }

        /// <summary>Whether the news window opens by itself as the editor opens, as it does once after an update.</summary>
        public bool NewsDue { get; private set; }

        /// <summary>The releases the news lists, newest first.</summary>
        public IList<ModRelease> Releases
        {
            get
            {
                var releases = new List<ModRelease>();
                for (var i = 0; i < _all.Count; i++)
                {
                    if (!releases.Contains(_all[i].Release))
                        releases.Add(_all[i].Release);
                }

                releases.Sort((a, b) => b.CompareTo(a));
                return releases;
            }
        }

        /// <summary>The news of <paramref name="release" />, in the order it is listed.</summary>
        public IList<Callout> NewsOf(ModRelease release)
        {
            var news = new List<Callout>();
            for (var i = 0; i < _all.Count; i++)
            {
                if (_all[i].Release == release)
                    news.Add(_all[i]);
            }

            return news;
        }

        /// <summary>Whether the news of <paramref name="release" /> is newer than any the player has been shown.</summary>
        /// <remarks>A player the news has shown nothing goes by the callouts they have seen, and one who has seen none has only the current release unread.</remarks>
        public bool IsUnread(ModRelease release)
        {
            var choices = _read();
            var read = choices.NewsShown ?? choices.Seen;
            return read.HasValue ? release > read.Value : release == ModVersion.Release;
        }

        /// <summary>Records the news of every release up to the current one as shown.</summary>
        public void RecordNewsShown()
        {
            var choices = _read();
            if (!choices.NewsShown.HasValue || choices.NewsShown.Value < ModVersion.Release)
                _save(choices.WithNewsShown(ModVersion.Release));
        }

        /// <summary>Records whether the news window opens by itself after an update, as <paramref name="on" /> says.</summary>
        public void OpenNewsByItself(bool on)
        {
            var choices = _read();
            if (choices.News != on)
                _save(choices.WithNews(on));
        }

        /// <summary>Hangs the first due callout whose place has an anchor on the screen, if none is hanging, with <paramref name="anchorOf" /> finding the element at a place.</summary>
        public void Offer(Texts texts, Func<CalloutPlace, Element> anchorOf)
        {
            if (_due.Count == 0 || _mark != null && _mark.IsOpen)
                return;

            for (var i = 0; i < _due.Count; i++)
            {
                var callout = _due[i];
                for (var p = 0; p < callout.Places.Length; p++)
                {
                    var anchor = anchorOf(callout.Places[p]);
                    if (!IsShown(anchor))
                        continue;

                    Hang(callout, callout.Places[p], texts, anchor);
                    return;
                }
            }
        }

        /// <summary>Says a place a callout hangs from may have come into view, as a tab does when it is shown.</summary>
        public void Reconsider()
        {
            Changed?.Invoke();
        }

        /// <summary>Puts away the callout hanging, without dismissing it.</summary>
        public void Close()
        {
            var mark = _mark;
            _mark = null;
            _hung = null;
            mark?.Close();
        }

        /// <summary>Whether <paramref name="element" /> is in a window, with nothing holding it hidden and nothing covering it, so a callout can hang from it.</summary>
        public static bool IsShown(Element element)
        {
            if (element == null || element.Windows == null || element.IsCovered)
                return false;

            for (var at = element; at != null; at = at.Parent)
            {
                if (!at.IsVisible)
                    return false;
            }

            return true;
        }

        /// <summary>Opens <paramref name="callout" /> from <paramref name="anchor" />, which dismisses it for good once pressed.</summary>
        void Hang(Callout callout, CalloutPlace place, Texts texts, Element anchor)
        {
            var said = callout.Said(texts, place);
            var mark = new CoachMark(Template.Fill(texts.CalloutNew, "said", said)) { Style = Styles.Callout, Anchor = anchor, AutomationId = said };
            mark.Dismissed += () => Dismiss(callout);
            mark.Closed += reason => Lapsed(mark);
            _mark = mark;
            _hung = callout;
            _hungAt = place;
            mark.Open();
        }

        /// <summary>Lets the next place offer what <paramref name="mark" /> held, where it closed by itself, as it does when its anchor goes out of view.</summary>
        void Lapsed(CoachMark mark)
        {
            if (_mark != mark)
                return;

            _mark = null;
            _hung = null;
            Changed?.Invoke();
        }

        /// <summary>Records the current release as seen, once nothing of it is left to offer.</summary>
        void RecordSeen()
        {
            var choices = _read();
            if (!choices.Seen.HasValue || choices.Seen.Value < ModVersion.Release)
                _save(choices.WithSeen(ModVersion.Release));
        }

        /// <summary>Records <paramref name="callout" /> as dismissed, so no place offers it again.</summary>
        void Dismiss(Callout callout)
        {
            _due.Remove(callout);
            _save(_read().WithDismissed(callout.Id));
            if (_due.Count == 0)
                RecordSeen();

            Changed?.Invoke();
        }
    }
}
