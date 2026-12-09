using Lumel.Styling;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>How a name shown under its mark looks: the face, size and color of its words, and the tint of its mark.</summary>
    public class MarkedNameStyle : Style<MarkedName, MarkedNameLook>
    {
        /// <summary>A style with nothing set, which applies as the neutral values.</summary>
        public MarkedNameStyle()
        {
        }

        /// <summary>A style that is everything <paramref name="basedOn" /> is, with whatever this sets laid over it.</summary>
        public MarkedNameStyle(IStyle<MarkedName> basedOn) : base(basedOn)
        {
        }
    }
}
