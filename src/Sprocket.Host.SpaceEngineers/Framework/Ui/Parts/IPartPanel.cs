namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>A panel hung from a part of a sentence, which the editor puts away or has store its work as its pages go.</summary>
    public interface IPartPanel
    {
        /// <summary>How many pages were open when it was asked, so pages opened from it are put away before it.</summary>
        int Depth { get; }

        /// <summary>Puts the panel away and answers with what it says, or that it was put away where <paramref name="cancelled" />.</summary>
        void Finish(bool cancelled);

        /// <summary>Puts the panel away and answers with what it says as it stands; the editor is about to go.</summary>
        void StoreUnfinished();
    }
}
