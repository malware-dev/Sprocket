using Sprocket.Sim.Machine;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>
/// A list taller than the column it sits in has to be reachable by scrolling.
/// </summary>
/// <remarks>
/// The column stacked its parts, and a stack measures every child against infinite height. The rows
/// scroller therefore grew to fit whatever was in it and had nothing left to scroll, so a long block
/// list simply ran off the bottom of the screen with no way down.
/// </remarks>
public class ScrollTests
{
    const string OpenThePicker = "60 196 type Airlock enter press trigger press when press Blocks…";

    [Fact]
    public void TheBlocksListIsTallerThanTheColumnItSitsIn()
    {
        var picker = Screen.Fresh(OpenThePicker.Split(' '));

        var first = picker.Text("Airlock Button");
        var last = picker.Editor.Pick().Stages[0].Place("Warning Beacon")!.Value;

        Assert.True(last.Y > first.Clip.Y + first.Clip.Height,
            $"the list ends at {last.Y:0} and its column at {first.Clip.Y + first.Clip.Height:0}, "
            + "so nothing is out of reach and this test is no longer testing anything");
    }

    [Fact]
    public void ScrollingBringsTheEndOfTheListIntoReach()
    {
        var picker = Screen.Fresh(OpenThePicker.Split(' '));

        Assert.False(picker.Shows("Warning Beacon"), "the last block was reachable without scrolling");

        // Past the end rather than exactly to it, because scrolling clamps and the point is that
        // the last block can be reached at all - not how many blocks this world happens to have.
        picker.Do("scroll", "250", "600", "900");

        Assert.True(picker.Shows("Warning Beacon"), "scrolling did not bring the last block into view");
    }

    /// <summary>
    /// The block list draws only the rows in view: a construct with hundreds more blocks draws as much each frame as one
    /// without them, and nothing outside the list's clip.
    /// </summary>
    /// <remarks>The game draws every frame anew, so a row out of view that is still drawn costs every frame.</remarks>
    [Fact]
    public void TheBlockListDrawsOnlyTheRowsInView()
    {
        var few = Selecting(0);
        var many = Selecting(280);

        Assert.Equal(few.Drawings.Count, many.Drawings.Count);
        Assert.DoesNotContain(many.Drawings, drawing => drawing.IsText && !many.IsInsideItsClip(drawing));
    }

    /// <summary>The block list of a new task, open on the demo construct with <paramref name="extra" /> more blocks of four kinds.</summary>
    static Screen Selecting(int extra)
    {
        var rig = Rig.Demo();
        for (var i = 0; i < extra; i++)
        {
            var id = 900000 + i * 4;
            switch (i % 4)
            {
                case 0:
                    rig.Door(id, "Door " + i);
                    break;
                case 1:
                    rig.Light(id, "Light " + i);
                    break;
                case 2:
                    rig.Piston(id, "Piston " + i);
                    break;
                default:
                    rig.Rotor(id, "Rotor " + i);
                    break;
            }
        }

        var screen = Screen.On(rig);
        screen.Editor.NewButtonSystem("Airlock");
        screen.Run(2);
        screen.Editor.PressAdd("task");
        return screen.Run(10);
    }
}
