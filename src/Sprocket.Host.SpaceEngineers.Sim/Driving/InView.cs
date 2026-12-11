using System.Collections.Generic;
using Lumel;
using Sandbox.ModAPI;
using Lumel.Drawing;
using Lumel.Layout;
using Lumel.Sim;
using Lumel.Viewing;
using Sprocket.Host.SpaceEngineers.Features.Selector;
using Sprocket.Sim.Content;
using VRageMath;

namespace Sprocket.Sim.Driving
{
    /// <summary>
    /// Rows of a virtual list as a test reads and presses them: one scrolled into view before it is pressed, as a person
    /// scrolls to it, and what every row would say for a test that reads the whole list.
    /// </summary>
    public static class InView
    {
        // Made once a thread, since a device and its fonts are costly to make, and tests on other threads lay out at the same time.
        [System.ThreadStatic] static ScreenSpaceGraphics _graphics;

        /// <summary>The block lists held in <paramref name="column" />'s rows.</summary>
        public static IEnumerable<VirtualList<long, PickRow>> Lists(StageColumn column)
        {
            foreach (var child in column.Rows)
            {
                var list = child as VirtualList<long, PickRow>;
                if (list != null)
                    yield return list;
            }
        }

        /// <summary>
        /// The row of <paramref name="list" /> showing each of its keys: the row in view where it has one, and otherwise a row
        /// filled as the list would fill it, which has no place on the screen and cannot be pressed.
        /// </summary>
        public static IEnumerable<PickRow> Rows(VirtualList<long, PickRow> list)
        {
            for (var i = 0; i < list.Count; i++)
            {
                var key = list.KeyAt(i);
                var row = list[key];
                if (row == null)
                {
                    row = list.FnMakeRow();
                    list.FnShowRow(row, key);
                }

                yield return row;
            }
        }

        /// <summary>Returns true if a key of <paramref name="list" /> shows a row saying <paramref name="text" />, and that key as <paramref name="key" />.</summary>
        public static bool TryGetKey(VirtualList<long, PickRow> list, string text, out long key)
        {
            for (var i = 0; i < list.Count; i++)
            {
                key = list.KeyAt(i);
                var row = list[key];
                if (row == null)
                {
                    row = list.FnMakeRow();
                    list.FnShowRow(row, key);
                }

                if (row.Text == text)
                    return true;
            }

            key = 0L;
            return false;
        }

        /// <summary>
        /// Where the row saying <paramref name="text" /> stands in the layout of <paramref name="column" />, in view or scrolled
        /// out of it, or null where no row says it.
        /// </summary>
        public static RectangleF? Place(this StageColumn column, string text)
        {
            foreach (var child in column.Rows)
            {
                var row = child as PickRow;
                if (row != null && row.Text == text)
                    return row.Bounds;
            }

            foreach (var list in Lists(column))
            {
                long key;
                float top, height;
                if (TryGetKey(list, text, out key) && list.TryGetPlace(key, out top, out height))
                    return new RectangleF(list.Bounds.X, top, list.Bounds.Width, height);
            }

            return null;
        }

        /// <summary>The row showing <paramref name="key" />, the list scrolled to it and laid out again where it is out of view.</summary>
        public static PickRow Brought(VirtualList<long, PickRow> list, long key)
        {
            var row = list[key];
            if (row != null)
                return row;

            var scroll = Scroller(list);
            if (scroll == null)
                return null;

            // What is in view depends on every element around the list, so the whole tree is laid out again: across the room a
            // frame gave it, or across a screen where no frame has drawn it.
            var root = Root(list);
            var g = Graphics();
            var area = root.Bounds.Height > 0f ? root.Bounds : new RectangleF(0f, 0f, 1440f, 1080f);
            LayOut(root, g, area);

            float top;
            if (!list.TryGetPlace(key, out top, out _))
                return null;

            scroll.ScrollToVerticalOffset(top - scroll.Bounds.Y + scroll.VerticalOffset);
            LayOut(root, g, area);
            return list[key];
        }

        static Element Root(Element element)
        {
            while (element.Parent != null)
                element = element.Parent;

            return element;
        }

        /// <summary>Lays <paramref name="element" /> out across <paramref name="area" /> in as many passes as a host takes.</summary>
        static void LayOut(Element element, IGraphics g, RectangleF area)
        {
            for (var pass = 0; pass < Element.MostLayoutPasses; pass++)
            {
                element.Measure(g, new Vector2(area.Width, area.Height));
                element.Arrange(area);
                if (element.IsMeasureValid && element.IsArrangeValid)
                    break;
            }
        }

        static ScrollView Scroller(Element element)
        {
            for (var at = element.Parent; at != null; at = at.Parent)
            {
                var scroll = at as ScrollView;
                if (scroll != null)
                    return scroll;
            }

            return null;
        }

        static ScreenSpaceGraphics Graphics()
        {
            if (_graphics != null)
                return _graphics;

            var device = new ScreenSpaceDevice(SprocketContent.Instance);
            var fonts = new FontSet(new FallbackFonts(device, "Segoe UI"));
            foreach (var font in SprocketContent.Instance.Fonts)
                fonts = fonts.And(font.Name, font.Metrics(device));

            device.Fonts = fonts;
            device.SafeArea = new RectangleF(240f, 0f, 1440f, 1080f);
            device.ViewportSize = new Vector2(1920f, 1080f);
            _graphics = new ScreenSpaceGraphics(device, MyScreenSpaceLayer.AboveHud, SprocketContent.Instance.ImagesFor(device), () => 0);
            return _graphics;
        }
    }
}
