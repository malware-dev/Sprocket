using System;
using System.Collections.Generic;
using Lumel.Images;
using VRageMath;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Look
{
    /// <summary>
    /// The pictures Sprocket's screens find by locator: a kind's or a button's mark for <c>mark:&lt;name&gt;</c>, and what the
    /// catalog it is given finds for anything else.
    /// </summary>
    public sealed class MarkImages : IImageCatalog
    {
        const string Prefix = "mark:";

        /// <summary>The locator of the mark of a sequence.</summary>
        public const string Sequence = Prefix + "sequence";

        /// <summary>The locator of the mark of a signal.</summary>
        public const string Signal = Prefix + "signal";

        /// <summary>The locator of the mark of a state.</summary>
        public const string State = Prefix + "state";

        /// <summary>The locator of the mark of a block.</summary>
        public const string Block = Prefix + "block";

        /// <summary>The locator of the mark of a blueprint.</summary>
        public const string Blueprint = Prefix + "blueprint";

        /// <summary>The locator of the mark of a logic system.</summary>
        public const string LogicSystem = Prefix + "logic-system";

        /// <summary>The locator of the mark of an installation.</summary>
        public const string Installation = Prefix + "installation";

        /// <summary>The locator of the mark of a setting.</summary>
        public const string Setting = Prefix + "setting";

        /// <summary>The locator of the mark of a trigger.</summary>
        public const string Trigger = Prefix + "trigger";

        /// <summary>The color marks outside a link are drawn in: the editor's muted color, or a screen's own quiet color.</summary>
        public Color Shade { get; set; } = Palette.Muted;

        readonly IImageCatalog _rest;

        // Each mark's locator and the symbol it draws; an immutable table.
        static readonly Dictionary<string, string> Symbolled = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { Sequence, Symbols.Sequence },
            { Signal, Symbols.Signal },
            { State, Symbols.State },
            { Trigger, Symbols.Trigger },
            { Prefix + "action", Symbols.Action },
            { Prefix + "awaited", Symbols.Lasting },
            { Prefix + "value", Symbols.Value },
            { Block, Symbols.Block },
            { Prefix + "screen", Symbols.Screen },
            { Prefix + "inventory", Symbols.Inventory },
            { Blueprint, Symbols.Blueprint },
            { LogicSystem, Symbols.LogicSystem },
            { Installation, Symbols.Installation },
            { Setting, Symbols.Setting },
            { Prefix + "link", Symbols.Link },
            { Prefix + "play", Symbols.Play },
            { Prefix + "stop", Symbols.Stop },
            { Prefix + "pause", Symbols.Pause },
            { Prefix + "delete", Symbols.Delete },
            { Prefix + "duplicate", Symbols.Duplicate },
            { Prefix + "advanced", Symbols.AdvancedOptions },
            { Prefix + "rename", Symbols.Pencil },
            { Prefix + "undo", Symbols.Undo },
            { Prefix + "redo", Symbols.Redo },
        };

        readonly Dictionary<string, IImageSource> _marks = new Dictionary<string, IImageSource>(StringComparer.Ordinal);

        /// <summary>The marks, with <paramref name="rest" /> finding every locator that names none.</summary>
        public MarkImages(IImageCatalog rest)
        {
            _rest = rest;
            foreach (var pair in Symbolled)
                _marks.Add(pair.Key, new MarkImage(pair.Value, this));
        }

        /// <summary>The symbol the mark <paramref name="locator" /> draws, or null where it names no mark.</summary>
        public static string SymbolOf(string locator)
        {
            string symbol;
            return locator != null && Symbolled.TryGetValue(locator, out symbol) ? symbol : null;
        }

        /// <inheritdoc />
        public IImageSource Find(string locator)
        {
            if (string.IsNullOrEmpty(locator))
                return null;

            if (!locator.StartsWith(Prefix, StringComparison.Ordinal))
                return _rest?.Find(locator);

            IImageSource mark;
            return _marks.TryGetValue(locator, out mark) ? mark : null;
        }
    }
}
