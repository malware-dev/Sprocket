using Sprocket.Host.SpaceEngineers.Features.Selector;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Shell;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Tips;
using Lumel;
using Lumel.Controls;
using Lumel.Images;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>Everything a player can press says what pressing it does where the pointer rests on it, unless it is of a kind whose words already say it.</summary>
public class PressableTipTests
{
    /// <summary>Everything shown that a press would run carries a tip, on each screen of the reference suite, or is of a kind that needs none.</summary>
    [Theory]
    [MemberData(nameof(ControlSoundTests.Screens), MemberType = typeof(ControlSoundTests))]
    public void EverythingPressableHasATipOrSaysItAll(string script)
    {
        var screen = Screen.Fresh(script.Length == 0 ? [] : script.Split(' '));

        var untold = screen.Scene.View.Within()
            .Where(e => e.Command != null && e.Command.CanExecute && Shown(e) && string.IsNullOrEmpty(e.Tip?.Text) && !SaysItAll(e))
            .Select(e => e.GetType().Name + " \"" + ((e as Button)?.Text ?? "") + "\"")
            .ToList();

        Assert.True(untold.Count == 0, "pressable with no tip: " + string.Join(", ", untold));
    }

    /// <summary>
    /// Everything shown that a press would run or a drag could end on, with only a mark and no words on it, carries an essential tip,
    /// on each screen of the reference suite: with tips off, nothing else would say what it does.
    /// </summary>
    [Theory]
    [MemberData(nameof(ControlSoundTests.Screens), MemberType = typeof(ControlSoundTests))]
    public void EveryMarkWithNoWordsKeepsItsTip(string script)
    {
        var screen = Screen.Fresh(script.Length == 0 ? [] : script.Split(' '));

        var notEssential = MarksWithNoWords(screen.Scene.View)
            .Where(e => e.Tip != null && e.Tip is not EssentialTip)
            .Select(e => e.GetType().Name + " \"" + e.Tip!.Text + "\"")
            .ToList();

        Assert.True(notEssential.Count == 0, "a mark with no words whose tip goes with tips off: " + string.Join(", ", notEssential));
    }

    /// <summary>What is shown within <paramref name="view" /> that a press would run or a drag could end on, with no words on it, only a mark.</summary>
    internal static IEnumerable<Element> MarksWithNoWords(Element view)
    {
        return view.Within().Where(e => (e.Command != null && e.Command.CanExecute || e.DropTarget != null) && Shown(e) && !Worded(e));
    }

    // Whether element shows any words: its own, or those of anything in it.
    static bool Worded(Element element)
    {
        return element.Within().Any(e => e.IsVisible && Words(e).Length > 0);
    }

    static string Words(Element element)
    {
        switch (element)
        {
            case Lumel.Text.Label label: return label.Text ?? "";
            case Button button: return button.Text ?? "";
            case Lumel.Text.TextBox box: return box.Text ?? "";
            case Switch toggle: return toggle.OnText ?? "";
            default: return "";
        }
    }

    /// <summary>
    /// Whether <paramref name="element" /> is of a kind whose words say all a press does, so it needs no tip: a plus with words
    /// says what it adds, the window's primary button finishes what is on the screen, a selector row's check box picks the row
    /// named beside it, a field's choice words are the choice, and the cross in a search box empties what was typed, as every
    /// search's cross does.
    /// </summary>
    /// <remarks>Apart from a search box's cross, a mark with no words is never one of these: nothing on it says what it does.</remarks>
    static bool SaysItAll(Element element)
    {
        return element is PlusMenu plus && !string.IsNullOrEmpty(plus.Text)
            || element is Button primary && primary.Style == Styles.Primary
            || element is CheckBox && element.Parent is PickRow
            || element is Button && Within<WordsField>(element)
            || element is Glyph && element.Parent is SearchBox;
    }

    static bool Within<T>(Element element)
    {
        for (var at = element.Parent; at != null; at = at.Parent)
        {
            if (at is T)
                return true;
        }

        return false;
    }

    static bool Shown(Element element)
    {
        for (var at = element; at != null; at = at.Parent)
        {
            if (!at.IsVisible)
                return false;
        }

        return true;
    }
}
