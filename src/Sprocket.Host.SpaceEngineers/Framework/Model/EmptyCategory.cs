namespace Sprocket.Host.SpaceEngineers.Framework.Model
{
    /// <summary>A category with nothing under it, on the installation panel or the Sequences tab, standing above a slot or sequence or under them all.</summary>
    /// <remarks>Kept with the logic system in memory only: the program says a category through the slots under it.</remarks>
    public sealed class EmptyCategory
    {
        /// <summary>
        /// The category <paramref name="name" />, standing above <paramref name="above" />, or under every one where that is null,
        /// what is put in it running together as <paramref name="runs" /> says.
        /// </summary>
        public EmptyCategory(string name, ICategorized above, GroupMode runs = GroupMode.None)
        {
            Name = name;
            Above = above;
            Runs = runs;
        }

        /// <summary>What the category is called.</summary>
        public string Name { get; }

        /// <summary>What it stands above, or null where it stands under every one.</summary>
        public ICategorized Above { get; }

        /// <summary>How what is put in it runs together: the mode of the group named for the category it joins, or <see cref="GroupMode.None" /> for side by side.</summary>
        public GroupMode Runs { get; }
    }
}
