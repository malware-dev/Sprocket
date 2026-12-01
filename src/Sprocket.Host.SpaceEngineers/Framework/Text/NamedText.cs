using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using System.Text;
using Lumel.Text;

namespace Sprocket.Host.SpaceEngineers.Framework.Text
{
    /// <summary>
    /// Sentences written as Markdown for the screens: their words shown as written, and each name a player gave written as a
    /// span of its kind's class, which the screens draw with the kind's mark, so a name never reads as part of the sentence.
    /// </summary>
    /// <remarks>Built when a screen is arranged, never on a tick.</remarks>
    public static class NamedText
    {
        /// <summary>
        /// <paramref name="template" /> as Markdown, its words shown as written and each of its places filled with the part
        /// of <paramref name="parts" /> named for it, all in one pass, so nothing filled in is filled again.
        /// </summary>
        public static string Fill(string template, params NamedPart[] parts)
        {
            return Build(template, parts, true);
        }

        /// <summary>
        /// <paramref name="template" />, which is Markdown already, with each of its places filled with the part of
        /// <paramref name="parts" /> named for it, all in one pass; for the codex's texts, whose own markup stays.
        /// </summary>
        public static string Into(string template, params NamedPart[] parts)
        {
            return Build(template, parts, false);
        }

        static string Build(string template, NamedPart[] parts, bool escape)
        {
            template = template ?? "";
            var said = new StringBuilder(template.Length + 16);
            var from = 0;
            while (from < template.Length)
            {
                var open = template.IndexOf('{', from);
                var close = open < 0 ? -1 : template.IndexOf('}', open + 1);
                var part = close < 0 ? -1 : Find(parts, template, open + 1, close);
                if (part < 0)
                {
                    var end = open < 0 ? template.Length : open + 1;
                    said.Append(escape ? Markdown.Escape(template.Substring(from, end - from)) : template.Substring(from, end - from));
                    from = end;
                    continue;
                }

                said.Append(escape ? Markdown.Escape(template.Substring(from, open - from)) : template.Substring(from, open - from));
                said.Append(parts[part].Markdown);
                from = close + 1;
            }

            return said.ToString();
        }

        /// <summary><paramref name="text" />, which has no places, as Markdown whose words show as written.</summary>
        public static string Words(string text)
        {
            return Markdown.Escape(text ?? "");
        }

        /// <summary>
        /// The place <paramref name="key" /> filled with the name <paramref name="name" />, as a span of the class of the mark
        /// <paramref name="mark" />, or of names with no mark where it is null; with nothing where the name is empty.
        /// </summary>
        /// <remarks><paramref name="mark" /> is a mark locator, such as <c>mark:state</c>; <see cref="NameSpans" /> names its class.</remarks>
        public static NamedPart Name(string key, string mark, string name)
        {
            if (string.IsNullOrEmpty(name))
                return new NamedPart(key, "");

            return new NamedPart(key, Span(NameSpans.ClassOf(mark), name));
        }

        /// <summary>The name <paramref name="name" /> alone, as Markdown, under <paramref name="symbol" />, one of the symbols, or under none for null.</summary>
        public static string Under(string symbol, string name)
        {
            return Span(NameSpans.ClassOfSymbol(symbol), name ?? "");
        }

        /// <summary>
        /// The template place <paramref name="key" /> as a name of the kind marked by <paramref name="mark" />, or of names with
        /// no mark where it is null, for a template whose arguments fill it.
        /// </summary>
        public static string Place(string key, string mark)
        {
            return PlaceOf(key, NameSpans.ClassOf(mark));
        }

        /// <summary><paramref name="template" /> with its place <paramref name="key" /> written as a name of the kind marked by <paramref name="mark" />.</summary>
        public static string Placed(string template, string key, string mark)
        {
            return (template ?? "").Replace("{" + key + "}", Place(key, mark));
        }

        /// <summary><paramref name="template" /> with its place <paramref name="key" /> written as a name under <paramref name="symbol" />, one of the symbols.</summary>
        public static string PlacedUnder(string template, string key, string symbol)
        {
            return (template ?? "").Replace("{" + key + "}", PlaceOf(key, NameSpans.ClassOfSymbol(symbol)));
        }

        static string PlaceOf(string key, string className)
        {
            return "[{" + key + "}]{." + className + "}";
        }

        static string Span(string className, string name)
        {
            return "[" + Markdown.Escape(name) + "]{." + className + "}";
        }

        /// <summary>The place <paramref name="key" /> filled with <paramref name="value" />, written as it is.</summary>
        public static NamedPart Value(string key, string value)
        {
            return new NamedPart(key, Markdown.Escape(value ?? ""));
        }

        /// <summary>The place <paramref name="key" /> filled with <paramref name="said" />, a sentence made here too.</summary>
        public static NamedPart Inner(string key, string said)
        {
            return new NamedPart(key, said);
        }

        /// <summary>
        /// <paramref name="said" /> as plain words, for a place that draws no Markdown: each name in quotes, everything else as
        /// it reads.
        /// </summary>
        public static string Plain(string said)
        {
            if (string.IsNullOrEmpty(said))
                return "";

            var plain = new StringBuilder(said.Length);
            foreach (var block in Markdown.Parse(said, true).Blocks)
            {
                if (plain.Length > 0)
                    plain.Append('\n');

                var named = false;
                foreach (var run in block.Runs)
                {
                    if (run is ImageRun)
                        continue;

                    // A name may come in several runs of its class; its quotes go around all of them.
                    var name = !run.IsBreak && run.Class != null;
                    if (name != named)
                        plain.Append('"');

                    named = name;
                    plain.Append(run.IsBreak ? "\n" : run.Text);
                }

                if (named)
                    plain.Append('"');
            }

            return plain.ToString();
        }

        /// <summary>Which of <paramref name="parts" /> is named by the text of <paramref name="template" /> from <paramref name="start" /> to <paramref name="end" />, or -1.</summary>
        static int Find(NamedPart[] parts, string template, int start, int end)
        {
            for (var i = 0; i < parts.Length; i++)
            {
                var key = parts[i].Key;
                if (key.Length == end - start && string.CompareOrdinal(template, start, key, 0, key.Length) == 0)
                    return i;
            }

            return -1;
        }
    }
}
