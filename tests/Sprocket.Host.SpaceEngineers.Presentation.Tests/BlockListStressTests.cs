using Sprocket.Host.SpaceEngineers.Features.Selector;
using VRageMath;
using Xunit;
using static Sprocket.Host.SpaceEngineers.Presentation.Tests.LongBlockList;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>
/// The block list of a selector on constructs of thousands of blocks: every row in view shows its own block and takes it when
/// pressed, wherever the list is scrolled and however it is narrowed, with rows only for what is in view.
/// </summary>
public class BlockListStressTests
{
    // Most rows a list may hold at once: a screenful and the few past either edge kept for the arrows.
    const int MostRows = 60;

    /// <summary>Scrolled by small steps, large jumps, to the end and back, every row in view shows its own block and none is missing.</summary>
    [Theory]
    [InlineData(5000)]
    [InlineData(50000)]
    public void EveryRowShowsItsOwnBlockWhereverTheListIsScrolled(int count)
    {
        var screen = Open(count);
        var names = Names(screen);
        var made = new HashSet<PickRow>();

        foreach (var amount in Steps())
        {
            screen.Do("scroll", "250", "600", amount.ToString()).Run(1);
            CheckRows(screen, names, made);
        }

        Assert.True(made.Count <= MostRows, $"{made.Count} rows were made for a list of {count} blocks");
    }

    /// <summary>Narrowed while scrolled to the end, to a few blocks, to none and back to all, the list shows what is left.</summary>
    [Fact]
    public void NarrowingWhileScrolledShowsWhatIsLeft()
    {
        var screen = Open(5000);
        var names = Names(screen);
        screen.Do("scroll", "250", "600", "100000").Run(2);
        CheckRows(screen, names, new HashSet<PickRow>());

        // Light 00499 and Lights 04990 to 04999, the only names holding those digits.
        screen.Do("type", "Light 0499").Run(2);
        var left = CheckRows(screen, names, new HashSet<PickRow>());
        var narrowed = new[] { 499 }.Concat(Enumerable.Range(4990, 10)).Select(Light).ToList();
        Assert.Equal(narrowed, screen.Editor.Pick().Stages[0].Entries().Select(row => row.Text));

        // The list stays scrolled as far as the shorter list reaches, so it shows the last of what is left.
        Assert.NotEmpty(left);
        Assert.Equal(narrowed.Skip(narrowed.Count - left.Count), left);

        screen.Do("type", "x").Run(2);
        Assert.Empty(CheckRows(screen, names, new HashSet<PickRow>()));
        Assert.Equal(0, List(screen).Count);

        screen.Do("clear").Run(2);
        var all = CheckRows(screen, names, new HashSet<PickRow>());
        Assert.True(all.Count > 5, "the list came back with almost nothing in view");
        Assert.Equal(names[List(screen).KeyAt(0)], all[0]);
    }

    /// <summary>Narrowed to another kind while scrolled far down, the list stays where it was and shows that kind's blocks there.</summary>
    [Fact]
    public void AnotherKindKeepsTheListWhereItWas()
    {
        var screen = Open(5000);
        var names = Names(screen);
        screen.Do("scroll", "250", "600", "30000").Run(2);

        screen.Editor.Pick().Stages[0].Kinds().First(kind => kind.Count >= 5000 && kind.Count < List(screen).Count).Command!.Execute();
        screen.Run(2);

        var list = List(screen);
        var shown = CheckRows(screen, names, new HashSet<PickRow>());
        Assert.NotEmpty(shown);
        Assert.NotEqual(names[list.KeyAt(0)], shown[0]);
    }

    /// <summary>A row pressed after the list has been scrolled far takes the block it shows, and a second press elsewhere takes only that one.</summary>
    [Fact]
    public void APressAfterScrollingTakesTheBlockItShows()
    {
        var screen = Open(5000);

        foreach (var amount in new[] { 30000, 120, -9000 })
        {
            screen.Do("scroll", "250", "600", amount.ToString()).Run(1);
            var name = Middle(screen);
            var drawn = screen.Drawings.Last(d => d.IsText && d.Text == name);
            screen.Do(At(Screen.Ui(drawn.At.X, drawn.At.Y))).Run(1);

            Assert.Equal(new[] { name }, Chosen(screen));
        }
    }

