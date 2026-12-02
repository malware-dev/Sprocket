using Sprocket.Host.SpaceEngineers.Features.Selector.Blocks;
using System.Collections.Generic;
using Lumel;
using Lumel.Layout;
using Lumel.Text;

namespace Sprocket.Host.SpaceEngineers.Features.Expressions
{
    /// <summary>One shelf of the expression page's tray: its heading over its pieces, shown while any of them is offered.</summary>
    public partial class ExpressionShelf : VStack
    {
        readonly List<string> _words = new List<string>();
        readonly List<bool> _offered = new List<bool>();

        /// <summary>An empty shelf.</summary>
        public ExpressionShelf()
        {
            CreateView();
        }

        /// <summary>The piece at <paramref name="at" />, in the order they were added.</summary>
        public Element this[int at] => _pieces.Children[at];

        /// <summary>Puts <paramref name="heading" /> over the shelf.</summary>
        public void Show(string heading) => _heading.Text = heading;

        /// <summary>Adds <paramref name="piece" /> at the shelf's end, offered.</summary>
        public void Add(Element piece)
        {
            _pieces.Children.Add(piece);
            _words.Add("");
            _offered.Add(true);
        }

        /// <summary>Puts <paramref name="words" /> and <paramref name="tip" /> on the piece at <paramref name="at" />.</summary>
        public void Word(int at, string words, string tip)
        {
            var piece = (HStack)_pieces.Children[at];
            ((Label)piece.Children[1]).Text = words;
            piece.Tip = CodexTip.For(null, tip, true);
            _words[at] = words;
        }

        /// <summary>Says whether the piece at <paramref name="at" /> can go somewhere in the value being built; <see cref="Narrow" /> shows it.</summary>
        public void Offer(int at, bool offered) => _offered[at] = offered;

        /// <summary>
        /// Shows the pieces offered whose words hold every word of <paramref name="search" />, and the shelf while any piece is
        /// offered, whether or not one matches.
        /// </summary>
        public void Narrow(string search)
        {
            var any = false;
            for (var i = 0; i < _offered.Count; i++)
            {
                _pieces.Children[i].IsVisible = _offered[i] && EntityQuery.MatchesText(_words[i], search);
                any |= _offered[i];
            }

            IsVisible = any;
        }
    }
}
