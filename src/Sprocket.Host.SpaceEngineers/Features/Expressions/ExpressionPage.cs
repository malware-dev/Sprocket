using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Parts;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Shell;
using System;
using System.Collections.Generic;
using Lumel;
using Lumel.Text;

namespace Sprocket.Host.SpaceEngineers.Features.Expressions
{
    /// <summary>The page a value's expression is built on, opened from the value's link mark.</summary>
    public sealed class ExpressionPage : EditorPage
    {
        readonly AutomationSystem _system;
        readonly string _wanted;
        readonly string _of;
        readonly string _mark;
        List<Mention> _subtitled;

        // Stands in the subtitle's template for the value's place while it is split there; no text a player reads holds it.
        const char Place = '\0';
        readonly State _made;
        readonly Literal? _start;
        readonly Action<Literal> _done;
        readonly bool _tests;
        ExpressionPanel _panel;

        /// <summary>
        /// Builds the value <paramref name="of" /> names, of the type the language names <paramref name="wanted" />, in
        /// <paramref name="system" />, starting from <paramref name="start" />, or from one empty place where it is null; <paramref name="done" /> is given the value built.
        /// A condition an if or a when tests where <paramref name="tests" />. <paramref name="mark" /> is the mark of the kind of thing
        /// <paramref name="of" /> names where a player named it, such as a state. <paramref name="made" /> is a state being made that
        /// the system does not have yet, which the expression may use, reading its starting value.
        /// </summary>
        public ExpressionPage(SprocketEditor editor, AutomationSystem system, string wanted, string of, Literal? start, Action<Literal> done, bool tests = false,
            string mark = null, State made = null)
            : base(editor)
        {
            _mark = mark;
            _made = made;
            _tests = tests;
            _system = system;
            _wanted = wanted;
            _of = of ?? "";
            _start = start;
            _done = done;
        }

        /// <inheritdoc />
        public override string Title => Editor.Texts.ExpressionTitle;

        /// <inheritdoc />
        public override string Subtitle => _of.Length == 0 ? "" : Template.Fill(Editor.Texts.ExpressionFor, "value", _of);

        /// <inheritdoc />
        /// <remarks>What the value is for is said on its pill where a player named it, as a sentence says it.</remarks>
        public override IList<Mention> SubtitlePieces
        {
            get
            {
                var symbol = MarkImages.SymbolOf(_mark);
                if (_of.Length == 0 || symbol == null)
                    return null;

                if (_subtitled != null)
                    return _subtitled;

                var said = Template.Fill(Editor.Texts.ExpressionFor, "value", Place.ToString());
                var at = said.IndexOf(Place);
                _subtitled = new List<Mention>();
                if (at > 0)
                    _subtitled.Add(new Mention(said.Substring(0, at), null));

                _subtitled.Add(Mention.Name(_of, symbol));
                if (at >= 0 && at + 1 < said.Length)
                    _subtitled.Add(new Mention(said.Substring(at + 1), null));

                return _subtitled;
            }
        }

        /// <inheritdoc />
        public override bool Asks => true;

        /// <inheritdoc />
        public override string PrimaryText => Editor.Texts.ChromeDone;

        /// <inheritdoc />
        public override bool CanPrimary => _panel != null && _panel.Reads;

        /// <inheritdoc />
        public override string PrimaryAbout => "";

        /// <inheritdoc />
        public override bool ScrollsItself => true;

        /// <inheritdoc />
        public override bool HasHistory => true;

        /// <inheritdoc />
        public override bool CanUndo => _panel != null && _panel.Draft.CanUndo;

        /// <inheritdoc />
        public override void Undo() => _panel?.Draft.Undo();

        /// <inheritdoc />
        public override bool CanRedo => _panel != null && _panel.Draft.CanRedo;

        /// <inheritdoc />
        public override void Redo() => _panel?.Draft.Redo();

        /// <summary>The panel the expression is built in.</summary>
        public ExpressionPanel Panel => (ExpressionPanel)View;

        /// <inheritdoc />
        public override void Primary()
        {
            if (_panel == null || !_panel.Reads)
                return;

            var value = _panel.Value;
            Editor.Pop();
            _done(value);
        }

        /// <inheritdoc />
        /// <remarks>An expression with an empty place hands it on with <c>missing</c> there; one that reads is handed on as Done would.</remarks>
        public override void StoreUnfinished()
        {
            if (_panel == null)
                return;

            var value = _panel.Reads ? _panel.Value : Literal.Worked(_panel.Draft.Unfinished());
            Editor.Pop();
            _done(value);
        }

        /// <inheritdoc />
        public override void Build()
        {
            if (_panel == null)
                return;

            _panel.Show();
        }

        /// <inheritdoc />
        public override void Refresh()
        {
            // What the expression comes to changes as the construct does, which nothing announces, so it is said again once a second.
            if (_panel != null && SecondPassed())
                _panel.Reckon();
        }

        /// <inheritdoc />
        protected override Element CreateView()
        {
            _panel = new ExpressionPanel(Editor, _system, _wanted, _start, _tests, _of, _mark, _made);
            return _panel;
        }
    }
}