    /// <summary>A run taken from the first block to the last of thousands takes every one, and the rows in view say so wherever the list is scrolled.</summary>
    [Fact]
    public void ARunAcrossThousandsTakesEveryBlock()
    {
        var screen = Open(5000);
        var first = NameAt(screen, 0);
        var last = NameAt(screen, List(screen).Count - 1);

        screen.Editor.PressBlock(first);
        screen.Editor.ThroughBlock(last);
        screen.Run(1);

        Assert.Equal(List(screen).Count, Chosen(screen).Count);
        foreach (var amount in Steps())
        {
            screen.Do("scroll", "250", "600", amount.ToString()).Run(1);
            Assert.All(Showing(screen), shown => Assert.True(shown.Row.IsChosen, $"{shown.Row.Text} is taken but its row does not say so"));
        }

        static string NameAt(Screen screen, int index) => Names(screen)[List(screen).KeyAt(index)];
    }

    /// <summary>Rows of two heights mixed through thousands, the taller naming the grid they are on, settle where they are drawn as the list is scrolled.</summary>
    [Fact]
    public void RowsOfTwoHeightsSettleAsTheListIsScrolled()
    {
        var screen = Open(5000, true);
        var names = Names(screen);
        var made = new HashSet<PickRow>();

        foreach (var amount in Steps())
        {
            screen.Do("scroll", "250", "600", amount.ToString()).Run(1);
            CheckRows(screen, names, made);
            Assert.True(List(screen).IsMeasureValid && List(screen).IsArrangeValid, "the list's layout did not settle in a frame");
        }

        var heights = made.Select(row => row.Bounds.Height).Distinct().Count();
        Assert.True(heights > 1, "every row was one height, so this test is not testing rows of two heights");
    }

    /// <summary>
    /// Checks every row the list holds in view against the block it shows, that each row wholly in view is drawn, and that the
    /// rows cover the view without a gap; returns the names in view, top to bottom.
    /// </summary>
    static List<string> CheckRows(Screen screen, Dictionary<long, string> names, HashSet<PickRow> made)
    {
        var list = List(screen);
        var view = list.VisibleArea();
        var shown = Showing(screen).OrderBy(s => s.Row.Bounds.Y).ToList();
        foreach (var s in shown)
        {
            made.Add(s.Row);
            Assert.Equal(names[s.Key], s.Row.Text);
        }

        var inView = shown.Where(s => s.Row.Bounds.Y >= view.Y && s.Row.Bounds.Y + s.Row.Bounds.Height <= view.Y + view.Height).ToList();
        foreach (var s in inView)
            Assert.True(screen.Shows(s.Row.Text), $"{s.Row.Text} is in view and was not drawn");

        if (list.Count == 0)
            return new List<string>();

        Assert.NotEmpty(inView);
        for (var i = 1; i < shown.Count; i++)
        {
            var gap = shown[i].Row.Bounds.Y - (shown[i - 1].Row.Bounds.Y + shown[i - 1].Row.Bounds.Height);
            Assert.True(Math.Abs(gap - list.Spacing) < 0.5f, $"{gap:0.0} between {shown[i - 1].Row.Text} and {shown[i].Row.Text}");
        }

        var top = shown.First().Row.Bounds;
        var bottom = shown.Last().Row.Bounds;
        Assert.True(top.Y <= view.Y + 0.5f || list.KeyAt(0) == shown.First().Key, "a gap opens over the first row in view");
        Assert.True(bottom.Y + bottom.Height >= view.Y + view.Height - 0.5f || list.KeyAt(list.Count - 1) == shown.Last().Key,
            "a gap opens under the last row in view");

        return inView.Select(s => s.Row.Text).ToList();
    }

    /// <summary>Scrolls a person makes: small steps, a jump, back up, to the end and to the start.</summary>
    static IEnumerable<int> Steps()
    {
        for (var i = 0; i < 15; i++)
            yield return 3;

        yield return 2000;
        for (var i = 0; i < 10; i++)
            yield return -5;

        yield return 1000000;
        yield return -7;
        yield return -1000000;
        yield return 40000;
    }

    static List<(long Key, PickRow Row)> Showing(Screen screen)
    {
        var list = List(screen);
        var shown = new List<(long, PickRow)>();
        foreach (var row in list.Within().OfType<PickRow>())
        {
            if (row.IsVisible && list.TryGetKey(row, out var key))
                shown.Add((key, row));
        }

        return shown;
    }

    static string Middle(Screen screen)
    {
        var view = List(screen).VisibleArea();
        var middle = view.Y + view.Height / 2f;
        return Showing(screen).First(s => s.Row.Bounds.Y <= middle && s.Row.Bounds.Y + s.Row.Bounds.Height >= middle).Row.Text;
    }

    static string[] At(Vector2 point) =>
        new[] { ((int)point.X).ToString(), ((int)point.Y).ToString() };
}
