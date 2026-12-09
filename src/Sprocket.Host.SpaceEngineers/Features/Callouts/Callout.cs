using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Versioning;
using System;

namespace Sprocket.Host.SpaceEngineers.Features.Callouts
{
    /// <summary>Something that arrived in a release: its line in the news, and the bubble pointing it out where it has places to hang from.</summary>
    public sealed class Callout
    {
        readonly Func<Texts, CalloutPlace, string> _said;
        readonly Func<Texts, string> _news;

        /// <summary>A callout recorded as <paramref name="id" />, made for release <paramref name="release" />, listed in the news as <paramref name="news" /> gives, saying what <paramref name="said" /> gives, hung from the first of <paramref name="places" /> the player meets.</summary>
        public Callout(string id, ModRelease release, Func<Texts, string> news, Func<Texts, string> said, params CalloutPlace[] places)
            : this(id, release, news, (texts, place) => said(texts), places)
        {
        }

        /// <summary>
        /// A callout recorded as <paramref name="id" />, made for release <paramref name="release" />, listed in the news as
        /// <paramref name="news" /> gives, saying what <paramref name="said" /> gives for the place it hangs from, hung from the first of
        /// <paramref name="places" /> the player meets.
        /// </summary>
        public Callout(string id, ModRelease release, Func<Texts, string> news, Func<Texts, CalloutPlace, string> said, params CalloutPlace[] places)
        {
            Id = id;
            Release = release;
            _news = news;
            _said = said;
            Places = places;
        }

        /// <summary>The name a player's file records it by once it is dismissed.</summary>
        /// <remarks>Persisted in the player's global file.</remarks>
        public string Id { get; }

        /// <summary>The release it arrived in.</summary>
        public ModRelease Release { get; }

        /// <summary>Where it can hang from, in the order they are looked for.</summary>
        public CalloutPlace[] Places { get; }

        /// <summary>A piece of news from release <paramref name="release" />, recorded as <paramref name="id" />, saying what <paramref name="news" /> gives, with no place to hang a callout from.</summary>
        public Callout(string id, ModRelease release, Func<Texts, string> news)
            : this(id, release, news, (texts, place) => null)
        {
        }

        /// <summary>Whether it has a place to hang a callout from, as news with nowhere to point has not.</summary>
        public bool Hangs => Places.Length > 0;

        /// <summary>What the news says of it, in one line of its own for the list, in the texts of the player's language.</summary>
        public string News(Texts texts)
        {
            return _news(texts);
        }

        /// <summary>The words of the callout hanging from <paramref name="place" />, for the texts of the player's language.</summary>
        public string Said(Texts texts, CalloutPlace place)
        {
            return _said(texts, place);
        }
    }
}
