using System.Globalization;
using Lumel;
using Lumel.Controls;
using Lumel.Layout;
using Lumel.Text;
using Sprocket.Host.SpaceEngineers.Features.Expressions;
using Sprocket.Host.SpaceEngineers.Features.Sequences;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Tips;
using VRageMath;
using Xunit;

namespace Sprocket.Host.SpaceEngineers.Presentation.Tests;

/// <summary>The page a value's expression is built on by dragging calculations and values into place, opened from the value's mark.</summary>
public class ExpressionBuilderTests
{
    const string Program = "sprocket 3 alpha 1\n\n"
        + "system blueprint \"0b0c8f3e-5d5e-4a43-9a51-6f1c2d7e9a10\" as Malware.Arm\n{\n"
        + "    optional slot Reach expects real = 5\n"
        + "    optional slot Span expects real = 3\n"
        + "    optional slot Label expects text = \"x\"\n\n"
        + "    sequence 1 {\n    }\n}\n";

    /// <summary>The builder for a real value of the arm, opened on <paramref name="start" />, which hands what Done gives to <paramref name="done" />.</summary>
    static Screen Builder(Literal? start, Action<Literal> done, string wanted = "real", string program = Program)
    {
        var screen = Screen.Holding(program);
        screen.Run(3);
        var editor = screen.Editor;
        editor.Push(new ExpressionPage(editor, editor.Program.Systems[0], wanted, "Reach", start, done));
        screen.Run(5);
        return screen;
    }

    static ExpressionPanel Panel(Screen screen) => Assert.IsType<ExpressionPage>(screen.Editor.Current).Panel;

    internal static Vector2 Middle(Element element)
    {
        var bounds = element.Bounds;
        return element.ToScreen(new Vector2(bounds.X + bounds.Width / 2f, bounds.Y + bounds.Height / 2f));
    }

    internal static string Say(float coordinate) => coordinate.ToString("0.###", CultureInfo.InvariantCulture);

    /// <summary>Drags the grip of <paramref name="piece" /> onto <paramref name="target" />, letting go there unless <paramref name="held" />.</summary>
    static void Drag(Screen screen, Element piece, Element target, bool held = false)
    {
        var grip = Middle(((HStack)piece).Children[0]);
        var to = Middle(target);
        screen.Do(held ? "carry" : "drag", Say(grip.X), Say(grip.Y), Say(to.X), Say(to.Y));
        screen.Run(3);
    }

    static Literal Reach => Literal.Setting("Reach");

    /// <summary>A calculation dragged onto the empty place opens its box there, every place in it empty, and nothing is done until they are filled.</summary>
    [Fact]
    public void ACalculationOnTheEmptyPlaceOpensItsBox()
    {
        var screen = Builder(null, _ => { });
        var panel = Panel(screen);

        Drag(screen, panel.Tray.PieceFor(JoinKind.Add), panel.ShownFor(panel.Draft.Root)!);

        var join = Assert.IsType<DraftJoin>(panel.Draft.Root);
        Assert.Equal(JoinKind.Add, join.Kind);
        Assert.All(join.Parts, part => Assert.IsType<DraftHole>(part));
        Assert.False(panel.Reads);
    }

    /// <summary>A setting dragged into a place is chosen once it is dropped, from the logic system's settings, and the value it comes to is said.</summary>
    [Fact]
    public void ASettingIsChosenOnceItIsDropped()
    {
        var screen = Builder(null, _ => { });
        var panel = Panel(screen);

        Drag(screen, panel.Tray.PieceFor(ValueSource.Setting), panel.ShownFor(panel.Draft.Root)!);
        screen.Editor.PressAnswer("Reach");
        screen.Run(3);

        var value = Assert.IsType<DraftValue>(panel.Draft.Root);
        Assert.Equal("Reach", ((Operand)value.Atom).Value.Text);
        Assert.True(panel.Reads, panel.Why);
        Assert.Equal(Template.Fill(screen.Editor.Texts.ExpressionNow, "value", "5"), panel.Now);
    }

    /// <summary>A state dropped in a place offers a new state of each kind that fits there, and the state made goes in the place.</summary>
    [Fact]
    public void AStateDroppedOffersANewOneOfAKindThatFits()
    {
        var screen = Builder(null, _ => { });
        var panel = Panel(screen);
        var system = screen.Editor.Program.Systems[0];
        var states = system.States.Count;

        Drag(screen, panel.Tray.PieceFor(ValueSource.State), panel.ShownFor(panel.Draft.Root)!);
        var kinds = screen.Editor.Screen.Answers.Single(answer => answer.Text == screen.Editor.Texts.ValueNewState).Within;
        Assert.Equal(new[] { screen.Editor.Texts.SettingKindInteger, screen.Editor.Texts.SettingKindReal }, kinds.Select(answer => answer.Text).ToArray());
        screen.Editor.PressAnswer(screen.Editor.Texts.SettingKindInteger);
        screen.Run(2);
        var asked = Assert.IsType<ValuesQuestion>(screen.Editor.Panels.Topmost());
        asked.Done();
        screen.Run(3);

        Assert.Equal(states + 1, system.States.Count);
        var made = system.States[system.States.Count - 1];
        Assert.Equal("integer", made.Type);
        Assert.Equal(made.Name, Assert.IsType<StateOperand>(Assert.IsType<DraftValue>(panel.Draft.Root).Atom).Name);
    }

    /// <summary>A state made in the builder goes again when the page is backed out of without Done.</summary>
    [Fact]
    public void AStateMadeInTheBuilderGoesWhenThePageIsLeft()
    {
        var screen = Builder(null, _ => { });
        var panel = Panel(screen);
        var system = screen.Editor.Program.Systems[0];
        system.Enabled = false;
        var states = system.States.Count;

        Drag(screen, panel.Tray.PieceFor(ValueSource.State), panel.ShownFor(panel.Draft.Root)!);
        screen.Editor.PressAnswer(screen.Editor.Texts.SettingKindInteger);
        screen.Run(2);
        Assert.IsType<ValuesQuestion>(screen.Editor.Panels.Topmost()).Done();
        screen.Run(3);
        Assert.Equal(states + 1, system.States.Count);

        screen.Editor.Screen.Back!.Execute();
        screen.Run(2);
        screen.Editor.PressAnswer(screen.Editor.Texts.PickDiscardThem);
        screen.Run(2);

        Assert.Equal(states, system.States.Count);
        Assert.IsNotType<ExpressionPage>(screen.Editor.Current);
    }

