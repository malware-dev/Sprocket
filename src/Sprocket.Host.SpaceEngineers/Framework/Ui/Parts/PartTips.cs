using Sprocket.Host.SpaceEngineers.Framework.Game.Grids;
using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using System.Collections.Generic;
using System.Text;
using Lumel.Text;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>The tooltips of the parts of a sentence: what a part holds, which its chip shortens, above what pressing it does.</summary>
    public static class PartTips
    {
        /// <summary>
        /// The tooltip of <paramref name="part" />: what it holds where its chip shortens it, a part holding blocks said as
        /// <paramref name="held" />; and <paramref name="press" />, what pressing it does or why it cannot be pressed, or nothing
        /// for null.
        /// </summary>
        public static string Of(Texts texts, GridWorld world, SentenceSlot part, string held, string press)
        {
            var blocks = part as EntitiesSlot;
            if (blocks != null)
                return Blocks(texts, world, blocks, held, press);

            var duration = part as DurationSlot;
            return duration != null ? Duration(texts, duration, press) : press;
        }

        /// <summary>
        /// The tooltip of <paramref name="part" />. Holding blocks, it says the slots they come from, then <paramref name="held" />
        /// over each block on a line of its own as <paramref name="world" /> calls it, with why it cannot be pressed last where it
        /// cannot; naming slots the installation shown leaves empty, it says the slots and that they are empty, then
        /// <paramref name="press" />, what pressing it does or why it cannot be pressed; holding nothing else, it says only that.
        /// </summary>
        public static string Blocks(Texts texts, GridWorld world, EntitiesSlot part, string held, string press)
        {
            var said = new StringBuilder();
            if (part.Entities.Count == 0 && !part.SaysSlots)
            {
                Paragraph(said, press);
                return said.ToString();
            }

            if (part.Slots.Count > 0)
            {
                var slots = new string[part.Slots.Count];
                for (var i = 0; i < slots.Length; i++)
                    slots[i] = NamedText.Name("slot", MarkImages.Block, part.Slots[i]).Markdown;

                Paragraph(said, NamedText.Into(part.Slots.Count == 1 ? texts.Codex.PartFromSlot : texts.Codex.PartFromSlots,
                    NamedText.Inner("slots", string.Join(", ", slots))));
            }

            // A slot the installation shown leaves empty is still named, so the line says which slot is waiting.
            if (part.Entities.Count == 0)
            {
                Paragraph(said, texts.Codex.PartSlotEmpty);
                Paragraph(said, press);
                return said.ToString();
            }

            Paragraph(said, held);
            if (part.Screens != null)
                Screens(texts, world, part, said);
            else
            {
                var named = new List<Mention>();
                HeldBlocks.List(texts, world, part.Entities, part.RequiresAll, named);
                foreach (var block in named)
                    said.Append("- ").Append(Markdown.Escape(block.Text)).Append('\n');
            }

            if (part.Opens == null)
                Paragraph(said, press);

            return said.ToString();
        }

        /// <summary>
        /// Adds to <paramref name="said" /> each block of <paramref name="part" /> on a line of its own as <paramref name="world" />
        /// calls it, with the screen of it the part holds, and where there are more than <see cref="HeldBlocks.Most" />, a last line
        /// saying how many more.
        /// </summary>
        static void Screens(Texts texts, GridWorld world, EntitiesSlot part, StringBuilder said)
        {
            var count = part.Entities.Count;
            var named = count > HeldBlocks.Most ? HeldBlocks.Most - 1 : count;
            for (var i = 0; i < named; i++)
            {
                GridEntity entity = world.FindEntity(part.Entities[i]);
                said.Append("- ").Append(NamedText.Into(texts.Codex.PartScreenOf, NamedText.Name("block", MarkImages.Block, entity == null ? "" : entity.Name),
                    NamedText.Value("screen", part.Screens[i]))).Append('\n');
            }

            if (named < count)
            {
                var more = (count - named).ToString(System.Globalization.CultureInfo.InvariantCulture);
                said.Append("- ").Append(Markdown.Escape(Template.Fill(part.RequiresAll ? texts.SlotAndMore : texts.SlotOrMore, "count", more))).Append('\n');
            }
        }

        /// <summary>The tooltip of <paramref name="part" />: its duration in the unit it is not written in, where it says no setting, and <paramref name="press" />, what pressing it does, or nothing for null.</summary>
        public static string Duration(Texts texts, DurationSlot part, string press)
        {
            var said = new StringBuilder();
            if (part.Setting.Length == 0)
                Paragraph(said, Markdown.Escape(TimeText.Other(texts, part.Duration)));

            Paragraph(said, press);
            return said.ToString();
        }

        /// <summary>Adds <paramref name="words" /> to <paramref name="said" /> as a paragraph of its own, where there are any.</summary>
        static void Paragraph(StringBuilder said, string words)
        {
            if (string.IsNullOrEmpty(words))
                return;

            if (said.Length > 0)
                said.Append('\n');

            said.Append(words).Append('\n');
        }
    }
}
