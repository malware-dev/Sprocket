using System.Text;
using Lumel;
using Lumel.Drawing;
using Lumel.Text;
using VRageMath;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Look
{
    /// <summary>
    /// Draws a name a player gave as Sprocket shows every such name: in Maltek Mono on a pill, with the mark of its kind inside
    /// the pill before the words.
    /// </summary>
    /// <remarks>
    /// <see cref="Measure" /> runs for every word the rich text tries on a line, so it allocates nothing; the mark is measured
    /// once per size and stored.
    /// </remarks>
    public sealed class NameSpanRenderer : SpanRenderer
    {
        // The code look of Lumel's GameTheme.RichText (Styling/GameTheme.cs), which names share.
        static readonly Thickness Room = new Thickness(8f, 2f);
        static readonly Color Wash = new Color(0, 0, 0, 120);

        // Chosen by eye against the words of a page, as MarkImage's height is.
        const float MarkHeight = 0.75f;
        const float MarkGap = 4f;

        readonly string _symbol;
        readonly StringBuilder _measuring;
        float _measuredAt = -1f;
        Vector2 _mark;

        /// <summary>A drawer for names of the kind whose mark is <paramref name="symbol" />, one of <see cref="Symbols" />, or null for a name with no mark.</summary>
        public NameSpanRenderer(string symbol)
        {
            _symbol = symbol;
            _measuring = symbol == null ? null : new StringBuilder(symbol);
        }

        /// <inheritdoc />
        public override SpanSize Measure(IGraphics g, StringBuilder words, SpanPiece piece)
        {
            return new SpanSize(Room.Left + MarkWidth(g, piece) + g.MeasureText(TextSizes.Mono, words, piece.Size).X + Room.Right);
        }

        /// <inheritdoc />
        public override void Draw(IGraphics g, string words, SpanPiece piece, RectangleF box, Color ink)
        {
            g.FillPill(new RectangleF(box.X, box.Y - Room.Top, box.Width, box.Height + Room.Vertical), Wash, piece.StartsSpan, piece.EndsSpan);

            var x = box.X + Room.Left;
            if (_symbol != null && piece.StartsSpan)
            {
                var mark = Mark(g, piece.Size);
                g.DrawText(Symbols.Font, _symbol, new Vector2(x, box.Y + (box.Height - mark.Y) * 0.5f), piece.Size * MarkHeight, ink);
                x += mark.X + MarkGap;
            }

            g.DrawText(TextSizes.Mono, words, new Vector2(x, box.Y), piece.Size, ink);
        }

        float MarkWidth(IGraphics g, SpanPiece piece)
        {
            return _symbol == null || !piece.StartsSpan ? 0f : Mark(g, piece.Size).X + MarkGap;
        }

        Vector2 Mark(IGraphics g, float size)
        {
            if (_measuredAt != size)
            {
                _mark = g.MeasureText(Symbols.Font, _measuring, size * MarkHeight);
                _measuredAt = size;
            }

            return _mark;
        }
    }
}
