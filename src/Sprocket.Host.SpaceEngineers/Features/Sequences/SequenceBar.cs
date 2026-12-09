using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Look;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Shell;
using Lumel.Layout;

namespace Sprocket.Host.SpaceEngineers.Features.Sequences
{
    /// <summary>The line saying what a sequence is doing, when it last ran, and what was skipped.</summary>
    public partial class SequenceBar : HStack
    {
        /// <summary>A line saying nothing yet, filled in by setting what it shows and calling <see cref="Show" />.</summary>
        public SequenceBar()
        {
            Status = "";
            Problem = "";
            LastRun = "";
            Skipped = "";
            CreateView();
            _skipped.Set(LookStates.Warned, true);
        }

        /// <summary>What it is doing, in a word or two, as Markdown.</summary>
        public string Status { get; set; }

        /// <summary>What is wrong with it, or worth a word, said in place of its status, or empty.</summary>
        public string Problem { get; set; }

        /// <summary>How much <see cref="Problem" /> matters: a problem, a warning or a note.</summary>
        public NoticeLevel Level { get; set; } = NoticeLevel.Problem;

        /// <summary>When it last ran, or empty.</summary>
        public string LastRun { get; set; }

        /// <summary>Whether it ran a moment ago.</summary>
        public bool JustRan { get; set; }

        /// <summary>What was asked of it and did not happen, as Markdown, or empty.</summary>
        public string Skipped { get; set; }

        /// <summary>Shows what it has been told.</summary>
        /// <remarks>Runs on every refresh of the page.</remarks>
        public void Show(Texts texts)
        {
            var wrong = Problem.Length != 0;
            _status.IsVisible = !wrong;
            _status.Markdown = Status;
            _problem.IsVisible = wrong;
            _problem.Markdown = Problem;
            _problem.Set(LookStates.Warned, Level == NoticeLevel.Warning);
            _problem.Set(LookStates.Broken, Level == NoticeLevel.Problem);
            _lastRun.Text = LastRun;
            _light.Base.Tint = JustRan ? Palette.Live : Palette.Dim;

            _skipped.IsVisible = Skipped.Length != 0;
            _skipped.Markdown = Skipped;
        }
    }
}
