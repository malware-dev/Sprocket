using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Shell;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Tips;
using Lumel;
using Lumel.Controls;
using Lumel.Input;
using Lumel.Layout;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Arranging
{
    /// <summary>A category in a list of a system's things, such as its slots or sequences: its name over those under it, with a grip that carries them all, and a bin.</summary>
    public partial class CategoryRow : HStack, IReorderable, IDragged
    {
        string _category = "";

        /// <summary>A category with no name yet.</summary>
        public CategoryRow()
        {
            CreateView();
        }

        /// <summary>What the category is called.</summary>
        public string Name
        {
            get { return _category; }
            set
            {
                _category = value ?? "";
                _name.SayName(_category.ToUpperInvariant());
            }
        }

        /// <summary>What pressing the name does, which is letting it be typed, or null where it cannot be changed.</summary>
        /// <remarks>Shown with a pencil while it renames, and as the name alone where it does not.</remarks>
        public ICommand Renames
        {
            get { return _name.Command; }
            set
            {
                _name.Command = value;
                _name.CanRename = value != null;
            }
        }

        /// <summary>
        /// What pressing the name does where it opens the category's panel, its name and settings, rather than letting the name be
        /// typed in place; drawn as a button, with no pencil. Set instead of <see cref="Renames" />.
        /// </summary>
        public ICommand Opens
        {
            set
            {
                _name.Command = value;
                _name.CanRename = false;
                _name.Style = value != null ? Styles.CategoryChipBoxed : Styles.CategoryChip;
            }
        }

        /// <summary>What pressing the name does, said where the pointer rests on it; null for nothing.</summary>
        public string RenamesAbout
        {
            set { _name.About = value; }
        }

        /// <summary>The name, which is given in place.</summary>
        public SlotChip Plate => _name;

        /// <summary>What pressing the bin does, which is removing the category, or null where it cannot be.</summary>
        public ICommand Removes
        {
            get { return _remove.Command; }
            set
            {
                _remove.Command = value;
                _remove.IsEnabled = value != null;
            }
        }

        /// <summary>What pressing the bin does, or why it cannot be pressed, said where the pointer rests on it.</summary>
        public string RemovesAbout
        {
            set { _remove.Tip = EssentialTip.For(_remove.Tip, value); }
        }

        /// <summary>
        /// Whether it can be changed at all: where it cannot, it shows its name alone, with no grip and no bin, its words
        /// standing where a row's mark does.
        /// </summary>
        public bool Arranged
        {
            set
            {
                _grip.IsVisible = value;
                _remove.IsVisible = value;
                Base.Padding = new Thickness(0f, Gaps.Sections - Gaps.Items, 0f, 0f);
            }
        }

        /// <summary>Lets the grip be taken where <paramref name="can" />, dimmed where not, saying <paramref name="about" /> where the pointer rests on it.</summary>
        public void Grips(bool can, string about)
        {
            _grip.CanDrag = can;
            _grip.Base.Color = can ? Palette.Faint : Palette.Dim;
            _grip.Tip = EssentialTip.For(_grip.Tip, about);
        }

        /// <inheritdoc />
        public DragHandle DragHandle => _grip;

        /// <inheritdoc />
        public bool IsDragging { get; private set; }

        /// <inheritdoc />
        bool IDragged.IsDragging
        {
            set
            {
                IsDragging = value;
                RemarkLook.Ground(this, NoticeLevel.Info, value ? Palette.SlotFill : Palette.None);
            }
        }

        /// <summary>How many rows stand under it, which go with it when it is carried.</summary>
        public int DraggedWithCount { get; set; }

    }
}
