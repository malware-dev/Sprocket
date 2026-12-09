using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Lumel;
using Lumel.Images;
using Lumel.Menus;
using Lumel.Windows;

namespace Sprocket.Host.SpaceEngineers.Features.Callouts
{
    /// <summary>Finds the places callouts hang from in the menus and panels open over the editor, wherever they opened.</summary>
    public static class OpenWindowAnchors
    {
        /// <summary>
        ///     The element at <paramref name="place" /> in a window open in <paramref name="layer" /> other than
        ///     <paramref name="editor" />, the latest opened first, or null where none shows one or the place is not one of a
        ///     menu or panel.
        /// </summary>
        /// <remarks>Walks the open windows' elements, so it is called as callouts are offered, never on every tick.</remarks>
        public static Element Find(WindowLayer layer, Window editor, CalloutPlace place, Texts texts)
        {
            if (layer == null || place != CalloutPlace.ExpressionEntry && place != CalloutPlace.ValueSource)
                return null;

            for (var i = layer.Count - 1; i >= 0; i--)
            {
                if (layer[i] == editor)
                    continue;

                var found = Find(layer[i], place, texts);
                if (found != null)
                    return found;
            }

            return null;
        }

        /// <summary>The element at <paramref name="place" /> in <paramref name="at" /> or under it that shows, or null.</summary>
        static Element Find(Element at, CalloutPlace place, Texts texts)
        {
            if (Is(at, place, texts) && CalloutBook.IsShown(at))
                return at;

            for (var i = 0; i < at.VisualChildCount; i++)
            {
                var found = Find(at.GetVisualChild(i), place, texts);
                if (found != null)
                    return found;
            }

            return null;
        }

        /// <summary>Whether <paramref name="element" /> is what <paramref name="place" /> names: the Expression… entry, or the mark choosing a value's source.</summary>
        static bool Is(Element element, CalloutPlace place, Texts texts)
        {
            if (place == CalloutPlace.ValueSource)
            {
                var mark = element as Glyph;
                return mark != null && mark.Style == Styles.Source;
            }

            var entry = element as MenuItem;
            return entry != null && entry.Text == texts.ValueExpression;
        }
    }
}
