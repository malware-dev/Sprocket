using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using System;
using System.Collections.Generic;
using VRageMath;
using Lumel.Input;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>
    /// What an action was given: its options, or the new value a step sets.
    /// </summary>
    public sealed class ArgumentsSlot : SentenceSlot
    {
        readonly List<Literal> _arguments = new List<Literal>();
        readonly List<Field> _fields = new List<Field>();
        readonly List<string> _filled = new List<string>();
        readonly ArgumentRole _holds;
        Expression _condition;
        IList<Mention> _pieces;

        /// <summary>
        /// The arguments <paramref name="arguments" />, asked for by <paramref name="fields" />, pressed to <paramref name="opens" />,
        /// which are <paramref name="holds" /> to what holds them; the first said for several blocks together where
        /// <paramref name="plural" /> says so: "are open".
        /// </summary>
        public ArgumentsSlot(IList<Literal> arguments, IList<Field> fields, ICommand opens, ArgumentRole holds = ArgumentRole.Options,
            bool plural = false) : base(opens)
        {
            _holds = holds;

            for (var i = 0; i < arguments.Count; i++)
                _arguments.Add(arguments[i]);

            for (var i = 0; i < fields.Count; i++)
                _fields.Add(fields[i]);

            // The question that fills a step words its fields here too, so both say the same.
            ColorChannels.Shown(_arguments, _fields, _filled);
            for (var i = 0; i < _filled.Count && i < _fields.Count; i++)
            {
                // A field that opens on a word for "nothing given" shows that word here too, and a sentence says its own.
                if (_fields[i].SaidEmpty != null && (_filled[i].Length == 0 || _filled[i] == _fields[i].Default))
                    _filled[i] = _fields[i].SaidEmpty;
            }

            if (plural && _filled.Count > 0)
                _filled[0] = SentenceText.Plural(_filled[0]);

            Color shade;
            byte alpha;
            if (_fields.Count == 1 && _fields[0].Edits == FieldEditor.Color
                && ColorChannels.TryRead(_filled[0], out shade, out alpha))
            {
                _sample = shade;
            }
        }

        /// <summary>What the arguments are to what holds them.</summary>
        public ArgumentRole Holds => _holds;

        /// <inheritdoc />
        public override bool Says(ArgumentRole role) => role == _holds;

        /// <inheritdoc />
        public override IList<Mention> Pieces => _pieces;

        /// <summary>
        /// Has each field given an expression show it in the words <paramref name="shows" /> gives it, rather than the script's,
        /// and where it holds an expression, or a setting among other values, say the whole part in pieces, each expression in
        /// those <paramref name="pieces" /> gives it and each setting by its name under the setting mark.
        /// </summary>
        public void ShowExpressions(Func<Expression, string> shows, Func<Expression, IList<Mention>> pieces)
        {
            ShowExpressions(shows);
            if (_condition != null)
            {
                _pieces = pieces(_condition);
                return;
            }

            _pieces = Literal.HoldsExpression(_arguments) || _fields.Count > 1 && HoldsSetting() ? SentenceText.Given(this, at => Expressed(at, pieces)) : null;
        }

        // Whether a setting gives any of the values.
        bool HoldsSetting()
        {
            foreach (var argument in _arguments)
            {
                if (argument.IsSetting)
                    return true;
            }

            return false;
        }

        // The pieces the field at field is said in where an expression or a setting gives it: the expression's pieces, or the
        // setting's name under its mark; null where that field gives a value of its own.
        IList<Mention> Expressed(int field, Func<Expression, IList<Mention>> pieces)
        {
            var at = 0;
            for (var i = 0; i < field; i++)
                at += _fields[i].Covers;

            if (at >= _arguments.Count)
                return null;

            if (_arguments[at].IsSetting)
                return new[] { Mention.Name(_arguments[at].Text, Symbols.Setting) };

            return _arguments[at].IsExpression ? pieces(_arguments[at].Tree) : null;
        }

        /// <summary>Has each field given an expression show it in the words <paramref name="shows" /> gives it, rather than the script's.</summary>
        public void ShowExpressions(Func<Expression, string> shows)
        {
            var at = 0;
            for (var i = 0; i < _fields.Count && i < _filled.Count; i++)
            {
                if (at < _arguments.Count && _arguments[at].IsExpression)
                    _filled[i] = _fields[i].Wording(shows(_arguments[at].Tree));

                at += _fields[i].Covers;
            }
        }

        readonly Color? _sample;

        /// <summary>
        /// Puts into <paramref name="ahead" /> the values a sentence says ahead of the blocks, in the order said, with their
        /// fields, and into <paramref name="after" /> the rest, in the order given.
        /// </summary>
        /// <remarks>Where nothing is said ahead, <paramref name="after" /> holds everything as it was given.</remarks>
        public static void Split(IList<Literal> arguments, IList<Field> fields, List<Literal> ahead, List<Field> aheadFields,
            List<Literal> after, List<Field> afterFields)
        {
            var places = 0;
            for (var f = 0; f < fields.Count; f++)
                places = fields[f].SaidAhead > places ? fields[f].SaidAhead : places;

            for (var place = 1; place <= places; place++)
            {
                for (var f = 0; f < fields.Count; f++)
                {
                    if (fields[f].SaidAhead != place)
                        continue;

                    ahead.Add(f < arguments.Count ? arguments[f] : Literal.Of(""));
                    aheadFields.Add(WithUnit(fields[f], arguments, fields, f));
                }
            }

            if (places == 0)
            {
                after.AddRange(arguments);
                afterFields.AddRange(fields);
                return;
            }

            for (var f = 0; f < fields.Count; f++)
            {
                if (fields[f].SaidAhead != 0)
                    continue;

                after.Add(f < arguments.Count ? arguments[f] : Literal.Of(""));
                afterFields.Add(fields[f]);
            }
        }

        /// <summary><paramref name="field" />, the one at <paramref name="at" />, with the unit the answer to the field it follows gives it, where it holds a value to say it with.</summary>
        static Field WithUnit(Field field, IList<Literal> arguments, IList<Field> fields, int at)
        {
            if (field.UnitOf == null || at >= arguments.Count || arguments[at].Said.Length == 0)
                return field;

            for (var f = 0; f < fields.Count; f++)
            {
                if (fields[f].Name != field.UnitFollows)
                    continue;

                var said = f < arguments.Count ? arguments[f].Said : "";
                field.Unit = field.UnitOf(said, false);
                field.UnitOfOne = field.UnitOf(said, true);
            }

            return field;
        }

        /// <summary>
        /// Lays out on <paramref name="line" /> what a step gives its action around <paramref name="blocks" />, which
        /// <paramref name="join" /> joins to what comes before them; each part opens with <paramref name="opens" />, its link with
        /// what <paramref name="sources" /> gives for its field, and an option naming slots stands as a part of its own, joined by
        /// its own word, as <paramref name="named" /> makes it. A part is pressed to what <paramref name="opensFor" /> gives for its
        /// field and values instead, where it gives a press.
        /// </summary>
        public static void Lay(IList<SentenceSlot> line, EntitiesSlot blocks, string join, IList<Literal> arguments, IList<Field> fields,
            ICommand opens, ArgumentRole holds, Func<IList<string>, EntitiesSlot> named, Func<Field, ICommand> sources,
            Func<Field, IList<Literal>, ICommand> opensFor = null)
        {
            var ahead = new List<Literal>();
            var aheadFields = new List<Field>();
            var after = new List<Literal>();
            var afterFields = new List<Field>();
            Split(arguments, fields, ahead, aheadFields, after, afterFields);

            if (aheadFields.Count > 0)
                Each(line, ahead, aheadFields, opens, holds, sources, opensFor);

            blocks.Joined = join;
            line.Add(blocks);

            for (var f = afterFields.Count - 1; f >= 0; f--)
            {
                if (!afterFields[f].TakesSlots)
                    continue;

                var slots = named(f < after.Count && after[f].Kind == ValueKind.Slots ? after[f].Names : new string[0]);
                slots.IsOption = true;
                slots.Joined = afterFields[f].Lead;
                line.Add(slots);
                if (f < after.Count)
                    after.RemoveAt(f);

                afterFields.RemoveAt(f);
            }

            if (afterFields.Count > 0)
                Each(line, after, afterFields, opens, holds, sources, opensFor);
        }

        /// <summary>Whether a value <paramref name="field" /> asks for can come from elsewhere, as the panel giving it offers.</summary>
        public static bool TakesSource(Field field) => SettingTypes.Of(field) != null;

        /// <summary>
        /// Puts on <paramref name="line" /> a part of its own for each of <paramref name="arguments" />, asked for by
        /// <paramref name="fields" />, that a sentence says, in the order said, each joined by the words its field leads with,
        /// pressed to <paramref name="opens" />, <paramref name="holds" /> to what holds them, and its link pressed to what
        /// <paramref name="sources" /> gives for its field, where it gives a press; one part for the whole where none is said,
        /// unless every value is the word a sentence leaves out. A part is pressed to what <paramref name="opensFor" /> gives for
        /// its field and values instead, where it gives a press.
        /// </summary>
        public static void Each(IList<SentenceSlot> line, IList<Literal> arguments, IList<Field> fields, ICommand opens, ArgumentRole holds,
            Func<Field, ICommand> sources, Func<Field, IList<Literal>, ICommand> opensFor = null)
        {
            var whole = new ArgumentsSlot(arguments, fields, opens, holds);
            var first = line.Count;
            ArgumentsSlot last = null;
            var at = 0;
            for (var i = 0; i < fields.Count && i < whole._filled.Count; i++)
            {
                var field = fields[i];
                var filled = whole._filled[i];
                if (field.IsSaid(filled) && filled.Length > 0 && field.Quiet != filled)
                {
                    var own = new List<Literal>(field.Covers);
                    for (var a = at; a < at + field.Covers && a < arguments.Count; a++)
                        own.Add(arguments[a]);

                    // The words leading the value stand between the parts, as the words joining any part do.
                    var lead = field.Lead;
                    field.Lead = null;
                    var link = sources(field);
                    var pressed = opensFor?.Invoke(field, own) ?? opens;
                    var part = new ArgumentsSlot(own, new[] { field }, pressed, holds) { Joined = lead ?? "", Sources = link };
                    if (field.IsPart)
                        last = part;
                    else
                        line.Add(part);
                }

                at += field.Covers;
            }

            if (last != null)
                line.Add(last);

            if (line.Count == first && !whole.Quiet)
                line.Add(whole);
        }

        /// <summary>The verb of a step enabling or disabling a state, <paramref name="verb" />, pressed to <paramref name="opens" />, which opens on its new value.</summary>
        public static ArgumentsSlot Switching(string verb, ICommand opens)
        {
            var words = new[] { SentenceText.EnableWord, SentenceText.DisableWord };
            return new ArgumentsSlot(new[] { Literal.Name(verb) }, new[] { Field.Among("state", words, words) }, opens, ArgumentRole.NewValue);
        }

        /// <summary>
        /// What an if or a when tests where it is an expression, <paramref name="condition" /> as it reads, pressed to
        /// <paramref name="opens" /> where that is given; a flag, which can come from elsewhere, its link pressed to <paramref name="sources" />.
        /// </summary>
        public static ArgumentsSlot Testing(string condition, ICommand opens, Expression tree, ICommand sources)
        {
            return new ArgumentsSlot(new[] { Literal.Of(condition) }, new[] { Field.Called("") }, opens, ArgumentRole.Checked)
            {
                _condition = tree,
                Sources = sources,
                SourcesAsk = SourceQuestion.Condition
            };
        }

        /// <summary>
        /// What an abort says, <paramref name="message" />, or the setting it says, <paramref name="setting" />, by its name, and
        /// the level it shows at, <paramref name="level" />, pressed to <paramref name="opens" />; the expression it says instead where
        /// <paramref name="expression" /> is not empty, written that way, held as <paramref name="tree" /> where that is given.
        /// </summary>
        /// <remarks>An abort with neither says "silently", so the part has words to press; one with either always says its level.</remarks>
        public static ArgumentsSlot Aborting(string message, string setting, string expression, AbortLevel level, ICommand opens, Expression tree = null)
        {
            var named = !string.IsNullOrEmpty(setting);
            var worked = !string.IsNullOrEmpty(expression);
            if (!named && !worked && string.IsNullOrEmpty(message) && level == AbortLevel.Note)
                return new ArgumentsSlot(new[] { Literal.Name(SentenceText.SilentlyWord) }, new[] { Field.Called("") }, opens, ArgumentRole.Aborts);

            var said = new[] { worked ? (tree != null ? Literal.Worked(tree) : Literal.Of(expression)) : named ? Literal.Setting(setting) : Literal.Of(SentenceText.Quote(message)), Literal.Name(SentenceText.AbortLevels[(int)level]) };
            var fields = new[] { SentenceText.AbortMessageField(""), SentenceText.AbortLevelField("") };
            return new ArgumentsSlot(said, fields, opens, ArgumentRole.Aborts);
        }

        /// <summary>
        /// Puts on <paramref name="line" /> the parts of an abort, as <see cref="Aborting(string, string, string, AbortLevel, ICommand, Expression)" />
        /// says it: its message, with its link to <paramref name="sources" />, and its level, each a part of its own, pressed to what
        /// <paramref name="pressing" /> gives for its field and values, or to <paramref name="opens" /> where that is null; or
        /// "silently", which stands where a message would and so is pressed the same.
        /// </summary>
        public static void Aborting(IList<SentenceSlot> line, string message, string setting, string expression, AbortLevel level, ICommand opens,
            ICommand sources, Func<Field, IList<Literal>, ICommand> pressing, Expression tree = null)
        {
            var whole = Aborting(message, setting, expression, level, opens, tree);
            // The message, or the "silently" standing for it, is the one field not chosen among words; the fields share a name.
            Each(line, whole._arguments, whole._fields, opens, ArgumentRole.Aborts, field => field.Words == null ? sources : null, pressing);
        }

        /// <summary>
        /// The color this slot shows as a swatch, or null where it holds none.
        /// </summary>
        /// <remarks>
        /// Made with the slot, because a sentence is dressed every tick.
        /// </remarks>
        public override Color? Sample => _sample;

        /// <summary>What the action was given, in order.</summary>
        public IList<Literal> Arguments => _arguments;

        /// <summary>Whether every field shows the word a sentence leaves out, so the slot says nothing the action does not anyway.</summary>
        public bool Quiet
        {
            get
            {
                for (var i = 0; i < _filled.Count; i++)
                {
                    if (_fields[i].Quiet == null || _filled[i] != _fields[i].Quiet)
                        return false;
                }

                return _filled.Count > 0;
            }
        }

        /// <inheritdoc />
        public override bool IsEmpty
        {
            get
            {
                foreach (var text in _filled)
                {
                    if (text.Length > 0)
                        return false;
                }

                return true;
            }
        }

        /// <summary>
        /// What each argument asks for, one per argument the action wants.
        /// </summary>
        public override IList<Field> Fields => _fields;

        /// <summary>
        /// What opens in each field, one per field.
        /// </summary>
        /// <remarks>
        /// The spelling the program holds, with a color's three numbers shown as one color. Made with the slot,
        /// because dressing a chip is a per-tick job.
        /// </remarks>
        public override IList<string> Filled => _filled;

        /// <summary>What pressing this part does, worded for what it holds.</summary>
        public string About(Texts texts) => About(texts, _holds);

        /// <summary>What pressing a part saying the values that are <paramref name="role" /> to what holds it does.</summary>
        public static string About(Texts texts, ArgumentRole role)
        {
            if (role == ArgumentRole.NewValue)
                return texts.Codex.SequenceNewValueAbout;

            if (role == ArgumentRole.Compared)
                return texts.Codex.SequenceComparedAbout;

            if (role == ArgumentRole.Read)
                return texts.Codex.SequenceReadAbout;

            if (role == ArgumentRole.ReadWith)
                return texts.Codex.SequenceReadWithAbout;

            if (role == ArgumentRole.Aborts)
                return texts.Codex.SequenceAbortPartAbout;

            return role == ArgumentRole.Checked ? texts.Codex.SequenceCheckedAbout : texts.Codex.SequenceOptionsAbout;
        }
    }
}
