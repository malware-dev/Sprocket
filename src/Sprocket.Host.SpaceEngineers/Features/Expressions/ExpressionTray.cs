using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using System;
using Lumel;
using Lumel.Drawing;
using Lumel.Controls;
using Lumel.Layout;
using Lumel.Text;
using VRageMath;

namespace Sprocket.Host.SpaceEngineers.Features.Expressions
{
    /// <summary>
    /// The shelves of the expression page that pieces are dragged from, the calculations, the comparisons and what joins flags,
    /// the fixed values to type and the kinds of value to choose, with the bin beside them that parts are dropped in to remove them.
    /// </summary>
    public partial class ExpressionTray : VStack
    {
        // The height the tray stood at when the search was first typed into, held until it is cleared, or 0 while nothing is held.
        float _held;

        /// <summary>A tray whose pieces are each handed to <paramref name="grab" /> with their grip and what dragging them carries.</summary>
        public ExpressionTray(Action<DragHandle, Element, Dragged> grab)
        {
            CreateView();
            _search.Edited += OnSearched;
            foreach (var kind in ExpressionOffers.Calculations)
                _calculations.Add(Piece(new Dragged { Kind = kind }, grab));

            foreach (var kind in ExpressionOffers.Conditions)
                _conditions.Add(Piece(new Dragged { Kind = kind }, grab));

            foreach (var kind in ExpressionOffers.Typables)
                _typed.Add(Piece(new Dragged { Source = ValueSource.Typed, Typed = kind }, grab));

            foreach (var source in ExpressionOffers.Sources)
                _sources.Add(Piece(new Dragged { Source = source }, grab));
        }

        /// <summary>The bin parts are dropped in to remove them.</summary>
        public Element Bin => _bin;

        /// <summary>The box every shelf is searched from.</summary>
        public SearchBox Search => _search;

        /// <summary>The shelf of calculations.</summary>
        public ExpressionShelf Calculations => _calculations;

        /// <summary>The shelf of comparisons and what joins and turns over flags.</summary>
        public ExpressionShelf Conditions => _conditions;

        /// <summary>The shelf of values typed in.</summary>
        public ExpressionShelf Typed => _typed;

        /// <summary>The shelf of values chosen once they are dropped.</summary>
        public ExpressionShelf Sources => _sources;

        /// <summary>The piece for the calculation <paramref name="kind" />.</summary>
        public Element PieceFor(JoinKind kind)
        {
            var at = ExpressionOffers.PlaceOf(ExpressionOffers.Calculations, kind);
            return at >= 0 ? _calculations[at] : _conditions[ExpressionOffers.PlaceOf(ExpressionOffers.Conditions, kind)];
        }

        /// <summary>The piece for the kind of value <paramref name="source" />.</summary>
        public Element PieceFor(ValueSource source) => _sources[ExpressionOffers.PlaceOf(ExpressionOffers.Sources, source)];

        /// <summary>The piece for a value of <paramref name="kind" /> typed in.</summary>
        public Element PieceFor(KindClass kind) => _typed[ExpressionOffers.PlaceOf(ExpressionOffers.Typables, kind)];

        /// <summary>Brings the words to <paramref name="texts" />.</summary>
        public void Show(Texts texts)
        {
            _search.Hint = texts.PickSearch;
            _calculations.Show(texts.ExpressionCalculations);
            _conditions.Show(texts.ExpressionCompare);
            _typed.Show(texts.ExpressionTyped);
            _sources.Show(texts.ExpressionCurrentValues);
            _binWords.Text = texts.ExpressionBin;
            _bin.Tip = CodexTip.For(null, texts.Codex.ExpressionBinAbout, true);
            for (var i = 0; i < ExpressionOffers.Calculations.Count; i++)
                _calculations.Word(i, ExpressionWords.Symbol(texts, ExpressionOffers.Calculations[i]), ExpressionWords.About(texts, ExpressionOffers.Calculations[i]));

            for (var i = 0; i < ExpressionOffers.Conditions.Count; i++)
                _conditions.Word(i, ExpressionWords.Symbol(texts, ExpressionOffers.Conditions[i]), ExpressionWords.About(texts, ExpressionOffers.Conditions[i]));

            for (var i = 0; i < ExpressionOffers.Typables.Count; i++)
                _typed.Word(i, ExpressionWords.Said(texts, ExpressionOffers.Typables[i]), texts.Codex.ExpressionTypedAbout);

            for (var i = 0; i < ExpressionOffers.Sources.Count; i++)
                _sources.Word(i, ExpressionWords.Said(texts, ExpressionOffers.Sources[i]), ExpressionWords.About(texts, ExpressionOffers.Sources[i]));

            Narrow();
        }

