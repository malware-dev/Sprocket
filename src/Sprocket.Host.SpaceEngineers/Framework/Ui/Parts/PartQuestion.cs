using System;
using Lumel;
using Lumel.Windows;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>A question asked in a popup hung from a part of a sentence whenever that part is on a screen, answered once as it closes.</summary>
    /// <remarks>
    /// The subclass builds its popup and passes it to <see cref="Hangs" /> in its constructor. Done or Enter answers with what the
    /// panel says, and Escape or a press anywhere else answers that it was put away.
    /// </remarks>
    public abstract class PartQuestion : IPartPanel
    {
        bool _done;

        /// <summary>A question asked of <paramref name="editor" /> on the page now open, noted as open there until it is answered.</summary>
        protected PartQuestion(SprocketEditor editor)
        {
            Editor = editor;
            Depth = editor.Depth;
            editor.Panels.Opened(this);
        }

        /// <summary>The editor it is asked in.</summary>
        protected SprocketEditor Editor { get; }

        /// <inheritdoc />
        public int Depth { get; }

        /// <summary>The popup the panel stands in.</summary>
        public Popup Window { get; private set; }

        /// <summary>The panel a new setting is asked in while it is open, or null.</summary>
        public ValuesQuestion Making { get; protected set; }

        /// <summary>Whether it is still waiting for its answer.</summary>
        public bool IsOpen => !_done;

        /// <summary>
        /// Stands the panel in <paramref name="window" />, hung from what <paramref name="anchor" /> finds; where
        /// <paramref name="waitsUnderPages" />, a page opened over the one it was asked on leaves it waiting rather than answered.
        /// </summary>
        protected void Hangs(Popup window, Func<Element> anchor, bool waitsUnderPages)
        {
            Window = window;
            window.FnAnchor = anchor;
            if (waitsUnderPages)
                window.Closed += Closing;
            else
                window.Closed += reason => Finish(reason != CloseReason.Accepted);
        }

        /// <summary>
        /// Answers as the popup closes, unless it closed because a page opened over the one it was asked on, such as the page a
        /// value is built on: then it waits, and hangs again once that page is back.
        /// </summary>
        void Closing(CloseReason reason)
        {
            if (reason == CloseReason.Closed && Editor.Depth > Depth)
                return;

            Finish(reason != CloseReason.Accepted);
        }

        /// <summary>Hangs the panel from its part, once the part is on a screen, and follows the part made again; nothing once answered.</summary>
        /// <remarks>Called every tick: one look for the part.</remarks>
        public void Hang()
        {
            if (_done)
                return;

            Making?.Hang();
            var opening = !Window.IsOpen;
            Window.Hang();
            if (opening && Window.IsOpen)
                Shown();
        }

        /// <summary>Gives the keyboard to what is typed in first, as the popup opens.</summary>
        protected abstract void Shown();

        /// <summary>Answers with what the panel says, closing it as finished with.</summary>
        protected void Accept()
        {
            if (Window.IsOpen)
                Window.Accept();
            else
                Finish(false);
        }

        /// <inheritdoc />
        /// <remarks>Answers once, however often it is called.</remarks>
        public void Finish(bool cancelled)
        {
            if (_done)
                return;

            _done = true;
            Editor.Panels.Closed(this);
            Making?.Finish(true);
            Window.Close();
            Answer(cancelled);
        }

        /// <inheritdoc />
        /// <remarks>Nothing once answered.</remarks>
        public void StoreUnfinished()
        {
            if (_done)
                return;

            _done = true;
            Editor.Panels.Closed(this);
            Making?.StoreUnfinished();
            Window.Close();
            AnswerUnfinished();
        }

        /// <summary>Answers with what the panel says, or that it was put away where <paramref name="cancelled" />.</summary>
        protected abstract void Answer(bool cancelled);

        /// <summary>Answers with what the panel says as it stands, the editor about to go.</summary>
        protected abstract void AnswerUnfinished();
    }
}