    /// <summary>The question a source dropped in a place asks, which value or which blocks, hangs under that place, not under the tray it was taken from.</summary>
    [Theory]
    [InlineData(ValueSource.Setting)]
    [InlineData(ValueSource.Reading)]
    public void WhatADroppedSourceAsksHangsUnderThePlace(ValueSource source)
    {
        var screen = Builder(null, _ => { });
        var panel = Panel(screen);
        var piece = panel.Tray.PieceFor(source);
        var place = panel.ShownFor(panel.Draft.Root)!;

        Drag(screen, piece, place);

        var texts = screen.Editor.Texts;
        var answer = screen.Text(source == ValueSource.Setting ? "Reach" : texts.PickSourceBlocks);
        var asked = Screen.Ui(answer.At.X, screen.MiddleOf(answer));
        Assert.True(Vector2.Distance(asked, Middle(place)) < Vector2.Distance(asked, Middle(piece)),
            $"the question is at {asked}, the place at {Middle(place)} and the tray's piece at {Middle(piece)}");
    }

    /// <summary>A number dropped in a place starts at nothing and is typed where it stands, and the typing is one change Undo takes back.</summary>
    [Fact]
    public void ANumberIsTypedWhereItStands()
    {
        var screen = Builder(null, _ => { });
        var panel = Panel(screen);

        Drag(screen, panel.Tray.PieceFor(KindClass.Number), panel.ShownFor(panel.Draft.Root)!);
        var value = Assert.IsType<DraftValue>(panel.Draft.Root);
        Assert.Equal("0", value.Atom.Written);

        var box = Middle(panel.TypedFor(value)!.Box!);
        screen.Do("drag", Say(box.X), Say(box.Y), Say(box.X), Say(box.Y), "clear", "type", "7.5");
        screen.Run(3);

        Assert.Equal("7.5", value.Atom.Written);
        Assert.True(panel.Reads, panel.Why);
        Assert.Equal(Template.Fill(screen.Editor.Texts.ExpressionNow, "value", "7.5"), panel.Now);

        screen.Editor.Screen.Undo!.Execute();
        screen.Run(3);
        Assert.Equal("0", Assert.IsType<DraftValue>(panel.Draft.Root).Atom.Written);
    }

    /// <summary>A part dragged to a place set aside leaves its place empty and stands there, outside the value, until it is dragged back into an empty place.</summary>
    [Fact]
    public void APartSetAsideComesBackIntoAnEmptyPlace()
    {
        var screen = Builder(Reach, _ => { });
        var panel = Panel(screen);

        Drag(screen, panel.ShownFor(panel.Draft.Root)!, panel.AsideFor(1));
        Assert.IsType<DraftHole>(panel.Draft.Root);
        Assert.Equal("Reach", Assert.IsType<DraftValue>(panel.Draft.Aside(1)).Atom.Written);
        Assert.False(panel.Reads);

        Drag(screen, panel.ShownFor(panel.Draft.Aside(1))!, panel.ShownFor(panel.Draft.Root)!);
        Assert.Equal("Reach", Assert.IsType<DraftValue>(panel.Draft.Root).Atom.Written);
        Assert.IsType<DraftHole>(panel.Draft.Aside(1));
        Assert.True(panel.Reads, panel.Why);
    }

    /// <summary>A calculation set aside is shown whole, as on the board, and a part of it can be taken out into the expression, leaving its place in it empty.</summary>
    [Fact]
    public void APartOfACalculationSetAsideIsTakenOut()
    {
        var screen = Builder(Reach, _ => { });
        var panel = Panel(screen);
        var draft = panel.Draft;
        Drag(screen, panel.Tray.PieceFor(JoinKind.Add), panel.ShownFor(draft.Root)!);
        draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[1], new DraftValue(new Operand(Literal.Setting("Span"))));
        screen.Run(2);

        Drag(screen, panel.ShownFor(draft.Root)!, panel.AsideFor(0));
        var aside = Assert.IsType<DraftJoin>(draft.Aside(0));
        Drag(screen, panel.ShownFor(aside.Parts[1])!, panel.ShownFor(draft.Root)!);

