using Sprocket.Host.SpaceEngineers.Framework.Text;
using Sprocket.Host.SpaceEngineers.Framework.Ui.Fields;
using System.Collections.Generic;
using Lumel.Input;
using VRageMath;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>
    /// A fillable part of a sentence: what it refers to, and how to change it.
    /// </summary>
    /// <remarks>
    /// A target must render these as unmistakably fillable, and give nothing else the same look.
    /// </remarks>
    public abstract class SentenceSlot
    {
        /// <summary>A part pressed by <paramref name="opens" />, or one that cannot be pressed for null.</summary>
        protected SentenceSlot(ICommand opens)
        {
            Opens = opens;
        }

        /// <summary>Whether nothing is chosen yet, which a target shows as an invitation.</summary>
        public abstract bool IsEmpty { get; }

        /// <summary>
        /// A color this slot stands for, where it stands for one, to be shown instead of words.
        /// </summary>
        public virtual Color? Sample => null;

        /// <summary>What pressing this part does, or null where it cannot be pressed.</summary>
        public ICommand Opens { get; }

        /// <summary>What pressing the link at its end does, asking where its value comes from, or what a condition checks; null where it has no link.</summary>
        public ICommand Sources { get; set; }

        /// <summary>What the link at its end asks: where a value comes from, what a condition checks, or where a step's blocks come from.</summary>
        public SourceQuestion SourcesAsk { get; set; }

        /// <summary>The tip of the link at its end, in <paramref name="texts" />, saying what it asks.</summary>
        public string SourcesAbout(Texts texts)
        {
            return SourcesAsk == SourceQuestion.Condition ? texts.ConditionSourceAbout
                : SourcesAsk == SourceQuestion.Blocks ? texts.BlocksSourceAbout
                : texts.ValueSourceAbout;
        }

        /// <summary>The word joining this part to the one before it, where what laid out its sentence gave one; empty otherwise.</summary>
        public string Joined { get; set; } = "";

        /// <summary>
        /// The pieces it is said in where it holds an expression, each state and setting in it under its mark; null where it is
        /// said in its own words.
        /// </summary>
        public virtual IList<Mention> Pieces => null;

        /// <summary>Whether it says the values that are <paramref name="role" /> to the step or trigger holding it.</summary>
        public virtual bool Says(ArgumentRole role) => false;

        /// <summary>
        /// What each value it asks for wants, one per value, or null where it asks for none.
        /// </summary>
        public virtual IList<Field> Fields => null;

        /// <summary>
        /// What those fields open holding, or null for empty ones.
        /// </summary>
        public virtual IList<string> Filled => null;
    }
}
