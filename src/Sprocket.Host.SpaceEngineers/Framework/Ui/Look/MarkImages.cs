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
        readonly Dictionary<string, IImageSource> _marks = new Dictionary<string, IImageSource>(StringComparer.Ordinal);

        /// <summary>The marks, with <paramref name="rest" /> finding every locator that names none.</summary>
        public MarkImages(IImageCatalog rest)
        {
            _rest = rest;
            Add(Sequence, Symbols.Sequence);
            Add(Signal, Symbols.Signal);
            Add(State, Symbols.State);
            Add(Trigger, Symbols.Trigger);
            Add(Prefix + "action", Symbols.Action);
            Add(Prefix + "awaited", Symbols.Lasting);
            Add(Prefix + "value", Symbols.Value);
            Add(Block, Symbols.Block);
            Add(Prefix + "screen", Symbols.Screen);
            Add(Prefix + "inventory", Symbols.Inventory);
            Add(Blueprint, Symbols.Blueprint);
            Add(LogicSystem, Symbols.LogicSystem);
            Add(Installation, Symbols.Installation);
            Add(Setting, Symbols.Setting);
            Add(Prefix + "link", Symbols.Link);
            Add(Prefix + "play", Symbols.Play);
            Add(Prefix + "stop", Symbols.Stop);
            Add(Prefix + "pause", Symbols.Pause);
            Add(Prefix + "delete", Symbols.Delete);
            Add(Prefix + "duplicate", Symbols.Duplicate);
            Add(Prefix + "rename", Symbols.Pencil);
            Add(Prefix + "undo", Symbols.Undo);
            Add(Prefix + "redo", Symbols.Redo);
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

        void Add(string locator, string symbol)
        {
            _marks.Add(locator, new MarkImage(symbol, this));
        }
    }
}
