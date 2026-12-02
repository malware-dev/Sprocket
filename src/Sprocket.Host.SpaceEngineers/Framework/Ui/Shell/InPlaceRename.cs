using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Tips;
using Lumel;
using Lumel.Images;
using Lumel.Layout;
using Lumel.Text;
using Lumel.Input;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Shell
{
    /// <summary>
    /// Renaming in place for an element showing a name: a box takes the place of the name's words while it is typed, and a
    /// pencil after them says the name can be given there.
    /// </summary>
    /// <remarks>Every element renamed in place runs its renaming through one of these, so they all rename alike.</remarks>
    public sealed class InPlaceRename
    {
        readonly Element _owner;
        readonly Element _words;
        readonly TextBox _box;
        readonly Glyph _pen;
        InputTransparency _passing;
        bool _renaming;
        string _about;

        /// <summary>
        /// Renaming for <paramref name="owner" />, whose words <paramref name="words" /> give way to <paramref name="box" /> while
        /// the name is typed, with <paramref name="pen" /> after them.
        /// </summary>
        public InPlaceRename(Element owner, Element words, TextBox box, Glyph pen)
        {
            _owner = owner;
            _words = words;
            _box = box;
            _pen = pen;
        }

        /// <summary>The box the name is typed in.</summary>
        public TextBox Box => _box;

        /// <summary>Whether the name is being typed.</summary>
        public bool IsRenaming => _renaming;

        /// <summary>Whether the name can be given here, which shows the pencil.</summary>
        public bool CanRename
        {
            get { return _pen.IsVisible; }
            set { _pen.IsVisible = value; }
        }

        /// <summary>Sizes the pencil, and the room before it, to a name drawn at <paramref name="nameSize" />, in the same proportion for every name.</summary>
        /// <remarks>The name's words end with <see cref="Styles.NameTrail" /> of room, which the room before the pencil includes.</remarks>
        public void SizePen(float nameSize)
        {
            var pen = nameSize * TextSizes.PenToName;
            var before = nameSize * TextSizes.PenGapToName - Styles.NameTrail;
            var lift = _pen.Base.Padding ?? new Thickness(0f);
            _pen.Base.FontSize = pen;
            _pen.Base.Padding = new Thickness(before, lift.Top, 0f, lift.Bottom);
            _pen.Placement = FixedSize.Size(before + pen, nameSize);
        }

        /// <summary>What the element is and what pressing it does, its tip while no name is being typed, in markdown-lite; null for nothing.</summary>
        public string About
        {
            get { return _about; }
            set
            {
                _about = value;
                if (!_renaming)
                    _owner.Tip = CodexTip.For(_owner.Tip, value, true);
            }
        }

        /// <summary>Puts <paramref name="name" /> in the box, all of it selected, in place of the words and the pencil's light.</summary>
        public void Begin(string name)
        {
            _renaming = true;

            // The box takes the presses on it while the name is typed, which the element may otherwise take for its own.
            _passing = _owner.InputTransparency;
            _owner.InputTransparency = InputTransparency.None;
            _pen.Base.Tint = Palette.None;
            _owner.Tip = null;
            _words.IsVisible = false;
            _box.IsVisible = true;
            _box.Text = name;
            _box.SelectAll();
        }

        /// <summary>Shows the words again in place of the box.</summary>
        public void End()
        {
            _renaming = false;
            _owner.InputTransparency = _passing;
            _pen.Base.Tint = Palette.Faint;
            _words.IsVisible = true;
            _box.IsVisible = false;
            Refuse(null);
            _owner.Tip = CodexTip.For(_owner.Tip, _about, true);
        }

        /// <summary>Marks the box as holding a name that cannot be given, saying <paramref name="why" /> on the box and the element, or clears the mark for null.</summary>
        public void Refuse(string why)
        {
            _box.Set(LookStates.Wrong, why != null);
            _box.Tip = EssentialTip.For(_box.Tip, why);
            _owner.Tip = why == null ? null : EssentialTip.For(_owner.Tip, why);
        }
    }
}
