using System.Text;
using Lumel.Drawing;
using Lumel.Images;
using VRageMath;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Look
{
    /// <summary>One symbol, drawn in the color the screens draw marks in, three quarters the height of its line and centered in its room.</summary>
    public sealed class MarkImage : IImageSource
    {
        // Chosen by eye against the words of a page.
        const float Height = 0.75f;

        readonly string _symbol;
        readonly MarkImages _catalog;
        readonly StringBuilder _measuring;

        // The symbol's size at a size of one: a measure is the font's pixel metrics times the scale the size gives
        // (Sim/Content/SeFontMetrics.cs, transcribed from the game), so it grows in step with the size.
        Vector2 _perSize;
        bool _measured;

        /// <summary>The mark <paramref name="symbol" />, drawn in the shade <paramref name="catalog" /> gives its marks.</summary>
        public MarkImage(string symbol, MarkImages catalog)
        {
            _symbol = symbol;
            _catalog = catalog;
            _measuring = new StringBuilder(symbol);
        }

        /// <inheritdoc />
        public Vector2 Size => new Vector2(Height, 1f);

        /// <inheritdoc />
        /// <remarks>Measures the symbol the first time it is drawn, and scales that for every height after.</remarks>
        public void Draw(IGraphics g, RectangleF destination, Color tint, float rotation)
        {
            var size = destination.Height * Height;
            if (!_measured && size > 0f)
            {
                _perSize = g.MeasureText(Symbols.Font, _measuring, size) / size;
                _measured = true;
            }

            var measured = _perSize * size;

            // White is the tint of a mark outside any link; inside one it takes the link's own color.
            var color = tint == Color.White ? _catalog.Shade : tint;
            g.DrawText(Symbols.Font, _symbol, new Vector2(
                destination.X + (destination.Width - measured.X) * 0.5f,
                destination.Y + (destination.Height - measured.Y) * 0.5f), size, color);
        }
    }
}
