using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Language.Reading;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Model.Expressions;
using System.Collections.Generic;

namespace Sprocket.Host.SpaceEngineers.Framework.Running
{
    /// <summary>What kinds of value the settings, states and readings of an expression hold on one installation.</summary>
    /// <remarks>Asked when a program is checked, never on a tick.</remarks>
    public sealed class ExpressionTypes : ITypeScope
    {
        readonly AutomationSystem _system;
        readonly SystemInstance _through;
        readonly Bindings _bindings;
        readonly State _made;

        /// <summary>The kinds in <paramref name="system" />, its blocks as <paramref name="through" /> fills the slots and <paramref name="bindings" /> finds them.</summary>
        public ExpressionTypes(AutomationSystem system, SystemInstance through, Bindings bindings, State made = null)
        {
            _system = system;
            _through = through;
            _bindings = bindings;
            _made = made;
        }

        /// <inheritdoc />
        public ValueKind? Setting(string name)
        {
            var part = _system?.FindPart(name);
            if (part == null || !part.IsSetting)
                return null;

            switch (part.Setting)
            {
                case SettingReader.Flag: return ValueKind.Flag;
                case SettingReader.Text: return ValueKind.Text;
                case SettingReader.Integer: return ValueKind.Integer;
                case SettingReader.Real: return ValueKind.Real;
                case SettingReader.Duration: return ValueKind.Duration;
                case SettingReader.Color: return ValueKind.Color;
            }

            return ValueKind.Name;
        }

        /// <inheritdoc />
        public ValueKind? State(string name)
        {
            var state = _system?.FindState(name);
            if (state == null)
                return _made != null && _made.Name == name ? _made.Kind : (ValueKind?)null;

            return state.Kind;
        }

        /// <inheritdoc />
        public ValueKind? Reading(BlockReading reading)
        {
            return Read(reading.Key, reading.Targets);
        }

        /// <summary>The kind the member <paramref name="key" /> holds on the blocks <paramref name="targets" /> name, or null where they are not known.</summary>
        public ValueKind? Read(MemberKey key, IList<string> targets)
        {
            foreach (var name in SystemInstance.Through(_through, targets))
            {
                var kind = Probe.KindOf(_bindings.Entity(name), key);
                if (kind != null)
                    return kind;
            }

            return null;
        }

        /// <summary>
        /// The type of choices the member <paramref name="key" /> holds on the blocks <paramref name="targets" /> name, by its full
        /// name, such as <c>sprocket.door_status</c>; null where it holds none or that is not known.
        /// </summary>
        public string ChoicesRead(MemberKey key, IList<string> targets)
        {
            foreach (var name in SystemInstance.Through(_through, targets))
            {
                var entity = _bindings.Entity(name);
                var choices = entity == null ? null : Probe.Value(entity.Kind, key)?.OwnValue?.Choices;
                if (choices != null)
                    return HostNamespaces.FullName(choices);
            }

            return null;
        }

        /// <inheritdoc />
        public string Choices(Expression operand)
        {
            var state = operand as StateOperand;
            if (state != null)
            {
                var held = _system?.FindState(state.Name) ?? (_made != null && _made.Name == state.Name ? _made : null);
                return held != null && held.IsChoice ? held.Type : null;
            }

            var value = operand as Operand;
            if (value != null && value.Value.IsSetting)
            {
                var part = _system?.FindPart(value.Value.Text);
                return part != null && part.IsSetting && _system.HoldsChoices(part.Setting) ? part.Setting : null;
            }

            var reading = operand as BlockReading;
            return reading == null ? null : ChoicesRead(reading.Key, reading.Targets);
        }

        /// <summary>A value of the kind <paramref name="kind" />, to stand in for what an expression of that kind comes to; null where the kind is not one a member's options are checked with.</summary>
        public static Literal? Sample(ValueKind? kind)
        {
            switch (kind)
            {
                case ValueKind.Integer: return Literal.Of(0L);
                case ValueKind.Real: return Literal.Of(0d);
                case ValueKind.Text: return Literal.Of("");
                case ValueKind.Flag: return Literal.Of(false);
                case ValueKind.Duration: return Literal.Of(0L);
            }

            return null;
        }
    }
}
