using Sprocket.Host.SpaceEngineers.Framework.Game.Members;

namespace Sprocket.Host.SpaceEngineers.Framework.Model.Expressions
{
    /// <summary>What kinds of value an expression's operands are, where that is known.</summary>
    public interface ITypeScope
    {
        /// <summary>The kind the setting <paramref name="name" /> holds, or null where it is not known.</summary>
        ValueKind? Setting(string name);

        /// <summary>The kind the state <paramref name="name" /> holds, or null where it is not known.</summary>
        ValueKind? State(string name);

        /// <summary>The kind the member <paramref name="reading" /> reads holds on its blocks, or null where they are not known.</summary>
        ValueKind? Reading(BlockReading reading);

        /// <summary>
        /// The type of choices <paramref name="operand" /> holds, a state, a setting or a reading, by the name a program writes
        /// it by, such as <c>side</c> or <c>sprocket.door_status</c>; null where it holds none or that is not known.
        /// </summary>
        string Choices(Expression operand);
    }
}
