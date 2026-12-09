using Sprocket.Host.SpaceEngineers.Features.Callouts;
using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Tips;
using Sprocket.Host.SpaceEngineers.Framework.Versioning;
using System.Collections.Generic;
using System.Text;
using Lumel.Input;
using Lumel.Text;
using Lumel.Windows;

namespace Sprocket.Host.SpaceEngineers.Features.News
{
    /// <summary>What each release of Sprocket brought, newest first, read in a window that floats over the editor.</summary>
    public partial class NewsWindow : FloatingWindow
    {
        const float Wide = 700f;
        const float High = 720f;

        readonly CalloutBook _book;
        readonly List<ModRelease> _unread = new List<ModRelease>();

        /// <summary>The news of <paramref name="book" />, in the words of <paramref name="texts" />, each release marked new where the player had not been shown it as the window opened.</summary>
        public NewsWindow(CalloutBook book, Texts texts)
        {
            _book = book;
            foreach (var release in book.Releases)
            {
                if (book.IsUnread(release))
                    _unread.Add(release);
            }

            CreateView();
            _quiet.Command = new RelayCommand(Quieten);
            Show(texts);
        }

        /// <summary>Reads the news again from <paramref name="texts" />, in the language they now say it in.</summary>
        public void Show(Texts texts)
        {
            _title.Document = Markdown.Parse(texts.NewsTitle);
            _close.Tip = EssentialTip.For(_close.Tip, texts.Codex.ChromeClose);
            _quiet.Text = texts.NewsQuiet;
            _closeButton.Text = texts.AdminClose;
            _quiet.IsChecked = !_book.Choices.News;

            var page = new StringBuilder();
            foreach (var release in _book.Releases)
            {
                page.Append("## ").Append(Template.Fill(texts.NewsRelease, "release", release.Text));
                if (_unread.Contains(release))
                    page.Append("  *").Append(texts.NewsUnread).Append('*');
                page.Append("\n\n");

                foreach (var news in _book.NewsOf(release))
                    page.Append("- ").Append(news.News(texts)).Append('\n');
                page.Append('\n');
            }

            _body.Markdown = page.ToString();
        }

        /// <summary>Turns the window's opening by itself after an update off, or on again, as the box now says.</summary>
        void Quieten()
        {
            _quiet.IsChecked = !_quiet.IsChecked;
            _book.OpenNewsByItself(!_quiet.IsChecked);
        }
    }
}
