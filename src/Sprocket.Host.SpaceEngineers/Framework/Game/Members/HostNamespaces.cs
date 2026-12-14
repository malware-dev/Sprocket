using System.Collections.Generic;
using Sprocket.Host.SpaceEngineers.Framework.Game.Blocks;
using Sprocket.Host.SpaceEngineers.Framework.Model;

namespace Sprocket.Host.SpaceEngineers.Framework.Game.Members
{
    /// <summary>
    /// The namespaces this host's members, signals and types belong to, each registered by one owner with the name and author
    /// a player sees: Sprocket's own, the game's, and each a mod registers.
    /// </summary>
    /// <remarks>
    /// Static, as one list for the whole host: a program is read where no world is at hand, in the library and on import.
    /// <see cref="Clear" /> is called as the session unloads, so a namespace never outlives the world whose mod registered it.
    /// </remarks>
    public static class HostNamespaces
    {
        /// <summary>The owner Sprocket's own namespace and the game's are registered under.</summary>
        public const string Sprocket = "Sprocket";

        static readonly Dictionary<string, HostNamespace> Registered = new Dictionary<string, HostNamespace>();

        // The types of choices the namespaces provide, by full name, such as sprocket.door_status: found on every set of a
        // state holding one, so by a look-up that makes nothing.
        static readonly Dictionary<string, ChoiceType> Types = new Dictionary<string, ChoiceType>();

        /// <summary>Counts up each time the host gains or loses a namespace.</summary>
        /// <remarks>
        /// Static with the list it counts. Each construct's runner compares it on the check it already makes every tick, and
        /// checks and wires its program again where it moved, so a program behaves as if bound with the host as it now is;
        /// a count leaves nothing subscribed to outlive the runner that read it.
        /// </remarks>
        public static int Changes { get; private set; }

        static HostNamespaces()
        {
            Clear();
        }

        /// <summary>
        /// Registers the namespace <paramref name="name" />, of one part or more joined by dots, as <paramref name="owner" />'s,
        /// shown as <paramref name="title" /> by <paramref name="author" />, providing the types of choices <paramref name="types" />
        /// where they are given; false where another owner has it already.
        /// </summary>
        public static bool Register(string name, string owner, string title, string author, IEnumerable<ChoiceType> types = null)
        {
            if (string.IsNullOrEmpty(name))
                return false;

            HostNamespace had;
            if (Registered.TryGetValue(name, out had))
                return had.Owner == owner;

            Registered.Add(name, new HostNamespace(name, owner, title ?? "", author ?? ""));
            if (types != null)
            {
                foreach (var type in types)
                    Provide(type);
            }

            Changes++;
            return true;
        }

        /// <summary>Takes back the namespace <paramref name="name" /> where <paramref name="owner" /> registered it.</summary>
        public static void Unregister(string name, string owner)
        {
            HostNamespace had;
            if (Registered.TryGetValue(name, out had) && had.Owner != Sprocket && had.Owner == owner)
            {
                Registered.Remove(name);
                Withdraw(name);
                Changes++;
            }
        }

        /// <summary>Whether <paramref name="name" /> is one of the host's namespaces, spelled exactly so.</summary>
        public static bool Has(string name)
        {
            return Registered.ContainsKey(name);
        }

        /// <summary>Whether the namespace of <paramref name="fullName" />, everything before its last dot, is one of the host's.</summary>
        /// <remarks>Compares in place, so it makes nothing: asked on every set of a state holding a host's type.</remarks>
        public static bool HasSpaceOf(string fullName)
        {
            var dot = fullName.LastIndexOf('.');
            if (dot <= 0)
                return false;

            foreach (var name in Registered.Keys)
            {
                if (name.Length == dot && string.CompareOrdinal(name, 0, fullName, 0, dot) == 0)
                    return true;
            }

            return false;
        }

        /// <summary>The namespace <paramref name="name" /> as registered, or null where no one has registered it.</summary>
        public static HostNamespace Find(string name)
        {
            HostNamespace found;
            return Registered.TryGetValue(name, out found) ? found : null;
        }

        /// <summary>The type of choices called <paramref name="fullName" /> with its namespace, such as <c>sprocket.door_status</c>, or null where no namespace registered provides it.</summary>
        public static ChoiceType FindType(string fullName)
        {
            ChoiceType found;
            return fullName != null && Types.TryGetValue(fullName, out found) ? found : null;
        }

        /// <summary>Every type of choices the namespaces registered provide.</summary>
        public static IEnumerable<ChoiceType> AllTypes => Types.Values;

        /// <summary>The full name a program writes <paramref name="type" /> by: its namespace and its id.</summary>
        public static string FullName(ChoiceType type) => type.Namespace + "." + type.Id;

        /// <summary>Every namespace registered, Sprocket's own and the game's among them.</summary>
        public static IEnumerable<HostNamespace> All => Registered.Values;

        /// <summary>Whether <paramref name="space" /> is one of the namespaces the host has from the start, Sprocket's own or the game's, rather than a mod's.</summary>
        public static bool IsBuiltIn(HostNamespace space) => space.Owner == Sprocket;

        /// <summary>Whether a mod has registered a namespace, which a program can check for.</summary>
        public static bool HasMods
        {
            get
            {
                foreach (var space in Registered.Values)
                {
                    if (!IsBuiltIn(space))
                        return true;
                }

                return false;
            }
        }

        /// <summary>Forgets every namespace but Sprocket's own and the game's, as a session ends.</summary>
        public static void Clear()
        {
            var gained = Registered.Count > 2;
            Registered.Clear();
            Registered.Add(BlockKinds.Own, new HostNamespace(BlockKinds.Own, Sprocket, Sprocket, "Malware"));
            Registered.Add(BlockKinds.Game, new HostNamespace(BlockKinds.Game, Sprocket, "Space Engineers", "Keen Software House"));
            Types.Clear();
            foreach (var type in ChoiceTypes.Every)
                Provide(type);

            if (gained)
                Changes++;
        }

        // Holds type under its full name.
        static void Provide(ChoiceType type)
        {
            Types[FullName(type)] = type;
        }

        // Forgets the types the namespace called name provided.
        static void Withdraw(string name)
        {
            var gone = new List<string>();
            foreach (var type in Types.Values)
            {
                if (type.Namespace == name)
                    gone.Add(FullName(type));
            }

            foreach (var fullName in gone)
                Types.Remove(fullName);
        }
    }
}
