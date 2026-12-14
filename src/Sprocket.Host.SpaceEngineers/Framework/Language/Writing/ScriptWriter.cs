using Sprocket.Host.SpaceEngineers.Framework.Game.Blocks;
using Sprocket.Host.SpaceEngineers.Framework.Language.Format;
using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Sprocket.Host.SpaceEngineers.Framework.Language.Writing
{
    /// <summary>
    /// Writes script text: statements, blocks, lists and annotations.
    /// </summary>
    /// <remarks>
    /// A name spelled like a reserved keyword is quoted wherever it stands, and one spelled like a contextual keyword only
    /// where its construct reads that keyword.
    /// </remarks>
    public sealed class ScriptWriter
    {
        const string Indent = "    ";

        // The contextual keywords each place reads, which a name standing there and spelled like one is quoted against;
        // immutable tables, read by every write.
        static readonly Keyword[] Testing = { Keyword.Any, Keyword.All, Keyword.Sum, Keyword.Average, Keyword.Min, Keyword.Max, Keyword.Missing };
        static readonly Keyword[] Parts = { Keyword.Missing };
        static readonly Keyword[] Expecting = { Keyword.Signal };

        readonly StringBuilder _text = new StringBuilder();
        int _depth;

        int _lists;

        bool _first;
        bool _fresh = true;

        bool _arguments;

        bool _firstArgument;

        int _argumentLists;

        /// <summary>
        /// A blank line, unless one would be the first thing inside a block or in the file.
        /// </summary>
        public void Blank()
        {
            if (!_fresh)
                _text.Append('\n');
        }

        /// <summary>
        /// Text somebody typed, above the statement it belongs to. Nothing when it is empty.
        /// </summary>
        /// <remarks>Persisted: one hash line per line, a bare hash for an empty one; empty first and last lines are dropped.</remarks>
        public void Note(string annotation)
        {
            if (string.IsNullOrEmpty(annotation))
                return;

            var from = 0;
            var end = annotation.Length;

            while (from < end && (annotation[from] == '\n' || annotation[from] == '\r'))
                from++;

            while (end > from && (annotation[end - 1] == '\n' || annotation[end - 1] == '\r'))
                end--;

            while (from <= end)
            {
                var to = annotation.IndexOf('\n', from);
                if (to < 0 || to > end)
                    to = end;

                // A carriage return left by splitting on newlines alone is never written, since it would not read back.
                var stop = to > from && annotation[to - 1] == '\r' ? to - 1 : to;

                Pad();
                _text.Append('#');
                if (stop > from)
                    _text.Append(' ').Append(annotation, from, stop - from);

                _text.Append('\n');
                from = to + 1;
            }

            _fresh = false;
        }

        /// <summary>An attribute line above the statement to come, <c>#@ name: value</c>, its value already written as <paramref name="written" />.</summary>
        public void Attribute(string name, string written)
        {
            Pad();
            _text.Append("#@ ");
            Write(name);
            _text.Append(": ").Append(written).Append('\n');
            _fresh = false;
        }

        /// <summary>An attribute line holding <paramref name="text" />, quoted as text always is.</summary>
        public void AttributeText(string name, string text)
        {
            var value = new StringBuilder();
            Quote(value, text, '"');
            Attribute(name, value.ToString());
        }

        /// <summary>Every attribute of <paramref name="unused" />, written back as they were, or nothing where it is null.</summary>
        public void Attributes(UnusedAttributes unused)
        {
            if (unused == null)
                return;

            for (var i = 0; i < unused.Count; i++)
                Attribute(unused.Name(i), unused.Written(i));
        }

        /// <summary>Starts a statement with one of the format's own words.</summary>
        public ScriptWriter Start(Keyword keyword)
        {
            return Start(keyword, false);
        }

        /// <summary>Starts a statement with <paramref name="keyword" />, after <c>//</c> where <paramref name="off" /> says it is switched off.</summary>
        public ScriptWriter Start(Keyword keyword, bool off)
        {
            Pad();
            if (off)
                _text.Append("// ");

            _text.Append(Keywords.Name(keyword));
            _fresh = false;
            return this;
        }

        /// <summary>Starts a statement with <paramref name="word" />, a word the format reads only where it stands, after <c>//</c> where <paramref name="off" /> says it is switched off.</summary>
        public ScriptWriter Start(string word, bool off)
        {
            Pad();
            if (off)
                _text.Append("// ");

            _text.Append(word);
            _fresh = false;
            return this;
        }

        /// <summary>
        /// Starts a statement whose first word is an id rather than a keyword.
        /// </summary>
        public ScriptWriter Head(string id)
        {
            Pad();
            Write(id);
            _fresh = false;
            return this;
        }

        /// <summary>An id: bare where it can be, quoted where it cannot.</summary>
        public ScriptWriter Word(string id)
        {
            Space();
            Write(id);
            return this;
        }

        /// <summary>A name where a test starts: quoted also where it is spelled like <c>any</c>, <c>all</c>, <c>sum</c> or <c>average</c>, which a test of blocks starts with, or <c>missing</c>.</summary>
        public ScriptWriter Tested(string id)
        {
            return Among(id, Testing);
        }

        /// <summary>A name where a value, a state or a sequence stands: quoted also where it is spelled <c>missing</c>, which a part not given yet is written as there.</summary>
        public ScriptWriter Part(string id)
        {
            return Among(id, Parts);
        }

        /// <summary>A name after <c>expects</c>: quoted also where it is spelled <c>signal</c>, which a slot answered by a signal expects.</summary>
        public ScriptWriter Expected(string id)
        {
            return Among(id, Expecting);
        }

        /// <summary>A namespace where a test starts, <c>gearbox.lifts</c>, each part spelled on its own, and one of one part as <see cref="Tested" /> spells it.</summary>
        public ScriptWriter Namespace(string space)
        {
            if (space.IndexOf('.') < 0)
                return Tested(space);

            Space();
            var dot = space.LastIndexOf('.');
            SpellHost(_text, space.Substring(0, dot), space.Substring(dot + 1));
            return this;
        }

        /// <summary>A name where its construct also reads one of <paramref name="standing" />: quoted where it is spelled like one, or cannot be bare.</summary>
        ScriptWriter Among(string id, Keyword[] standing)
        {
            Space();
            if (Array.IndexOf(standing, Keywords.Find(id)) >= 0)
                Quote(_text, id, '\'');
            else
                Write(id);

            return this;
        }

        /// <summary>
        /// One of the format's own words, written bare.
        /// </summary>
        public ScriptWriter Says(Keyword keyword)
        {
            Space();
            _text.Append(Keywords.Name(keyword));
            return this;
        }

        /// <summary>Text, always quoted, because it is whatever somebody typed.</summary>
        public ScriptWriter Text(string value)
        {
            Space();
            Quote(_text, value, '"');
            return this;
        }

        /// <summary>An expression already written as <paramref name="written" />, standing as one value.</summary>
        public ScriptWriter Expression(string written)
        {
            Space();
            _text.Append(written);
            return this;
        }

        /// <summary>A thing of the type <paramref name="type" /> on some blocks, by number from 1: <c>sprocket.get_screen(1) on [ board ]</c>.</summary>
        /// <remarks>Written as one value, so it can stand as one item of a list.</remarks>
        public ScriptWriter Facet(HostType type, IList<string> blocks, int number)
        {
            Space();
            var dot = type.Id.IndexOf('.');
            Spell(_text, type.Id.Substring(0, dot), type.Function);
            _text.Append('(').Append(number.ToString(CultureInfo.InvariantCulture)).Append(") on [");
            for (var i = 0; i < blocks.Count; i++)
            {
                _text.Append(i == 0 ? " " : ", ");
                Write(blocks[i]);
            }

            _text.Append(" ]");
            return this;
        }

        /// <summary>A signal sent from a toolbar slot on some blocks: <c>sprocket.toolbar(1, 1, 4) on [ panel1 ]</c>.</summary>
        /// <remarks>Written as one value, so it can stand as one item of a list.</remarks>
        public ScriptWriter Signal(IList<string> blocks, ToolbarSlot at)
        {
            Space();
            Spell(_text, BlockKinds.Own, ScriptFormat.Toolbar);
            _text.Append('(')
                .Append(at.Toolbar.ToString(CultureInfo.InvariantCulture)).Append(", ")
                .Append(at.Page.ToString(CultureInfo.InvariantCulture)).Append(", ")
                .Append(at.Slot.ToString(CultureInfo.InvariantCulture)).Append(") on [");

            for (var i = 0; i < blocks.Count; i++)
            {
                _text.Append(i == 0 ? " " : ", ");
                Write(blocks[i]);
            }

            _text.Append(" ]");
            return this;
        }

        /// <summary>Opens a member's arguments, against the name just written.</summary>
        public ScriptWriter Open()
        {
            _text.Append('(');
            _argumentLists = _lists;
            _arguments = true;
            _firstArgument = true;
            return this;
        }

        /// <summary>Closes a member's arguments.</summary>
        public ScriptWriter Close()
        {
            _text.Append(')');
            _arguments = false;
            return this;
        }

        /// <summary>A name in its parts, <c>MalTek.Airlock</c>, or the name alone when it has no namespace.</summary>
        public ScriptWriter Qualified(string space, string name)
        {
            Space();
            Spell(_text, space, name);
            return this;
        }

        /// <summary>A thing with its kind, <c>side(inside)</c>, the kind in <paramref name="space" /> where it is not empty: <c>sprocket.door_status(closed)</c>.</summary>
        public ScriptWriter Kinded(string space, string kind, string thing)
        {
            Space();
            Kind(_text, space, kind, thing);
            return this;
        }

        /// <summary>A choice with its type, and the type with its kind: <c>type(side)(inside)</c>.</summary>
        public ScriptWriter Typed(string type, string choice)
        {
            Space();
            Kind(_text, "", Keywords.Name(Keyword.Type), type);
            _text.Append('(');
            Spell(_text, choice);
            _text.Append(')');
            return this;
        }

        /// <summary>How a thing with its kind, <c>state(where)</c>, is spelled, exactly as the writer spells it.</summary>
        public static string KindSpelling(string kind, string thing)
        {
            var spelt = new StringBuilder();
            // A host's type is spelled with its namespace: sprocket.door_status(closed).
            var dot = AutomationSystem.IsHostType(kind) ? kind.LastIndexOf('.') : -1;
            Kind(spelt, dot < 0 ? "" : kind.Substring(0, dot), dot < 0 ? kind : kind.Substring(dot + 1), thing);
            return spelt.ToString();
        }

        /// <summary>An integer.</summary>
        public ScriptWriter Integer(long value)
        {
            Space();
            _text.Append(value.ToString(CultureInfo.InvariantCulture));
            return this;
        }

        /// <summary>A length of time, written with its unit against it: <c>600t</c>.</summary>
        public ScriptWriter Ticks(long ticks)
        {
            Space();
            _text.Append(ticks.ToString(CultureInfo.InvariantCulture));
            _text.Append('t');
            return this;
        }

        /// <summary>A number of seconds, written as a real reads back, with its unit: <c>1.5s</c>.</summary>
        public ScriptWriter Seconds(double seconds)
        {
            Space();
            _text.Append(seconds.ToString("R", CultureInfo.InvariantCulture));
            _text.Append('s');
            return this;
        }

        /// <summary>
        /// A real, written so it reads back as the same double.
        /// </summary>
        public ScriptWriter Real(double value)
        {
            Space();
            _text.Append(value.ToString("R", CultureInfo.InvariantCulture));
            return this;
        }

        /// <summary>A real written so it reads back as a real alone, where nothing says its type: a whole number gains <c>.0</c>, <c>0.0</c> for nought.</summary>
        public ScriptWriter RealAlone(double value)
        {
            Space();
            var written = value.ToString("R", CultureInfo.InvariantCulture);
            _text.Append(written);
            if (written.IndexOfAny(new[] { '.', 'E', 'e', 'N', 'I' }) < 0)
                _text.Append(".0");

            return this;
        }

        /// <summary>A color, written <c>#RRGGBBAA</c>.</summary>
        public ScriptWriter Color(byte r, byte g, byte b, byte a)
        {
            Space();
            _text.Append('#');
            Hex(r);
            Hex(g);
            Hex(b);
            Hex(a);
            return this;
        }

        /// <summary>Opens a list, whose items are separated by commas.</summary>
        public ScriptWriter OpenList()
        {
            Space();
            _text.Append('[');
            _lists++;
            _first = true;
            return this;
        }

        /// <summary>Closes the list opened last.</summary>
        public ScriptWriter CloseList()
        {
            if (_lists > 0)
                _lists--;

            _text.Append(_first ? "]" : " ]");

            // The list just closed is an item of whatever list is still open, so what follows it is
            // the next item there.
            _first = false;
            return this;
        }

        /// <summary>Three integers in brackets: <c>(3 0 -2)</c>.</summary>
        public ScriptWriter Vector(int x, int y, int z)
        {
            Space();
            _text.Append('(')
                .Append(x.ToString(CultureInfo.InvariantCulture)).Append(' ')
                .Append(y.ToString(CultureInfo.InvariantCulture)).Append(' ')
                .Append(z.ToString(CultureInfo.InvariantCulture)).Append(')');
            return this;
        }

        /// <summary>Ends a statement.</summary>
        public void End()
        {
            _text.Append('\n');
        }

        /// <summary>Ends a statement and opens its block.</summary>
        public void Body()
        {
            _text.Append(" {\n");
            _depth++;
            _fresh = true;
        }

        /// <summary>Ends a statement and opens its block on a line of its own, as a system's header is written.</summary>
        public void BodyBelow()
        {
            _text.Append('\n');
            Pad();
            _text.Append("{\n");
            _depth++;
            _fresh = true;
        }

        /// <summary>Goes on with the statement on a line of its own, starting with <paramref name="keyword" />, as a system's header clauses are written.</summary>
        public ScriptWriter Line(Keyword keyword)
        {
            _text.Append('\n');
            Pad();
            _text.Append(Keywords.Name(keyword));
            return this;
        }

        /// <summary>Closes a block.</summary>
        public void Shut()
        {
            if (_depth > 0)
                _depth--;

            Pad();
            _text.Append("}\n");
            _fresh = false;
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return _text.ToString();
        }

        void Pad()
        {
            for (var i = 0; i < _depth; i++)
                _text.Append(Indent);
        }

        void Space()
        {
            if (_arguments && _lists == _argumentLists)
            {
                if (!_firstArgument)
                    _text.Append(", ");

                _firstArgument = false;
                return;
            }

            if (_lists == 0)
            {
                _text.Append(' ');
                return;
            }

            _text.Append(_first ? " " : ", ");
            _first = false;
        }

        /// <summary>How a name in parts is spelled, exactly as the writer spells it.</summary>
        public static string Spelling(string space, string name)
        {
            var spelt = new StringBuilder();
            Spell(spelt, space, name);
            return spelt.ToString();
        }

        void Write(string id)
        {
            Spell(_text, id);
        }

        static void Spell(StringBuilder into, string space, string name)
        {
            if (string.IsNullOrEmpty(space))
            {
                Spell(into, name);
                return;
            }

            Spell(into, space);

            into.Append('.');
            Spell(into, name);
        }

        /// <summary>A name in one of the host's namespaces, whose parts are joined by dots in <paramref name="space" />, each part spelled on its own.</summary>
        static void SpellHost(StringBuilder into, string space, string name)
        {
            if (!string.IsNullOrEmpty(space))
            {
                foreach (var part in space.Split('.'))
                {
                    Spell(into, part);
                    into.Append('.');
                }
            }

            Spell(into, name);
        }

        /// <summary>How a name in one of the host's namespaces is spelled, <c>malforge.hover_repulsors.lift</c>, exactly as the writer spells it.</summary>
        public static string HostSpelling(string space, string name)
        {
            var spelt = new StringBuilder();
            SpellHost(spelt, space, name);
            return spelt.ToString();
        }

        /// <summary>A name in one of the host's namespaces, <c>malforge.hover_repulsors.lift</c>, or the name alone where it has none.</summary>
        public ScriptWriter HostQualified(string space, string name)
        {
            Space();
            SpellHost(_text, space, name);
            return this;
        }

        /// <summary>
        /// Writes <paramref name="thing" /> with its kind, a keyword such as <c>type</c> written bare as the kind it is, and a
        /// kind spelled like a built-in function quoted, as a bare one would read as the function.
        /// </summary>
        static void Kind(StringBuilder into, string space, string kind, string thing)
        {
            FunctionKind function;
            if (string.IsNullOrEmpty(space) && Kinds.IsKeyword(Keywords.Find(kind)))
                into.Append(kind);
            else if (string.IsNullOrEmpty(space) && Function.Named(kind, out function))
                Quote(into, kind, '\'');
            else
                SpellHost(into, space, kind);

            into.Append('(');
            Spell(into, thing);
            into.Append(')');
        }

        static void Spell(StringBuilder into, string id)
        {
            if (Keywords.Bare(id))
                into.Append(id);
            else
                Quote(into, id, '\'');
        }

        /// <summary>
        /// Something in quotes, escaping only its own quote, by doubling it.
        /// </summary>
        /// <remarks>Persisted: a line break is written as <c>&amp;br;</c> in text and as a space in a name.</remarks>
        static void Quote(StringBuilder into, string value, char quote)
        {
            into.Append(quote);
            if (!string.IsNullOrEmpty(value))
            {
                for (var i = 0; i < value.Length; i++)
                {
                    var c = value[i];
                    if (quote == '"')
                    {
                        if (c == quote)
                            into.Append(quote);

                        TextEntities.Write(into, value, i);
                        continue;
                    }

                    if (c == '\n' || c == '\r')
                    {
                        into.Append(' ');
                        continue;
                    }

                    if (c == quote)
                        into.Append(quote);

                    into.Append(c);
                }
            }

            into.Append(quote);
        }

        void Hex(byte value)
        {
            _text.Append(Digit(value >> 4)).Append(Digit(value & 0xF));
        }

        static char Digit(int value)
        {
            return (char)(value < 10 ? '0' + value : 'A' + (value - 10));
        }
    }
}
