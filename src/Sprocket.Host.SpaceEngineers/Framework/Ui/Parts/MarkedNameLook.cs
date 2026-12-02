using Lumel.Layout;
using Lumel.Styling;
using VRageMath;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>What a name shown under its mark looks like in one state, on top of what any stack does: the face, size and color of its words, and the tint of its mark.</summary>
    public class MarkedNameLook : StackLook
    {
        Color? _color;
        string _font;
        float? _fontSize;
        Color? _markTint;

        /// <summary>Which face the words are drawn in, or null to leave it to the looks beneath.</summary>
        public string Font
        {
            get { return _font; }
            set
            {
                _font = value;
                OnChanged();
            }
        }

        /// <summary>How tall a line of the words is, in UI units, or null to leave it to the looks beneath.</summary>
        public float? FontSize
        {
            get { return _fontSize; }
            set
            {
                _fontSize = value;
                OnChanged();
            }
        }

        /// <summary>The color of the words, or null to leave it to the looks beneath.</summary>
        public Color? Color
        {
            get { return _color; }
            set
            {
                _color = value;
                OnChanged();
            }
        }

        /// <summary>The color of the mark, or null for the quiet color marks beside words are drawn in.</summary>
        public Color? MarkTint
        {
            get { return _markTint; }
            set
            {
                _markTint = value;
                OnChanged();
            }
        }

        /// <inheritdoc />
        public override void Merge(ElementLook over)
        {
            base.Merge(over);
            var look = over as MarkedNameLook;
            if (look == null)
                return;

            _font = look._font ?? _font;
            _fontSize = look._fontSize ?? _fontSize;
            _color = look._color ?? _color;
            _markTint = look._markTint ?? _markTint;
        }

        /// <inheritdoc />
        public override void Clear()
        {
            base.Clear();
            _font = null;
            _fontSize = null;
            _color = null;
            _markTint = null;
        }
    }
}
