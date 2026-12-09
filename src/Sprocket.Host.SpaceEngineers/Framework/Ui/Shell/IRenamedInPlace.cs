using Lumel.Text;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Shell
{
    /// <summary>A name that can be given in place: an element whose words a box takes the place of while the name is typed.</summary>
    /// <remarks>The editor's chrome runs the renaming itself (<see cref="SprocketEditor.Rename" />), alike for every element that offers it.</remarks>
    public interface IRenamedInPlace
    {
        /// <summary>The box the name is typed in, while it is being given.</summary>
        TextBox Box { get; }

        /// <summary>Whether the name is being typed.</summary>
        bool IsRenaming { get; }

        /// <summary>Puts <paramref name="name" /> in the box, all of it selected, in place of the words and the pencil's light.</summary>
        void Begin(string name);

        /// <summary>Shows the words again in place of the box.</summary>
        void End();

        /// <summary>Marks the box as holding a name that cannot be given, saying <paramref name="why" /> on the box and the element, or clears the mark for null.</summary>
        void Refuse(string why);
    }
}
