using Lumel.Text;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Look
{
    /// <summary>
    /// The span classes a name a player gave is written in, one for each kind of thing named, and the drawers rich text shows
    /// them with.
    /// </summary>
    public static class NameSpans
    {
        /// <summary>The class of a name shown with no mark.</summary>
        public const string Plain = "name";

        // Each class beside the mark it draws; a class is a mark locator without its "mark:".
        static readonly string[] Classes =
        {
            Plain, null,
            "sequence", Symbols.Sequence,
            "signal", Symbols.Signal,
            "state", Symbols.State,
            "trigger", Symbols.Trigger,
            "block", Symbols.Block,
            "screen", Symbols.Screen,
            "inventory", Symbols.Inventory,
            "blueprint", Symbols.Blueprint,
            "logic-system", Symbols.LogicSystem,
            "installation", Symbols.Installation,
            "setting", Symbols.Setting
        };

        /// <summary>The span class of a name marked by the mark locator <paramref name="mark" />, such as <c>state</c> for <c>mark:state</c>, or <see cref="Plain" /> for none.</summary>
        public static string ClassOf(string mark)
        {
            return string.IsNullOrEmpty(mark) ? Plain : mark.Substring(mark.IndexOf(':') + 1);
        }

        /// <summary>The span class of a name under <paramref name="symbol" />, one of <see cref="Symbols" />, or <see cref="Plain" /> for none or one no name is shown under.</summary>
        public static string ClassOfSymbol(string symbol)
        {
            for (var i = 3; i < Classes.Length; i += 2)
            {
                if (Classes[i] == symbol)
                    return Classes[i - 1];
            }

            return Plain;
        }

        /// <summary><paramref name="style" />, drawing every class of name with a <see cref="NameSpanRenderer" /> of its own.</summary>
        /// <remarks>Runs once for a style, when it is made; styles made from it draw names the same way.</remarks>
        public static RichTextStyle Dress(RichTextStyle style)
        {
            style.Base.ReadsSpanClasses = true;
            for (var i = 0; i < Classes.Length; i += 2)
                style.Base.Spans[Classes[i]].Renderer = new NameSpanRenderer(Classes[i + 1]);

            return style;
        }
    }
}
