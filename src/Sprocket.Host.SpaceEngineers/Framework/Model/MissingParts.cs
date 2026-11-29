using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;

namespace Sprocket.Host.SpaceEngineers.Framework.Model
{
    /// <summary>Whether a step or a trigger holds a part not given yet, <c>missing</c>, and so is never carried out.</summary>
    public static class MissingParts
    {
        /// <summary>Whether <paramref name="step" /> holds <c>missing</c>: as its member, its sequence, its state, or anywhere it holds an expression.</summary>
        /// <remarks>Asked as the program is bound, never on a tick.</remarks>
        public static bool In(Step step)
        {
            if ((step as Act)?.Key.IsEmpty == true || (step as Run)?.IsMissing == true || (step as SetState)?.State.Length == 0
                || ((step as Branch)?.Test as Comparison)?.MemberId.Length == 0)
                return true;

            var found = false;
            ExpressionSites.Each(step, tree => found |= Holds(tree));
            return found;
        }

        /// <summary>Whether <paramref name="trigger" /> holds <c>missing</c>: as its signal, its member, its sequence, or anywhere it holds an expression.</summary>
        /// <remarks>Asked as the program is bound, never on a tick.</remarks>
        public static bool In(Trigger trigger)
        {
            if (trigger.Does?.IsMissing == true)
                return true;

            var signal = trigger as SignalTrigger;
            // One that names no signal at all is checked as a trigger with nothing in it yet.
            if (signal != null && signal.Unsaid)
                return true;

            if ((trigger as WhenTrigger)?.Key.IsEmpty == true)
                return true;

            var found = false;
            ExpressionSites.Each(trigger, tree => found |= Holds(tree));
            return found;
        }

        /// <summary>Whether <paramref name="tree" /> is or holds <c>missing</c>, as an operand or as the member a reading reads.</summary>
        public static bool Holds(Expression tree)
        {
            var found = false;
            tree?.Walk(e => found |= e is MissingOperand || (e as BlockReading)?.Key.IsEmpty == true);
            return found;
        }
    }
}
