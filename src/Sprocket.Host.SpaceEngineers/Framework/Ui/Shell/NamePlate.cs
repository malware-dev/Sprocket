using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Lumel.Layout;
using Lumel.Text;
using Lumel.Styling;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Shell
{
    /// <summary>A name that can be given in place: its words with a pencil, which a press turns into a box holding the name.</summary>
    /// <remarks>The editor's chrome runs the renaming itself (<see cref="SprocketEditor.Rename" />), alike for a heading and a row.</remarks>
    public partial class NamePlate : HStack, IRenamedInPlace
    {
        /// <summary>How long a name in a row may be: the most the game's own text boxes in the terminal take.</summary>
        public const int NameLongest = 512;

        readonly bool _title;
        readonly InPlaceRename _rename;
        bool _emphasized;

        /// <summary>A plate in a heading's size where <paramref name="title" />, and in a row's otherwise.</summary>
        public NamePlate(bool title)
        {
            _title = title;
            CreateView();
            _rename = new InPlaceRename(this, _name, _box, _pen);
            _rename.SizePen(_title ? TextSizes.Title : TextSizes.Body);
        }

        /// <summary>The words the plate shows while the name is not being typed.</summary>
        public string Text
        {
            get { return _name.Text; }
            set
            {
                _name.Text = value;
                AutomationId = value;
            }
        }

        /// <summary>The style the words are shown in where they are a heading's rather than a name's.</summary>
        public IStyle<Label> Words
        {
            set { _name.Style = value; }
        }

        /// <summary>The style of the box the words are renamed in, where they are a heading's rather than a name's.</summary>
        public IStyle<TextBox> WordsBox
        {
            set { _box.Style = value; }
        }

        /// <summary>Whether the words are in italics, for names shown that are not the plate's own.</summary>
        public bool Emphasized
        {
            get { return _emphasized; }
            set
            {
                if (_emphasized == value)
                    return;

                _emphasized = value;
                _name.Set(LookStates.Emphasized, value);
            }
        }

        /// <summary>Whether the name can be given here, which shows the pencil.</summary>
        public bool CanRename
        {
            get { return _rename.CanRename; }
            set { _rename.CanRename = value; }
        }

        /// <summary>What the plate is and what pressing it does, said where the pointer rests on it while the name is not being typed, in markdown-lite; null for nothing.</summary>
        public string About
        {
            get { return _rename.About; }
            set { _rename.About = value; }
        }

        /// <inheritdoc />
        public TextBox Box => _rename.Box;

        /// <inheritdoc />
        public bool IsRenaming => _rename.IsRenaming;

        /// <inheritdoc />
        public void Begin(string name)
        {
            _rename.Begin(name);
        }

        /// <inheritdoc />
        public void End()
        {
            _rename.End();
        }

        /// <inheritdoc />
        public void Refuse(string why)
        {
            _rename.Refuse(why);
        }
    }
}