        /// <summary>
        /// Shows only the pieces that can go somewhere in a value of <paramref name="system" /> able to hold <paramref name="usable" />,
        /// as <paramref name="types" /> says what its values hold: the comparisons and what joins flags only where <paramref name="tests" />
        /// says a condition is built, no box at all where <paramref name="single" /> says the value is one alone, and a shelf
        /// only while it holds a piece.
        /// </summary>
        public void Offer(AutomationSystem system, KindClass usable, ITypeScope types, bool tests, bool single, State made = null)
        {
            for (var i = 0; i < ExpressionOffers.Calculations.Count; i++)
                _calculations.Offer(i, !single && ExpressionOffers.Offers(ExpressionOffers.Calculations[i], usable, types));

            for (var i = 0; i < ExpressionOffers.Conditions.Count; i++)
                _conditions.Offer(i, tests && !single && ExpressionOffers.Offers(ExpressionOffers.Conditions[i], usable, types));

            for (var i = 0; i < ExpressionOffers.Typables.Count; i++)
                _typed.Offer(i, (ExpressionOffers.Typables[i] & usable) != KindClass.None);

            _sources.Offer(ExpressionOffers.PlaceOf(ExpressionOffers.Sources, ValueSource.Setting), ExpressionOffers.Settings(system, usable, types).Count > 0);
            _sources.Offer(ExpressionOffers.PlaceOf(ExpressionOffers.Sources, ValueSource.State), ExpressionOffers.States(system, usable, types, made).Count > 0);
            Release();
            Narrow();
        }

        /// <inheritdoc />
        /// <remarks>While a search is typed, at least as tall as the tray stood at its first letter, so what is under it stays put.</remarks>
        protected override Vector2 MeasureContent(IGraphics g, Vector2 available)
        {
            var measured = base.MeasureContent(g, available);
            return _held > measured.Y ? new Vector2(measured.X, _held) : measured;
        }

        // Holds the height the tray stands at as a search starts, lets it go as the search is cleared, and narrows the shelves.
        void OnSearched()
        {
            if (_search.Text.Length == 0)
                _held = 0f;
            else if (_held == 0f)
                _held = Bounds.Height;

            InvalidateMeasure();
            Narrow();
        }

        // Lets the held height go, so a change other than the search sizes the tray; the next letter typed holds again.
        void Release()
        {
            if (_held == 0f)
                return;

            _held = 0f;
            InvalidateMeasure();
        }

        void Narrow()
        {
            _calculations.Narrow(_search.Text);
            _conditions.Narrow(_search.Text);
            _typed.Narrow(_search.Text);
            _sources.Narrow(_search.Text);
        }

        // A piece: a grip and the words, dragged as a copy of itself.
        static HStack Piece(Dragged dragged, Action<DragHandle, Element, Dragged> grab)
        {
            var piece = new HStack { Style = Styles.ExpressionPiece };
            var grip = new DragHandle { Placement = FixedSize.Size(16f, 24f), CanDrag = true };
            piece.Children.Add(grip);
            piece.Children.Add(new Label { Base = { Color = Palette.Ink } });
            grab(grip, piece, dragged);
            return piece;
        }
    }
}