        Assert.Equal("Span", Assert.IsType<DraftValue>(draft.Root).Atom.Written);
        Assert.IsType<DraftHole>(Assert.IsType<DraftJoin>(draft.Aside(0)).Parts[1]);
    }

    /// <summary>
    /// Places set aside that do not fit on one line wrap onto the next, and one set aside wider than the row stays within it,
    /// scrolling sideways on its own.
    /// </summary>
    [Fact]
    public void WidePlacesSetAsideWrapAndScroll()
    {
        var screen = Builder(null, _ => { });
        var panel = Panel(screen);
        var draft = panel.Draft;
        draft.Fill((DraftHole)draft.Aside(0), ExpressionDraft.From(Sum(6)));
        draft.Fill((DraftHole)draft.Aside(1), ExpressionDraft.From(Sum(6)));
        draft.Fill((DraftHole)draft.Aside(2), ExpressionDraft.From(Sum(40)));
        screen.Run(3);

        var row = panel.AsideFor(0).Parent!;
        Assert.True(panel.AsideFor(2).Bounds.Y > panel.AsideFor(0).Bounds.Y, "the wide one is on the first line");
        Assert.True(panel.AsideFor(2).Bounds.Width <= row.Bounds.Width + 0.5f,
            $"the wide one is {panel.AsideFor(2).Bounds.Width} wide in a row {row.Bounds.Width} wide");
    }

    // Reach added to itself, terms times over.
    static Expression Sum(int terms)
    {
        Expression sum = new Operand(Reach);
        for (var i = 1; i < terms; i++)
            sum = new Arithmetic(Operator.Add, sum, new Operand(Reach));

        return sum;
    }

    /// <summary>Resting the pointer on an empty place set aside shows its tip, which says what a drop there does.</summary>
    [Fact]
    public void APlaceSetAsideHasItsTip()
    {
        var screen = Builder(Reach, _ => { });
        var panel = Panel(screen);

        Assert.Equal(screen.Editor.Texts.Codex.ExpressionAsideAbout, TipOn(screen, panel.AsideFor(0)));
    }

    /// <summary>On the builder, with a part set aside, every place or control that is only a mark keeps its tip while tips are off.</summary>
    [Fact]
    public void EveryMarkOnTheBuilderKeepsItsTip()
    {
        var screen = Builder(Reach, _ => { });
        var panel = Panel(screen);
        Drag(screen, panel.ShownFor(panel.Draft.Root)!, panel.AsideFor(0));

        var notEssential = PressableTipTests.MarksWithNoWords(panel)
            .Where(e => e.Tip != null && e.Tip is not EssentialTip)
            .Select(e => e.GetType().Name + " \"" + e.Tip!.Text + "\"")
            .ToList();

        Assert.True(notEssential.Count == 0, "a mark with no words whose tip goes with tips off: " + string.Join(", ", notEssential));
    }

    // The text of the tip shown once the pointer has rested on the middle of element.
    static string? TipOn(Screen screen, Element element)
    {
        var at = Middle(element);
        screen.Do("move", Say(at.X), Say(at.Y), "tick", (Styles.TipDelay * 2).ToString());
        return screen.Scene.ShownTip?.Text;
    }

    /// <summary>Setting a part aside is one change Undo takes back, the part back where it stood and the place set aside empty.</summary>
    [Fact]
    public void SettingAPartAsideIsTakenBackByUndo()
    {
        var screen = Builder(Reach, _ => { });
        var panel = Panel(screen);

        Drag(screen, panel.ShownFor(panel.Draft.Root)!, panel.AsideFor(0));
        screen.Editor.Screen.Undo!.Execute();
        screen.Run(3);

        Assert.Equal("Reach", Assert.IsType<DraftValue>(panel.Draft.Root).Atom.Written);
        Assert.IsType<DraftHole>(panel.Draft.Aside(0));
    }

    /// <summary>A part set aside dragged to the bin is thrown away, and one dragged to another place set aside moves there.</summary>
    [Fact]
    public void APartSetAsideMovesOrGoesInTheBin()
    {
        var screen = Builder(Reach, _ => { });
        var panel = Panel(screen);
        Drag(screen, panel.ShownFor(panel.Draft.Root)!, panel.AsideFor(0));

        Drag(screen, panel.ShownFor(panel.Draft.Aside(0))!, panel.AsideFor(2));
        Assert.IsType<DraftHole>(panel.Draft.Aside(0));
        Assert.IsType<DraftValue>(panel.Draft.Aside(2));

        Drag(screen, panel.ShownFor(panel.Draft.Aside(2))!, panel.Tray.Bin);
        Assert.IsType<DraftHole>(panel.Draft.Aside(2));
        Assert.IsType<DraftHole>(panel.Draft.Root);
    }

    /// <summary>A value dropped in a place holds the keyboard, what it starts with chosen, so what is typed at once replaces it.</summary>
    [Theory]
    [InlineData("real", KindClass.Number, "7", "7")]
    [InlineData("text", KindClass.Text, "hi", "\"hi\"")]
    public void AValueDroppedIsTypedIntoAtOnce(string wanted, KindClass kind, string typed, string written)
    {
        var screen = Builder(null, _ => { }, wanted);
        var panel = Panel(screen);

        Drag(screen, panel.Tray.PieceFor(kind), panel.ShownFor(panel.Draft.Root)!);
        var value = Assert.IsType<DraftValue>(panel.Draft.Root);
        var box = panel.TypedFor(value)!.Box!;
        Assert.Same(box, screen.Editor.Input!.Focused);

        screen.Do("type", typed);
        screen.Run(3);

        Assert.Equal(typed, box.Text);
        Assert.Equal(written, value.Atom.Written);
    }

    /// <summary>
    /// A number typed in place is marked again as it is typed: Reach + 0 marks the 0 as changing nothing, and once 1 is typed
    /// over it, it is marked no more.
    /// </summary>
    [Fact]
    public void ANumberTypedInPlaceIsMarkedAgain()
    {
        var screen = Builder(null, _ => { });
        var panel = Panel(screen);
        var draft = panel.Draft;
        draft.Fill((DraftHole)draft.Root, new DraftJoin(JoinKind.Add));
        draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[0], new DraftValue(new Operand(Reach)));
        screen.Run(2);
        Drag(screen, panel.Tray.PieceFor(KindClass.Number), panel.ShownFor(((DraftJoin)draft.Root).Parts[1])!);
        var value = Assert.IsType<DraftValue>(((DraftJoin)draft.Root).Parts[1]);
        Assert.True(panel.ShownFor(value)!.Is(LookStates.Warned));

        var box = Middle(panel.TypedFor(value)!.Box!);
        screen.Do("drag", Say(box.X), Say(box.Y), Say(box.X), Say(box.Y), "clear", "type", "1");
        screen.Run(3);

        Assert.Equal("Reach + 1", draft.Built()!.Written);
        Assert.False(panel.ShownFor(value)!.Is(LookStates.Warned));
        Assert.Null(panel.ShownFor(value)!.Tip);
    }

    /// <summary>The tray offers only what can go somewhere in the value being built: for a number, no text, length of time or text setting.</summary>
    [Fact]
    public void TheTrayOffersOnlyWhatFits()
    {
        var screen = Builder(null, _ => { });
        var panel = Panel(screen);

        Assert.True(panel.Tray.PieceFor(KindClass.Number).IsVisible);
        Assert.False(panel.Tray.PieceFor(KindClass.Text).IsVisible);
        Assert.False(panel.Tray.PieceFor(KindClass.Duration).IsVisible);
        Assert.False(panel.Tray.PieceFor(KindClass.Flag).IsVisible);

        Drag(screen, panel.Tray.PieceFor(ValueSource.Setting), panel.ShownFor(panel.Draft.Root)!);
        Assert.True(screen.Shows("Reach"));
        Assert.False(screen.Shows("Label"));
    }

    /// <summary>
    /// Where text is wanted the tray offers every kind of value, each converted to text, and format, whose box starts at two
    /// decimals; a number setting on its own is text there, and says what it comes to.
    /// </summary>
    [Fact]
    public void WhereTextIsWantedAnyValueAndFormatAreOffered()
    {
        var screen = Builder(null, _ => { }, "text");
        var panel = Panel(screen);

        Assert.True(panel.Tray.PieceFor(KindClass.Number).IsVisible);
        Assert.True(panel.Tray.PieceFor(KindClass.Flag).IsVisible);
        Assert.True(panel.Tray.PieceFor(JoinKind.Formatted).IsVisible);

        Drag(screen, panel.Tray.PieceFor(ValueSource.Setting), panel.ShownFor(panel.Draft.Root)!);
        screen.Editor.PressAnswer("Reach");
        screen.Run(3);
        Assert.True(panel.Reads, panel.Why);
        Assert.Equal("Reach", panel.Draft.Built()!.Written);

        var fresh = Builder(null, _ => { }, "text");
        var formatting = Panel(fresh);
        Drag(fresh, formatting.Tray.PieceFor(JoinKind.Formatted), formatting.ShownFor(formatting.Draft.Root)!);
        var join = Assert.IsType<DraftJoin>(formatting.Draft.Root);
        Assert.Equal(JoinKind.Formatted, join.Kind);
        Assert.IsType<DraftHole>(join.Parts[0]);
        Assert.Equal(2L, ((Operand)Assert.IsType<DraftValue>(join.Parts[1]).Atom).Value.Integer);
    }

    /// <summary>While a piece is dragged, only the places it can go are lit: a calculation is not lit on a text where a number is wanted, and the bin only for a part of the expression.</summary>
    [Fact]
    public void OnlyThePlacesAPieceFitsAreLit()
    {
        var screen = Builder(Literal.Setting("Label"), _ => { });
        var panel = Panel(screen);
        var label = panel.ShownFor(panel.Draft.Root)!;

        Drag(screen, panel.Tray.PieceFor(JoinKind.Multiply), label, held: true);
        Assert.True(panel.IsDragging);
        Assert.False(ExpressionPanel.IsLit(label));
        Assert.False(ExpressionPanel.IsLit(panel.Tray.Bin));
        screen.Scene.Up();
        screen.Run(3);

        Assert.False(panel.IsDragging);
        Assert.IsType<DraftValue>(panel.Draft.Root);
    }

    /// <summary>While a piece is dragged, a place it cannot go looks disabled, its words dim with it, and it looks as it was once the piece is let go.</summary>
    [Fact]
    public void APlaceAPieceCannotGoLooksDisabled()
    {
        var screen = Builder(Literal.Setting("Label"), _ => { });
        var panel = Panel(screen);
        var label = (HStack)panel.ShownFor(panel.Draft.Root)!;
        var name = label.Children.OfType<Button>().Single();

        Drag(screen, panel.Tray.PieceFor(JoinKind.Multiply), label, held: true);
        Assert.True(label.Is(LookStates.Off));
        Assert.True(name.Is(LookStates.Off));
        screen.Scene.Up();
        screen.Run(3);

        Assert.False(label.Is(LookStates.Off));
        Assert.False(name.Is(LookStates.Off));
    }

    /// <summary>A typed value a piece cannot go on looks disabled whole, the box it is typed in and its edge with it, until the piece is let go.</summary>
    [Fact]
    public void ATypedValueAPieceCannotGoLooksDisabled()
    {
        var screen = Builder(Literal.Of(2L), _ => { });
        var panel = Panel(screen);
        var value = (HStack)panel.ShownFor(panel.Draft.Root)!;
        var box = panel.TypedFor((DraftValue)panel.Draft.Root)!.Box!;
        var edge = value.Children.OfType<Swatch>().Single();

        Drag(screen, panel.Tray.PieceFor(KindClass.Number), value, held: true);
        Assert.True(box.Is(LookStates.Off));
        Assert.True(edge.Is(LookStates.Off));
        screen.Scene.Up();
        screen.Run(3);

        Assert.False(box.Is(LookStates.Off));
        Assert.False(edge.Is(LookStates.Off));
    }

    /// <summary>Pressing the name of a setting on the board asks which setting goes in its place, and puts the one picked there.</summary>
    [Fact]
    public void ASettingOnTheBoardIsChangedByPressingItsName()
    {
        var screen = Builder(Reach, _ => { });
        var panel = Panel(screen);
        var name = ((HStack)panel.ShownFor(panel.Draft.Root)!).Children.OfType<Button>().Single();

        name.Command!.Execute();
        screen.Run(3);
        screen.Editor.PressAnswer("Span");
        screen.Run(3);

        var value = Assert.IsType<DraftValue>(panel.Draft.Root);
        Assert.Equal("Span", ((Operand)value.Atom).Value.Text);
        Assert.True(panel.Draft.CanUndo);
    }

    /// <summary>The settings offered for a setting on the board mark the one there, as every other menu of sources marks the one in place.</summary>
    [Fact]
    public void TheSettingOnTheBoardIsMarkedAmongThoseOffered()
    {
        var screen = Builder(Reach, _ => { });
        var panel = Panel(screen);
        ((HStack)panel.ShownFor(panel.Draft.Root)!).Children.OfType<Button>().Single().Command!.Execute();
        screen.Run(3);

        Assert.Equal("Reach", screen.Editor.Screen.Default!.Text);
    }

    /// <summary>Pressing the sign of a calculation asks which other calculation goes in its place, and the one picked takes what it held.</summary>
    [Fact]
    public void ACalculationsSignIsChangedByPressingIt()
    {
        var screen = Builder(null, _ => { });
        var panel = Panel(screen);
        var draft = panel.Draft;
        draft.Fill((DraftHole)draft.Root, new DraftJoin(JoinKind.Add));
        draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[0], new DraftValue(new Operand(Reach)));
        draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[1], new DraftValue(new Operand(Literal.Of(2L))));
        screen.Run(3);
        var texts = screen.Editor.Texts;
        var sign = ((HStack)panel.ShownFor(draft.Root)!).Children.OfType<Chip>().Single(chip => chip.Text == ExpressionWords.Symbol(texts, JoinKind.Add));

        var at = Middle(sign);
        screen.Do("drag", Say(at.X), Say(at.Y), Say(at.X), Say(at.Y));
        screen.Run(3);
        Assert.False(screen.Shows(ExpressionWords.Symbol(texts, JoinKind.Is)));
        screen.Editor.PressAnswer(ExpressionWords.Symbol(texts, JoinKind.Multiply));
        screen.Run(3);

        var join = Assert.IsType<DraftJoin>(draft.Root);
        Assert.Equal(JoinKind.Multiply, join.Kind);
        Assert.Equal("Reach * 2", draft.Built()!.Written);
        Assert.True(draft.CanUndo);
    }

    /// <summary>
    /// The tray offers every function, named as a script writes it, among the calculations as one set in the spec's order, a
    /// line ending only where the next piece would not fit on it, where text is wanted and so every one of them fits.
    /// </summary>
    [Fact]
    public void TheTrayOffersEveryFunctionInOneSet()
    {
        var screen = Builder(null, _ => { }, "text");
        var tray = Panel(screen).Tray;

        for (var i = 0; i < Function.Count; i++)
        {
            var kind = (FunctionKind)i;
            var piece = (HStack)tray.PieceFor(JoinKinds.Of(kind));
            Assert.True(piece.IsVisible, $"{kind} is not offered");
            Assert.Equal(Function.Spelling(kind), ((Label)piece.Children[1]).Text);
            Assert.True(screen.Shows(Function.Spelling(kind)), $"{Function.Spelling(kind)} is not on the screen");
        }

        for (var i = 1; i < ExpressionOffers.Calculations.Count; i++)
        {
            var before = tray.PieceFor(ExpressionOffers.Calculations[i - 1]);
            var piece = tray.PieceFor(ExpressionOffers.Calculations[i]);
            if (Top(piece) == Top(before))
            {
                Assert.True(Left(piece) > Left(before), $"{ExpressionOffers.Calculations[i]} stands before {ExpressionOffers.Calculations[i - 1]}");
                continue;
            }

            Assert.True(Top(piece) > Top(before), $"{ExpressionOffers.Calculations[i]} stands above {ExpressionOffers.Calculations[i - 1]}");
            var line = piece.Parent!.Bounds;
            Assert.True(before.Bounds.X + before.Bounds.Width + Gaps.Parts + piece.Bounds.Width > line.X + line.Width,
                $"{ExpressionOffers.Calculations[i]} starts a line while it would fit after {ExpressionOffers.Calculations[i - 1]}");
        }
    }

    /// <summary>Every piece the tray offers, shelf by shelf, with the words it says.</summary>
    static List<(Element Piece, string Words)> Offered(ExpressionTray tray)
    {
        var pieces = new List<Element>();
        pieces.AddRange(ExpressionOffers.Calculations.Select(tray.PieceFor));
        pieces.AddRange(ExpressionOffers.Conditions.Select(tray.PieceFor));
        pieces.AddRange(ExpressionOffers.Typables.Select(tray.PieceFor));
        pieces.AddRange(ExpressionOffers.Sources.Select(tray.PieceFor));
        return pieces.Where(piece => piece.IsVisible).Select(piece => (piece, ((Label)((HStack)piece).Children[1]).Text)).ToList();
    }

    /// <summary>
    /// What is typed in the tray's search leaves on every shelf only the pieces whose words hold it, ignoring case, while every
    /// shelf stays with its heading; clearing the search brings every piece back.
    /// </summary>
    [Fact]
    public void TheSearchNarrowsEveryShelfAndKeepsTheShelves()
    {
        var screen = Builder(null, _ => { });
        var tray = Panel(screen).Tray;
        var texts = screen.Editor.Texts;
        var offered = Offered(tray);
        var shelves = new[] { tray.Calculations, tray.Typed, tray.Sources };
        Assert.All(shelves, shelf => Assert.True(shelf.IsVisible));

        tray.Search("S");
        screen.Run(2);

        foreach (var (piece, words) in offered)
            Assert.Equal(words.IndexOf("s", StringComparison.OrdinalIgnoreCase) >= 0, piece.IsVisible);

        Assert.Contains(offered, entry => entry.Piece.IsVisible && entry.Piece.Parent!.Parent == tray.Calculations);
        Assert.Contains(offered, entry => entry.Piece.IsVisible && entry.Piece.Parent!.Parent == tray.Sources);
        Assert.DoesNotContain(offered, entry => entry.Piece.IsVisible && entry.Piece.Parent!.Parent == tray.Typed);
        Assert.All(shelves, shelf => Assert.True(shelf.IsVisible));
        Assert.True(screen.Shows(texts.ExpressionCalculations));
        Assert.True(screen.Shows(texts.ExpressionTyped));
        Assert.True(screen.Shows(texts.ExpressionCurrentValues));

        tray.Search("");
        screen.Run(2);

        Assert.All(offered, entry => Assert.True(entry.Piece.IsVisible, $"{entry.Words} is not back"));
    }

    /// <summary>While the search is typed and cleared again, the tray keeps the height it had at the first letter, so the board under it stays put.</summary>
    [Fact]
    public void TheBoardStaysPutWhileTheSearchIsTyped()
    {
        var screen = Builder(null, _ => { });
        var panel = Panel(screen);
        var tray = panel.Tray;
        var top = Top(panel.ShownFor(panel.Draft.Root)!);
        var lines = Top(tray.PieceFor(JoinKind.ArcTangentOfPoint));

        foreach (var typed in new[] { "s", "sq", "sqr", "sqrt", "sq", "" })
        {
            tray.Search(typed);
            screen.Run(2);
            Assert.Equal(top, Top(panel.ShownFor(panel.Draft.Root)!));
            if (typed == "sqrt")
                Assert.True(Top(tray.PieceFor(JoinKind.SquareRoot)) < lines, "the search left as many lines as there were");
        }
    }

    static float Left(Element element) => element.ToScreen(new Vector2(element.Bounds.X, element.Bounds.Y)).X;

    static float Top(Element element) => element.ToScreen(new Vector2(element.Bounds.X, element.Bounds.Y)).Y;

    /// <summary>A function dropped on the empty place opens its box with a place for each of its arguments, and once they are filled the builder works it out.</summary>
    [Fact]
    public void AFunctionDroppedTakesAValueInEachOfItsPlaces()
    {
        var screen = Builder(null, _ => { });
        var panel = Panel(screen);

        Drag(screen, panel.Tray.PieceFor(JoinKind.Clamped), panel.ShownFor(panel.Draft.Root)!);
        var join = Assert.IsType<DraftJoin>(panel.Draft.Root);
        Assert.Equal(JoinKind.Clamped, join.Kind);
        Assert.Equal(3, join.Parts.Count);
        Assert.All(join.Parts, part => Assert.IsType<DraftHole>(part));

        var given = new[] { 12L, 0L, 10L };
        for (var i = 0; i < given.Length; i++)
            panel.Draft.Fill((DraftHole)((DraftJoin)panel.Draft.Root).Parts[i], new DraftValue(new Operand(Literal.Of(given[i]))));

        screen.Run(3);
        Assert.True(panel.Reads, panel.Why);
        Assert.Equal("clamp(12, 0, 10)", panel.Draft.Built()!.Written);
        Assert.Equal(Template.Fill(screen.Editor.Texts.ExpressionNow, "value", "10"), panel.Now);
    }

    /// <summary>Pressing a function's name asks which other function of as many places goes in its place, and the one picked takes what it held.</summary>
    [Fact]
    public void AFunctionIsChangedByPressingItsName()
    {
        var screen = Builder(null, _ => { });
        var panel = Panel(screen);
        var draft = panel.Draft;
        draft.Fill((DraftHole)draft.Root, new DraftJoin(JoinKind.SquareRoot));
        draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[0], new DraftValue(new Operand(Literal.Of(90L))));
        screen.Run(3);
        var texts = screen.Editor.Texts;
        var name = ((HStack)panel.ShownFor(draft.Root)!).Children.OfType<Chip>().Single(chip => chip.Text == ExpressionWords.Symbol(texts, JoinKind.SquareRoot) + "(");

        var at = Middle(name);
        screen.Do("drag", Say(at.X), Say(at.Y), Say(at.X), Say(at.Y));
        screen.Run(3);
        screen.Editor.PressAnswer(ExpressionWords.Symbol(texts, JoinKind.Sine));
        screen.Run(3);

        Assert.Equal("sin(90)", draft.Built()!.Written);
        Assert.Equal(Template.Fill(texts.ExpressionNow, "value", "1"), panel.Now);
    }

    /// <summary>
    /// A node on the board names what it holds as that thing is named everywhere, with no word for its kind: a state or a
    /// setting under its mark, a block value as a member; only a reading of several blocks has a word, how it combines them.
    /// </summary>
    [Fact]
    public void ANodeNamesWhatItHoldsUnderItsMark()
    {
        var program = Program.Replace("sprocket 3 alpha 1", "sprocket 3 alpha 7").Replace("    sequence 1 {", "    let n = 0\n\n    sequence 1 {");
        var screen = Builder(null, _ => { }, program: program);
        var panel = Panel(screen);
        var draft = panel.Draft;
        var one = new BlockReading(new Framework.Game.Members.MemberKey("sprocket", "position"), Combination.None, new List<Literal>(),
            new List<string> { "left" });
        var several = new BlockReading(new Framework.Game.Members.MemberKey("sprocket", "position"), Combination.Average, new List<Literal>(),
            new List<string> { "left", "right" });
        draft.Fill((DraftHole)draft.Root, new DraftJoin(JoinKind.Add));
        var sum = (DraftJoin)draft.Root;
        draft.Fill((DraftHole)sum.Parts[0], new DraftJoin(JoinKind.Add));
        draft.Fill((DraftHole)sum.Parts[1], new DraftJoin(JoinKind.Add));
        var left = (DraftJoin)sum.Parts[0];
        var right = (DraftJoin)sum.Parts[1];
        draft.Fill((DraftHole)left.Parts[0], new DraftValue(new StateOperand("n")));
        draft.Fill((DraftHole)left.Parts[1], new DraftValue(new Operand(Reach)));
        draft.Fill((DraftHole)right.Parts[0], new DraftValue(one));
        draft.Fill((DraftHole)right.Parts[1], new DraftValue(several));
        screen.Run(3);
        var texts = screen.Editor.Texts;

        AssertNamed(panel.ShownFor(left.Parts[0])!, "n", Symbols.State);
        AssertNamed(panel.ShownFor(left.Parts[1])!, "Reach", Symbols.Setting);
        AssertNamed(panel.ShownFor(right.Parts[0])!, null, Symbols.Value);
        AssertNamed(panel.ShownFor(right.Parts[1])!, null, Symbols.Value);

        Assert.DoesNotContain(((HStack)panel.ShownFor(left.Parts[0])!).Children.OfType<Button>(), button => !(button is Chip));
        Assert.DoesNotContain(((HStack)panel.ShownFor(left.Parts[1])!).Children.OfType<Button>(), button => !(button is Chip));
        Assert.DoesNotContain(((HStack)panel.ShownFor(right.Parts[0])!).Children.OfType<Button>(), button => !(button is Chip));
        Assert.Equal(texts.ExpressionKindAverage, Assert.Single(((HStack)panel.ShownFor(right.Parts[1])!).Children.OfType<Button>(), button => !(button is Chip)).Text);
    }

    /// <summary>Asserts <paramref name="node" /> says one thing, <paramref name="named" /> where given, under <paramref name="mark" />, with no word beside it for its kind.</summary>
    static void AssertNamed(Element node, string? named, string mark)
    {
        var children = ((HStack)node).Children;
        Assert.Empty(children.OfType<Label>());
        var chip = Assert.Single(children.OfType<Chip>());
        var marked = Assert.Single(chip.Pieces.Children.OfType<MarkedName>());
        Assert.Equal(mark, marked.Mark);
        if (named != null)
            Assert.Equal(named, marked.Name);
    }

    /// <summary>Pressing how a reading combines its blocks, such as average, asks which other way goes in its place: sum, lowest or highest.</summary>
    [Fact]
    public void HowAReadingCombinesIsChangedByPressingIt()
    {
        var screen = Builder(null, _ => { });
        var panel = Panel(screen);
        var draft = panel.Draft;
        var reading = new BlockReading(new Framework.Game.Members.MemberKey("sprocket", "position"), Combination.Average, new List<Literal>(),
            new List<string> { "left", "right" });
        draft.Fill((DraftHole)draft.Root, new DraftValue(reading));
        screen.Run(3);
        var texts = screen.Editor.Texts;
        var combining = ((HStack)panel.ShownFor(draft.Root)!).Children.OfType<Button>().Single(button => button.Text == texts.ExpressionKindAverage);

        combining.Command!.Execute();
        screen.Run(3);
        Assert.True(screen.Shows(texts.ExpressionKindHighest));
        screen.Editor.PressAnswer(texts.ExpressionKindSum);
        screen.Run(3);

        var value = Assert.IsType<DraftValue>(draft.Root);
        var combined = Assert.IsType<BlockReading>(value.Atom);
        Assert.Equal(Combination.Sum, combined.Combine);
        Assert.Equal(new[] { "left", "right" }, combined.Targets);
        Assert.True(draft.CanUndo);
    }

    /// <summary>
    /// The pointer on a calculation's grip washes what a grab would take: that calculation, each calculation inside it, and each
    /// value in them taken along, quieter; off the grip, nothing is.
    /// </summary>
    [Fact]
    public void ACalculationsGripShowsWhatItWouldTake()
    {
        var screen = Builder(null, _ => { });
        var panel = Panel(screen);
        var draft = panel.Draft;
        draft.Fill((DraftHole)draft.Root, new DraftJoin(JoinKind.Multiply));
        draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[0], new DraftJoin(JoinKind.Add));
        draft.Fill((DraftHole)((DraftJoin)((DraftJoin)draft.Root).Parts[0]).Parts[0], new DraftValue(new Operand(Reach)));
        screen.Run(3);
        var outer = (DraftJoin)draft.Root;
        var inner = (DraftJoin)outer.Parts[0];
        var grip = Middle(((HStack)panel.ShownFor(outer)!).Children[0]);

        screen.Do("move", Say(grip.X), Say(grip.Y));
        screen.Run(2);
        Assert.True(panel.ShownFor(outer)!.Is(LookStates.Grabbable));
        Assert.True(panel.ShownFor(inner)!.Is(LookStates.Grabbable));
        Assert.True(panel.ShownFor(inner.Parts[0])!.Is(LookStates.TakenAlong));
        Assert.False(panel.ShownFor(inner.Parts[0])!.Is(LookStates.Grabbable));

        screen.Do("move", "2", "2");
        screen.Run(2);
        Assert.False(panel.ShownFor(outer)!.Is(LookStates.Grabbable));
        Assert.False(panel.ShownFor(inner)!.Is(LookStates.Grabbable));
    }

    /// <summary>A value lit while the pointer is on its grip goes plain again as the pointer leaves it.</summary>
    [Fact]
    public void AGripLetsGoAsThePointerLeavesIt()
    {
        var screen = Builder(null, _ => { });
        var panel = Panel(screen);
        var draft = panel.Draft;
        draft.Fill((DraftHole)draft.Root, new DraftJoin(JoinKind.Add));
        draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[0], new DraftValue(new Operand(Reach)));
        screen.Run(3);
        var join = (DraftJoin)draft.Root;
        var value = join.Parts[0];
        var valueGrip = Middle(((HStack)panel.ShownFor(value)!).Children[0]);

        screen.Do("move", Say(valueGrip.X), Say(valueGrip.Y));
        screen.Run(2);
        Assert.True(panel.ShownFor(value)!.Is(LookStates.Grabbable));
        screen.Do("move", "2", "2");
        screen.Run(2);

        Assert.False(panel.ShownFor(join)!.Is(LookStates.Grabbable));
        Assert.False(panel.ShownFor(value)!.Is(LookStates.Grabbable), "the value stayed washed after the pointer left its grip");
    }

    /// <summary>While a piece is carried, passing over another grip lights nothing it would take: only the places the piece can go are lit.</summary>
    [Fact]
    public void NoGripLightsWhileAPieceIsCarried()
    {
        var screen = Builder(null, _ => { });
        var panel = Panel(screen);
        var draft = panel.Draft;
        draft.Fill((DraftHole)draft.Root, new DraftJoin(JoinKind.Add));
        draft.Fill((DraftHole)((DraftJoin)draft.Root).Parts[0], new DraftValue(new Operand(Reach)));
        screen.Run(3);
        var join = (DraftJoin)draft.Root;
        var joinGrip = ((HStack)panel.ShownFor(join)!).Children[0];

        Drag(screen, panel.Tray.PieceFor(KindClass.Number), joinGrip, held: true);

        Assert.True(panel.IsDragging);
        Assert.False(panel.ShownFor(join)!.Is(LookStates.Grabbable));
        Assert.False(panel.ShownFor(join.Parts[0])!.Is(LookStates.TakenAlong));
        screen.Scene.Up();
        screen.Run(3);
    }

    /// <summary>While a place is empty the page says it has to be filled, which is why Done cannot be pressed.</summary>
    [Fact]
    public void AnUnfinishedExpressionSaysWhyItCannotBeUsed()
    {
        var screen = Builder(null, _ => { });
        var panel = Panel(screen);

        Assert.False(panel.Reads);
        Assert.Equal(screen.Editor.Texts.ExpressionUnfinished, panel.Why);
        Assert.True(screen.Shows(screen.Editor.Texts.ExpressionUnfinished));
    }

    /// <summary>A calculation dropped on a value puts the value in its first place and leaves the rest empty.</summary>
    [Fact]
    public void ACalculationOnAValueTakesItIn()
    {
        var screen = Builder(Reach, _ => { });
        var panel = Panel(screen);

        Drag(screen, panel.Tray.PieceFor(JoinKind.Add), panel.ShownFor(panel.Draft.Root)!);

        var join = Assert.IsType<DraftJoin>(panel.Draft.Root);
        Assert.IsType<DraftValue>(join.Parts[0]);
        Assert.IsType<DraftHole>(join.Parts[1]);
    }

    /// <summary>A value dropped in the bin leaves its place empty, and Undo puts it back.</summary>
    [Fact]
    public void TheBinEmptiesAPlaceAndUndoFillsItAgain()
    {
        var screen = Builder(Literal.Worked(new Arithmetic(Operator.Add, new Operand(Reach), new Operand(Literal.Of(2L)))), _ => { });
        var panel = Panel(screen);
        var join = (DraftJoin)panel.Draft.Root;

        Drag(screen, panel.ShownFor(join.Parts[0])!, panel.Tray.Bin);
        Assert.IsType<DraftHole>(((DraftJoin)panel.Draft.Root).Parts[0]);

        screen.Editor.Screen.Undo!.Execute();
        screen.Run(3);
        Assert.Equal("Reach + 2", panel.Draft.Built()!.Written);
    }

    /// <summary>A value dragged to an empty place moves there, leaving its own place empty.</summary>
    [Fact]
    public void AValueMovesToAnEmptyPlace()
    {
        var screen = Builder(Reach, _ => { });
        var panel = Panel(screen);
        Drag(screen, panel.Tray.PieceFor(JoinKind.Subtract), panel.ShownFor(panel.Draft.Root)!);
        var join = (DraftJoin)panel.Draft.Root;

        Drag(screen, panel.ShownFor(join.Parts[0])!, panel.ShownFor(join.Parts[1])!);

        join = (DraftJoin)panel.Draft.Root;
        Assert.IsType<DraftHole>(join.Parts[0]);
        Assert.IsType<DraftValue>(join.Parts[1]);
    }

    /// <summary>Done gives the expression as it was built, its fixed parts as they stand.</summary>
    [Fact]
    public void DoneGivesTheExpressionAsBuilt()
    {
        Literal given = default;
        var screen = Builder(Literal.Worked(TwiceThreePlusReach()), value => given = value);
        var panel = Panel(screen);

        Assert.Equal(Template.Fill(screen.Editor.Texts.ExpressionNow, "value", "11"), panel.Now);

        screen.Do("press", screen.Editor.Texts.ChromeDone);
        screen.Run(3);
        Assert.True(given.IsExpression);
        Assert.Equal("2 * 3 + Reach", given.Tree.Written);
    }

    /// <summary>Optimize works out the fixed parts as one change Undo takes back, and pressed again says there is nothing left to optimize.</summary>
    [Fact]
    public void OptimizeWorksOutTheFixedParts()
    {
        var screen = Builder(Literal.Worked(TwiceThreePlusReach()), _ => { });
        var panel = Panel(screen);

        screen.Do("press", screen.Editor.Texts.ExpressionOptimize);
        screen.Run(3);
        Assert.Equal("6 + Reach", panel.Draft.Built()!.Written);
        Assert.Equal("", panel.Optimized);

        screen.Do("press", screen.Editor.Texts.ExpressionOptimize);
        screen.Run(3);
        Assert.Equal(screen.Editor.Texts.ExpressionNothingToOptimize, panel.Optimized);

        screen.Editor.Screen.Undo!.Execute();
        screen.Run(3);
        Assert.Equal("2 * 3 + Reach", panel.Draft.Built()!.Written);
        Assert.Equal("", panel.Optimized);
    }

    /// <summary>Optimize works out a box with no empty place in it while another place is still empty.</summary>
    [Fact]
    public void OptimizeWorksOutWhatIsWholeAroundAnEmptyPlace()
    {
        var screen = Builder(Literal.Worked(TwiceThreePlusReach()), _ => { });
        var panel = Panel(screen);
        var join = (DraftJoin)panel.Draft.Root;
        Drag(screen, panel.ShownFor(join.Parts[1])!, panel.Tray.Bin);

        panel.Optimize();
        screen.Run(3);

        var optimized = (DraftJoin)panel.Draft.Root;
        Assert.Equal("6", ((DraftValue)optimized.Parts[0]).Atom.Written);
        Assert.IsType<DraftHole>(optimized.Parts[1]);
    }

    static Expression TwiceThreePlusReach() => new Arithmetic(Operator.Add,
        new Arithmetic(Operator.Multiply, new Operand(Literal.Of(2L)), new Operand(Literal.Of(3L))), new Operand(Reach));

    /// <summary>A value of the wrong kind says so, and cannot be done.</summary>
    [Fact]
    public void AValueOfTheWrongKindSaysSoAndCannotBeDone()
    {
        var screen = Builder(Literal.Setting("Label"), _ => { });
        var panel = Panel(screen);

        Assert.False(panel.Reads);
        Assert.Equal("The result of this expression is text, but Reach can only hold numbers. You can change the expression to give numbers.", panel.Why);
        Assert.False(Assert.IsType<ExpressionPage>(screen.Editor.Current).CanPrimary);
    }

    /// <summary>A value that can have decimals, where only a whole number fits, says it can be rounded, and cannot be done.</summary>
    [Fact]
    public void DecimalsWhereAWholeNumberFitsSayRoundIt()
    {
        var screen = Builder(Reach, _ => { }, "integer");
        var panel = Panel(screen);

        Assert.False(panel.Reads);
        Assert.Equal("The result of this expression can hold decimals, but Reach can only hold whole numbers. You can round it to choose which whole number it gets.", panel.Why);
    }

    /// <summary>
    /// Expression… on a step's value opens the builder on the value as it stands, and Done brings what was built back to
    /// the values panel, which gives it to the step.
    /// </summary>
    [Fact]
    public void ExpressionOpensTheBuilderOnTheValueAndDoneGivesItToTheStep()
    {
        var sim = ValuesPanelTests.Arm(out _, out var sequence);
        var page = Assert.IsType<SequencePage>(sim.Editor.Current);
        var form = page.Giving!.Form;
        form.MarkOf(0)!.Command!.Execute();
        sim.Tick();
        sim.Editor.PressAnswer(sim.Editor.Texts.ValueExpression);
        sim.Tick();
        sim.Tick();

        var builder = Assert.IsType<ExpressionPage>(sim.Editor.Current);
        var panel = builder.Panel!;
        var start = Assert.IsType<DraftValue>(panel.Draft.Root);
        panel.Draft.Wrap(start, JoinKind.Add);
        panel.Draft.Fill((DraftHole)((DraftJoin)panel.Draft.Root).Parts[1], new DraftValue(new Operand(Reach)));
        sim.Tick();
        Assert.True(panel.Reads, panel.Why);

        builder.Primary();
        sim.Tick();
        Assert.Same(page, sim.Editor.Current);
        Assert.True(form.HeldAt(0).IsExpression);

        page.Giving!.Done();
        sim.Tick();
        var act = Assert.IsType<Act>(Assert.Single(sequence.Steps));
        Assert.Equal("10 + Reach", act.Arguments[0].Tree.Written);
    }
}
