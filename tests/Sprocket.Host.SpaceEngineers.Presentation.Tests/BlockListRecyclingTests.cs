using Lumel;
using Lumel.Layout;
using Sprocket.Host.SpaceEngineers.Features.Selector;
using VRageMath;
using Xunit;
using static Sprocket.Host.SpaceEngineers.Presentation.Tests.LongBlockList;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>
/// The rows of a long block list are handed from block to block as it scrolls, and nobody can tell: a press, the pointer's
/// highlight and the keyboard's focus stay with the block they were on, never with a row handed to another block.
/// </summary>
public class BlockListRecyclingTests
{
    /// <summary>A press held while the wheel scrolls another block under the pointer takes neither, as a press that slid off its row.</summary>
    [Fact]
    public void APressHeldWhileTheListScrollsTakesNoOtherBlock()
    {
        var screen = Open(5000);
        var (first, point) = MiddleRow(screen);

        screen.Scene.Down(point);
        screen.Scene.ScrollBy(point, 600f);
        screen.Run(1);
        var (under, _) = MiddleRow(screen);
        Assert.NotEqual(first, under);

        screen.Scene.Up();
        screen.Run(1);

        Assert.DoesNotContain(under, Chosen(screen));
    }

    /// <summary>
    /// With the pointer resting on the list as it scrolls, a lit row shows the block the pointer last moved onto, and once the
    /// pointer moves only the row under it is lit, showing the block there.
    /// </summary>
    [Fact]
    public void ALitRowAlwaysShowsTheBlockThePointerIsOn()
    {
        var screen = Open(5000);
        var (_, point) = MiddleRow(screen);
        screen.Scene.MoveTo(point);
        screen.Run(1);
        var hovered = Under(screen, point)!.Text;

        foreach (var amount in new[] { 40f, 40f, 3000f, -120f, 100000f, -100000f, 9000f })
        {
            screen.Scene.ScrollBy(point, amount);
            screen.Run(1);
            var under = Under(screen, point);
            Assert.All(Rows(screen).Where(row => row.IsPointerOver),
                row => Assert.True(ReferenceEquals(row, under) || row.Text == hovered, $"{row.Text} is lit, with the pointer on {under?.Text} and last moved onto {hovered}"));

            point += new Vector2(0f, 1f);
            screen.Scene.MoveTo(point);
            screen.Run(1);
            under = Under(screen, point);
            Assert.NotNull(under);
            Assert.True(under.IsPointerOver, $"{under.Text} is under the pointer and not lit");
            Assert.All(Rows(screen).Where(row => row.IsPointerOver), row => Assert.Same(under, row));
            hovered = under.Text;
        }
    }

    /// <summary>The row holding the keyboard keeps its block while the list scrolls far from it, and the arrows go on from that block.</summary>
    [Fact]
    public void TheFocusedRowKeepsItsBlockWhileTheListScrollsAway()
    {
        var screen = Open(5000);
        var names = Names(screen);
        var list = List(screen);
        var (name, point) = MiddleRow(screen);
        var row = Rows(screen).Single(r => r.Text == name);
        screen.Editor.Input!.Focus(row);
        Assert.Same(row, screen.Editor.Input.Focused);
        list.TryGetKey(row, out var key);

        screen.Scene.ScrollBy(point, 100000f);
        screen.Run(2);

        Assert.Same(row, screen.Editor.Input.Focused);
        Assert.True(list.TryGetKey(row, out var still) && still == key, "the focused row was given another block");
        Assert.Equal(name, row.Text);

        // The arrow may stop on the row's own tick box first; it reaches the next block's row within a few presses.
        var reached = row;
        for (var press = 0; press < 3 && ReferenceEquals(reached, row); press++)
        {
            screen.Do("down").Run(2);
            reached = RowOf(screen.Editor.Input.Focused);
            Assert.True(reached != null, $"the arrow took the focus out of the list, to {screen.Editor.Input.Focused?.GetType().Name ?? "nothing"}");
        }

        Assert.True(list.TryGetKey(reached, out _), "the focus went to a row showing no block");
        Assert.Equal(names[list.KeyAt(Index(list, key) + 1)], reached.Text);
    }

    /// <summary>The row holding the keyboard, its block narrowed away, never shows another block while it keeps the focus.</summary>
    [Fact]
    public void AFocusedRowWhoseBlockIsNarrowedAwayShowsNoOtherBlock()
    {
        var screen = Open(5000);
        var list = List(screen);
        var (name, _) = MiddleRow(screen);
        var row = Rows(screen).Single(r => r.Text == name);
        screen.Editor.Input!.Focus(row);

        screen.Editor.Pick().Stages[0].Search("Light 0499");
        screen.Run(2);

        var focused = screen.Editor.Input.Focused as PickRow;
        if (focused != null && focused.IsVisible)
        {
            Assert.True(list.TryGetKey(focused, out var key), $"the focused row says {focused.Text} and shows no block");
            Assert.Equal(Names(screen)[key], focused.Text);
        }

        Assert.All(Rows(screen).Where(r => r.IsVisible), r => Assert.StartsWith("Light 0", r.Text));
    }

