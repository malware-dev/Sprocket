namespace Sprocket.Host.SpaceEngineers.Framework.Model
{
    /// <summary>Something that may be in a group of its kind, whose members run one at a time: a sequence.</summary>
    public interface IGrouped
    {
        /// <summary>The name of the group it is in, or empty for none.</summary>
        string Group { get; set; }
    }
}
