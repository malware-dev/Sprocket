using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Game.Wiring;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sandbox.ModAPI;
using Sandbox.ModAPI.Interfaces;
using Sprocket.Sim.Fakes;
using Xunit;

namespace Sprocket.Tests;

/// <summary>
/// A terminal property holding a string, as a mod makes one with CreateProperty, beside the game's own text properties,
/// which hold a StringBuilder: read, compared and set as text.
/// </summary>
/// <remarks>Through the game's own terminal floor, over a stand-in for the block and its property.</remarks>
public class StringPropertyTests
{
    /// <summary>A string property is read and set as text, and found by its id like any of the game's.</summary>
    [Fact]
    public void AStringPropertyIsText()
    {
        var held = "Ship A";
        var property = Pretend.To<ITerminalProperty<string>>()
            .Gives("Id", () => "DockedConstruct")
            .Gives("TypeName", () => "String")
            .Does("GetValue", _ => held)
            .Does("SetValue", given => held = (string)given[1])
            .Done();
        var connector = Pretend.To<IMyShipConnector>().Does("GetProperty", _ => property).Done();
        var slots = new GameSlots();

        var gauge = slots.Gauge(connector, "DockedConstruct");
        Assert.NotNull(gauge);
        Assert.Equal(ValueKind.Text, gauge.Kind);
        Assert.Equal("Ship A", gauge.Read().Text);
        Assert.True(gauge.Holds(Relation.Is, Literal.Of("Ship A")));

        Assert.True(slots.Set(connector, "DockedConstruct", Literal.Of("Ship B")));
        Assert.Equal("Ship B", held);
    }
}
