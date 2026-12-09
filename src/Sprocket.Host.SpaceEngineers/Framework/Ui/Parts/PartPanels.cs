using System.Collections.Generic;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>The panels hung from parts of sentences that are open in an editor, waiting for their answers.</summary>
    public class PartPanels
    {
        readonly List<IPartPanel> _open = new List<IPartPanel>();

        /// <summary>How many are open.</summary>
        public int Count => _open.Count;

        /// <summary>Notes that <paramref name="panel" /> is open, so its work is stored should the editor go before it is answered.</summary>
        public void Opened(IPartPanel panel)
        {
            _open.Add(panel);
        }

        /// <summary>Notes that <paramref name="panel" /> is answered.</summary>
        public void Closed(IPartPanel panel)
        {
            _open.Remove(panel);
        }

        /// <summary>The panel asked last of those still open, or null.</summary>
        public IPartPanel Topmost()
        {
            IPartPanel topmost = null;
            foreach (var panel in _open)
            {
                if (topmost == null || panel.Depth >= topmost.Depth)
                    topmost = panel;
            }

            return topmost;
        }

        /// <summary>Puts away, unanswered, every panel asked deeper than <paramref name="depth" /> pages.</summary>
        public void PutAwayDeeperThan(int depth)
        {
            // A panel put away may put others away with it, so the list may shrink under the loop.
            for (var i = _open.Count - 1; i >= 0; i--)
            {
                if (i < _open.Count && _open[i].Depth > depth)
                    _open[i].Finish(true);
            }
        }
    }
}