    /// <summary>Scrolled, narrowed and scrolled again, every row in view draws only its own block's words: nothing left from another.</summary>
    [Fact]
    public void ARowDrawsOnlyItsOwnBlocksWords()
    {
        var screen = Open(5000, true);
        var names = Names(screen);
        var others = new HashSet<string>(names.Values);

        foreach (var step in new[] { "scroll 250 600 5000", "type 4", "scroll 250 600 900", "clear", "scroll 250 600 -2000" })
        {
            screen.Do(step.Split(' ')).Run(2);
            var list = List(screen);
            foreach (var row in Rows(screen).Where(r => r.IsVisible))
            {
                Assert.True(list.TryGetKey(row, out var key), $"a row showing {row.Text} has no block");
                var words = row.Within().OfType<Lumel.Text.Label>().Where(label => label.IsVisible).Select(label => label.Text).ToList();
                Assert.All(words.Where(others.Contains), word => Assert.Equal(names[key], word));
            }
        }
    }

    /// <summary>
    /// Scrolled by the wheel frame by frame and a pixel at a time across the edges of rows, down and up, every block whose row
    /// reaches into view by as much as a pixel is drawn in that frame, and every name drawn stands in its own block's row.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NoRowAppearsOrVanishesInSightAsTheListScrolls(bool mixed)
    {
        var screen = Open(5000, mixed);
        var names = Names(screen);
        var list = List(screen);
        var scroll = Scroller(list);
        var (_, point) = MiddleRow(screen);
        var frames = 0;

        void Look()
        {
            frames++;
            var view = list.VisibleArea();
            var drawn = screen.Drawings.Where(d => d.IsText).Select(d => d.Text).ToList();
            var shown = new HashSet<string>();
            for (var i = 0; i < list.Count; i++)
            {
                var key = list.KeyAt(i);
                if (!list.TryGetPlace(key, out var top, out var height) || top + height <= view.Y || top >= view.Y + view.Height)
                    continue;

                shown.Add(names[key]);
                var row = list[key];
                var where = $"frame {frames}: {names[key]} reaches into view ({top:0.0} to {top + height:0.0} in {view.Y:0.0} to {view.Y + view.Height:0.0})";
                Assert.True(row != null && row.IsVisible, where + " and has no row");
                Assert.True(Math.Abs(row.Bounds.Y - top) < 0.5f, where + $" and its row stands at {row.Bounds.Y:0.0}");

                // Wholly in view, its name is drawn; partly in view, the line its name is on may itself be out of sight.
                if (top >= view.Y && top + height <= view.Y + view.Height)
                    Assert.True(drawn.Any(text => text.Length >= 5 && names[key].StartsWith(text.TrimEnd('.', '\u2026', ' '))), where + " wholly, and its name was not drawn");
            }

            foreach (var row in Rows(screen).Where(r => r.IsVisible && list.TryGetKey(r, out _)))
            {
                list.TryGetKey(row, out var key);
                list.TryGetPlace(key, out var top, out _);
                Assert.Equal(top, row.Bounds.Y, 1);
                Assert.Equal(names[key], row.Text);
            }

            Assert.NotEmpty(shown);
        }

        // The wheel, a frame at a time, so a glide is looked at on every frame it takes.
        foreach (var amount in new[] { 3f, 3f, 3f, 40f, 400f, -3f, -40f, -400f })
        {
            screen.Scene.ScrollBy(point, amount);
            for (var frame = 0; frame < 12; frame++)
            {
                screen.Run(1);
                Look();
            }
        }

        // A pixel at a time across several row edges, down and back up.
        var start = scroll.VerticalOffset + 2000f;
        for (var step = 0f; step < 200f; step += 1f)
        {
            scroll.ScrollToVerticalOffset(start + step);
            screen.Run(1);
            Look();
        }

        for (var step = 200f; step > 0f; step -= 1f)
        {
            scroll.ScrollToVerticalOffset(start + step);
            screen.Run(1);
            Look();
        }
    }

    static Lumel.Viewing.ScrollView Scroller(Element element)
    {
        for (var at = element.Parent; at != null; at = at.Parent)
        {
            if (at is Lumel.Viewing.ScrollView scroll)
                return scroll;
        }

        throw new InvalidOperationException("the list is not in a scroll view");
    }

    static int Index(VirtualList<long, PickRow> list, long key)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (list.KeyAt(i) == key)
                return i;
        }

        return -1;
    }

    /// <summary>The block in the middle of the view and the point, in UI units, at the middle of its row.</summary>
    static (string Name, Vector2 Point) MiddleRow(Screen screen)
    {
        var list = List(screen);
        var view = list.VisibleArea();
        var middle = view.Y + view.Height / 2f;
        var row = Rows(screen).First(r => r.IsVisible && r.Bounds.Y <= middle && r.Bounds.Y + r.Bounds.Height >= middle);
        return (row.Text, new Vector2(row.Bounds.X + row.Bounds.Width / 3f, row.Bounds.Y + row.Bounds.Height / 2f));
    }

    static PickRow? Under(Screen screen, Vector2 point) => RowOf(screen.Scene.Under(point));

    static PickRow? RowOf(Element? element)
    {
        for (var at = element; at != null; at = at.Parent)
        {
            if (at is PickRow row)
                return row;
        }

        return null;
    }

    /// <summary>Every row the list has made, showing a block or not.</summary>
    static List<PickRow> Rows(Screen screen) => List(screen).Within().OfType<PickRow>().ToList();

}
