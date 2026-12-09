using Sprocket.Host.SpaceEngineers.Framework.Game.Mods;
using System;

namespace Sprocket.Host.SpaceEngineers.Framework.Model
{
    /// <summary>A type the host provides whose values are a fixed list of choices, like a door's status: <c>sprocket.door_status</c>.</summary>
    public sealed class ChoiceType
    {
        /// <summary>A type called <paramref name="id" /> in the host's namespace <paramref name="space" />, its choices <paramref name="choices" /> in order.</summary>
        public ChoiceType(string space, string id, params string[] choices)
        {
            Namespace = space;
            Id = id;
            Choices = choices;
        }

        /// <summary>A type called <paramref name="id" /> in the namespace <paramref name="space" /> of a mod, its choices <paramref name="choices" /> in order, each read by a person as <paramref name="names" /> says.</summary>
        public ChoiceType(string space, string id, string[] choices, Func<string>[] names) : this(space, id, choices)
        {
            _names = names ?? new Func<string>[0];
        }

        // The mod's names for the choices, in their order; null for Sprocket's own types.
        readonly Func<string>[] _names;

        /// <summary>The host's namespace the type belongs to: <c>sprocket</c>.</summary>
        /// <remarks>Persisted in every program that writes one of its choices qualified.</remarks>
        public string Namespace { get; }

        /// <summary>The type's name in the host's namespace, as a program writes it: <c>door_status</c>.</summary>
        /// <remarks>Persisted in every program that writes one of its choices with its type.</remarks>
        public string Id { get; }

        /// <summary>The choices, in order, each as a program writes it.</summary>
        /// <remarks>Persisted in every program that writes one of them; never changed.</remarks>
        public string[] Choices { get; }

        /// <summary>Whether <paramref name="choice" /> is one of the type's choices.</summary>
        public bool Has(string choice)
        {
            foreach (var one in Choices)
            {
                if (one == choice)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// How a person reads the choice at <paramref name="position" />: the name its mod gives it, or the choice itself where the
        /// mod gives none; for Sprocket's own types, the choice with its hyphens as spaces.
        /// </summary>
        /// <remarks>A mod's name is asked each time, so it follows the player's language; the words of Sprocket's own types are made each call.</remarks>
        public string Shown(int position)
        {
            var choice = Choices[position];
            if (_names == null)
                return choice.Replace('-', ' ');

            var said = position < _names.Length ? ModWire.Said(_names[position]) : "";
            return said.Length > 0 ? said : choice;
        }

        /// <summary>How a person reads <paramref name="choice" />, as <see cref="Shown(int)" /> gives it; the choice itself where it is none of the type's.</summary>
        public string Shown(string choice)
        {
            var position = Array.IndexOf(Choices, choice);
            return position < 0 ? choice : Shown(position);
        }
    }
}
