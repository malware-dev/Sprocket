namespace Sprocket.Host.SpaceEngineers.Features.Callouts
{
    /// <summary>A place on a screen a callout can hang from.</summary>
    public enum CalloutPlace
    {
        /// <summary>The Share mark in the editor's header, on a page with something to share.</summary>
        HeaderShare,

        /// <summary>The Share mark on a logic system's row on the home page.</summary>
        HomeShare,

        /// <summary>The Share mark on the details of the blueprint chosen in the library.</summary>
        LibraryShare,

        /// <summary>The Import mark beside the library's search.</summary>
        LibraryImport,

        /// <summary>The plus that adds a slot, in a logic system's installation panel.</summary>
        SlotAdd,

        /// <summary>The close mark in the editor's header, which Shift+Escape stands in for from any page.</summary>
        HeaderClose,

        /// <summary>The plus that adds a state, in a logic system's States tab.</summary>
        StateAdd,

        /// <summary>The Expression… entry of any open menu a source or a value is chosen in.</summary>
        ExpressionEntry,

        /// <summary>The mark beside a value that chooses where the value comes from, in any open panel.</summary>
        ValueSource,

        /// <summary>The name of the first category on a logic system's Sequences tab, which opens the panel that says how its sequences run.</summary>
        CategoryName,

        /// <summary>The plus that adds a category, on a logic system's Sequences tab.</summary>
        CategoryAdd
    }
}
