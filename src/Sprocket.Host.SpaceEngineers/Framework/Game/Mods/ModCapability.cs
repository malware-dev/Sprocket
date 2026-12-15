using System;
using System.Collections.Generic;
using Sandbox.ModAPI;
using Sprocket.Host.SpaceEngineers.Framework.Game.Blocks;
using Sprocket.Host.SpaceEngineers.Framework.Game.Grids;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Game.Wiring;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.ModSupport;
using VRageMath;

namespace Sprocket.Host.SpaceEngineers.Framework.Game.Mods
{
    /// <summary>What mods supporting Sprocket say their blocks have: values, functions and actions of their own, and the game's members they whitelist.</summary>
    /// <remarks>Describes a block type from the registrations standing when it is first described; a registration arriving or leaving has every type described again.</remarks>
    public sealed class ModCapability : Capability
    {
        // Why a mod's value it does not announce is looked at on a cadence: the mod raises no event Sprocket can hear.
        const string Unannounced = "the mod that adds it announces no change of it";

        readonly ModMembers _members;
        readonly List<KeyValuePair<ModRegistration, Dictionary<string, object>>> _found = new List<KeyValuePair<ModRegistration, Dictionary<string, object>>>();

        /// <summary>The capability of the blocks <paramref name="members" /> holds registrations for.</summary>
        public ModCapability(ModMembers members)
        {
            _members = members;
        }

        /// <inheritdoc />
        public override bool Claims(IMyTerminalBlock block)
        {
            return _members.Claims(block);
        }

        /// <inheritdoc />
        public override void Describe(EntityKind kind, IMyTerminalBlock block)
        {
            _members.For(block, _found);
            foreach (var found in _found)
            {
                var member = found.Value;
                switch (ModWire.Part<string>(member, SprocketWire.Kind))
                {
                    case SprocketWire.KindValue:
                        Value(kind, found.Key, member);
                        break;
                    case SprocketWire.KindFunction:
                        Function(kind, found.Key, member);
                        break;
                    case SprocketWire.KindAction:
                        Action(kind, found.Key, member);
                        break;
                    case SprocketWire.KindWhitelisted:
                        Whitelisted(kind, block, member);
                        break;
                    case SprocketWire.KindAwaitable:
                        Awaitable(kind, found.Key, member);
                        break;
                    case SprocketWire.KindSignal:
                        kind.WithRaised(Id(member), Name(member), found.Key.Namespace);
                        break;
                }
            }
        }

        /// <inheritdoc />
        public override IDisposable Listen(IMyTerminalBlock block, Action told)
        {
            return _members.Listen(block, told);
        }

        /// <summary>Adds the value <paramref name="member" /> describes to <paramref name="kind" />, where it is of a type this Sprocket knows.</summary>
        void Value(EntityKind kind, ModRegistration from, Dictionary<string, object> member)
        {
            var read = ModWire.Part<Func<IMyTerminalBlock, object>>(member, SprocketWire.Read);
            if (read == null)
                return;

            var value = Answer(ModWire.Part<string>(member, SprocketWire.Type), member, (on, given) => read(on));
            if (value == null)
                return;

            var write = ModWire.Part<Action<IMyTerminalBlock, object>>(member, SprocketWire.Write);
            if (write != null)
                value.Writing<IMyTerminalBlock>((block, given) => Written(member, block, given, write));

            kind.WithValue(Id(member), Name(member), value);
            Placed(kind, from, member);
            Measured(kind, member);
            if (ModWire.Part<bool>(member, SprocketWire.Announced))
                kind.Announced();
            else
                kind.Looked(Unannounced);
        }

        /// <summary>Adds the function <paramref name="member" /> describes to <paramref name="kind" />.</summary>
        void Function(EntityKind kind, ModRegistration from, Dictionary<string, object> member)
        {
            var ask = ModWire.Part<Func<IMyTerminalBlock, object[], object>>(member, SprocketWire.Ask);
            var options = ModWire.Part<Dictionary<string, object>[]>(member, SprocketWire.Options) ?? new Dictionary<string, object>[0];
            if (ask == null)
                return;

            var value = Answer(ModWire.Part<string>(member, SprocketWire.Type), member, (on, given) => ask(on, ModFields.Read(options, given)));
            if (value == null)
                return;

            value.Taking(ModFields.Asked(options, null, _members));
            for (var i = 0; i < options.Length; i++)
                value.RangingParameter(i, ModFields.Range(options[i]));
            kind.WithValue(Id(member), Name(member), value);
            Placed(kind, from, member);
            Measured(kind, member);
            kind.Looked(Unannounced);
        }

        /// <summary>Adds the action <paramref name="member" /> describes to <paramref name="kind" />, done by the mod.</summary>
        void Action(EntityKind kind, ModRegistration from, Dictionary<string, object> member)
        {
            var run = ModWire.Part<Action<IMyTerminalBlock, object[]>>(member, SprocketWire.Run);
            if (run == null)
                return;

            var options = ModWire.Part<Dictionary<string, object>[]>(member, SprocketWire.Options) ?? new Dictionary<string, object>[0];
            var action = OwnAction.Of<IMyTerminalBlock, object[]>(
                given => ModFields.Read(options, given),
                (on, given, seen) => Ran(run, on, given, seen),
                trouble: Failed);
            kind.WithAction(Id(member), Name(member), action, ModFields.Asked(options, null, _members));
            ModFields.Ranged(kind, options);
            Placed(kind, from, member);
        }

        /// <summary>Adds the awaitable action <paramref name="member" /> describes to <paramref name="kind" />: a step waits on the task the mod starts until it ends.</summary>
        void Awaitable(EntityKind kind, ModRegistration from, Dictionary<string, object> member)
        {
            var start = ModWire.Part<Func<IMyTerminalBlock, object[], Dictionary<string, object>>>(member, SprocketWire.Start);
            if (start == null)
                return;

            var options = ModWire.Part<Dictionary<string, object>[]>(member, SprocketWire.Options) ?? new Dictionary<string, object>[0];
            var tasks = new ModTasks($"{from.Namespace}.{Id(member)}", start, _members);
            var action = OwnAction.Told<IMyTerminalBlock, object[]>(
                given => ModFields.Read(options, given),
                (on, given, seen) => tasks.Start(on, given),
                Reading.Of<IMyTerminalBlock>(tasks.Completed),
                (on, given, seen) => tasks.Cancelled(on),
                (on, given, seen) => tasks.Trouble(on),
                tasks.Stop);
            kind.WithAction(Id(member), Name(member), action, ModFields.Asked(options, null, _members));
            ModFields.Ranged(kind, options);
            Placed(kind, from, member);
            kind.LastingAnnounced();
        }

        /// <summary>Puts the game's own member <paramref name="member" /> names in the organized list, by the name and details the mod gives it, where the block has it.</summary>
        static void Whitelisted(EntityKind kind, IMyTerminalBlock block, Dictionary<string, object> member)
        {
            var gameId = Id(member);
            var name = ModWire.Said(ModWire.Part<Func<string>>(member, SprocketWire.Named));
            var sets = Toolbars.Gauge(block, gameId) != null;
            var acts = Toolbars.Offers(block, gameId);
            if (!sets && !acts)
            {
                GameLog.Say($"A mod whitelists \"{gameId}\" on {block.BlockDefinition}, which has no terminal action or property by that id.");
                return;
            }

            foreach (var asValue in new[] { true, false })
            {
                if (asValue ? !sets : !acts)
                    continue;

                kind.Vetting(asValue, gameId);
                if (name.Length > 0)
                    kind.Renaming(gameId, asValue, name);
            }

            var unit = ModWire.Part<bool>(member, SprocketWire.Percent) ? " %" : Spaced(ModWire.Part<string>(member, SprocketWire.Unit));
            if (sets && unit != null)
                kind.Measuring(gameId, unit);
        }

        /// <summary>
        /// A value or function of Sprocket's own of the type word <paramref name="type" />, described by <paramref name="member" />,
        /// read through <paramref name="read" /> with a step's values; no answer where the mod's read throws, and null for a type
        /// this Sprocket does not know.
        /// </summary>
        /// <remarks>The first read of the member that throws is written to the game's log, with what the mod's exception says.</remarks>
        OwnValue Answer(string type, Dictionary<string, object> member, Func<IMyTerminalBlock, IList<Literal>, object> read)
        {
            ChoiceType choices = null;
            string[] words = null;
            Func<object, Literal> said;
            switch (type)
            {
                case SprocketWire.TypeFlag:
                    said = given => Literal.Of(As(given, false));
                    break;
                case SprocketWire.TypeReal:
                    said = given => Literal.Of(Number(given));
                    break;
                case SprocketWire.TypeInteger:
                    said = given => Literal.Of(As(given, 0L));
                    break;
                case SprocketWire.TypeText:
                    said = given => Literal.Of(given as string ?? "");
                    break;
                case SprocketWire.TypeColor:
                    said = given =>
                    {
                        var color = As(given, Color.White);
                        return Literal.Color(color.R, color.G, color.B, color.A);
                    };
                    break;
                case SprocketWire.TypeDuration:
                    said = given => Literal.Of(Duration.OfSeconds(As(given, TimeSpan.Zero).TotalSeconds));
                    break;
                case SprocketWire.TypeChoice:
                    choices = _members.FindType(ModWire.Part<string>(member, SprocketWire.Of), out words);
                    if (choices == null)
                        return null;

                    var among = choices.Choices;
                    said = given => Literal.Of(Array.IndexOf(among, given as string));
                    break;
                default:
                    return null;
            }

            var logged = false;
            Func<IMyTerminalBlock, IList<Literal>, Literal> answered = (block, arguments) =>
            {
                try
                {
                    return said(read(block, arguments));
                }
                catch (Exception e)
                {
                    // A narrow catch: the read is another mod's code, and what it fails to give is no answer the player is shown.
                    if (!logged)
                        GameLog.Say($"A mod's value {Id(member)} on {block.CustomName} would not read: {e.Message}");
                    logged = true;
                    return Literal.NoAnswer;
                }
            };

            Func<IList<Literal>, IList<Literal>> options = arguments => arguments;
            return choices != null ? OwnValue.Answering(choices, options, answered).Saying(words) : OwnValue.Answering(KindOf(type), options, answered);
        }

        /// <summary>The kind of value the type word <paramref name="type" /> names, of the types other than a choice.</summary>
        static ValueKind KindOf(string type)
        {
            switch (type)
            {
                case SprocketWire.TypeFlag:
                    return ValueKind.Flag;
                case SprocketWire.TypeReal:
                    return ValueKind.Real;
                case SprocketWire.TypeInteger:
                    return ValueKind.Integer;
                case SprocketWire.TypeColor:
                    return ValueKind.Color;
                case SprocketWire.TypeDuration:
                    return ValueKind.Duration;
                default:
                    return ValueKind.Text;
            }
        }

        /// <summary>Gives the member added last to <paramref name="kind" /> the mod's namespace, group and description.</summary>
        static void Placed(EntityKind kind, ModRegistration from, Dictionary<string, object> member)
        {
            kind.InNamespace(from.Namespace);
            var group = ModWire.Part<Func<string>>(member, SprocketWire.Group);
            if (group != null)
                kind.InGroup(ModWire.Said(group));
            else
                kind.In(GroupOf(ModWire.Part<string>(member, SprocketWire.SprocketsGroup)));

            var about = ModWire.Said(ModWire.Part<Func<string>>(member, SprocketWire.Described));
            if (about.Length > 0)
                kind.Telling(about);

            var join = ModWire.Part<string>(member, SprocketWire.Joined);
            if (!string.IsNullOrEmpty(join))
                kind.Joining(join);
        }

        /// <summary>Gives the value added last to <paramref name="kind" /> the unit, percentage or range <paramref name="member" /> says, its range asked of each block it is used on.</summary>
        static void Measured(EntityKind kind, Dictionary<string, object> member)
        {
            var percent = ModWire.Part<bool>(member, SprocketWire.Percent);
            if (percent)
                kind.Percent();
            else
            {
                var unit = Spaced(ModWire.Part<string>(member, SprocketWire.Unit));
                if (unit != null)
                    kind.Measured(unit);
            }

            var least = ModWire.Part<Func<IMyTerminalBlock, double>>(member, SprocketWire.Least);
            var most = ModWire.Part<Func<IMyTerminalBlock, double>>(member, SprocketWire.Most);
            if (least != null || most != null)
                kind.Ranged(0, new BlockRange(on => ModFields.Bound(least, on, percent), on => ModFields.Bound(most, on, percent)));
        }

        /// <summary>Gives the mod <paramref name="given" /> for the value <paramref name="member" /> describes, in the mod's type, a share where it is a percentage.</summary>
        void Written(Dictionary<string, object> member, IMyTerminalBlock block, Literal given, Action<IMyTerminalBlock, object> write)
        {
            var type = ModWire.Part<string>(member, SprocketWire.Type);
            // A choice is set by its place among the type's words, as Sprocket's own are.
            object value;
            if (type == SprocketWire.TypeChoice)
            {
                ModRegistration owner;
                var choices = _members.FindType(ModWire.Part<string>(member, SprocketWire.Of), out owner);
                var at = (int)given.Integer;
                if (choices == null || at < 0 || at >= choices.Choices.Length)
                    return;

                value = choices.Choices[at];
            }
            else
                value = ModFields.Read(member, type, given);

            Safely(() => write(block, value), member);
        }

        /// <summary>The group of Sprocket's the id <paramref name="id" /> names, as <see cref="SprocketGroup" /> gives it; Other where it names none.</summary>
        static Category GroupOf(string id)
        {
            if (string.IsNullOrEmpty(id))
                return Category.Other;

            var plain = id.Replace("_", "");
            foreach (Category category in Enum.GetValues(typeof(Category)))
            {
                var name = category.ToString();
                if (string.Equals(name, plain, StringComparison.OrdinalIgnoreCase) || string.Equals(name, "Behaviour", StringComparison.Ordinal) && plain == "behavior")
                    return category;
            }

            return Category.Other;
        }

        /// <summary><paramref name="unit" /> as a sentence says it after a number: a space before it, but none before a degree.</summary>
        static string Spaced(string unit)
        {
            if (string.IsNullOrEmpty(unit))
                return null;

            return unit.StartsWith("°", StringComparison.Ordinal) ? unit : " " + unit;
        }

        /// <summary>Has the mod do its action on <paramref name="block" /> with <paramref name="given" />, keeping in <paramref name="seen" /> whether it did.</summary>
        static void Ran(Action<IMyTerminalBlock, object[]> run, IMyTerminalBlock block, object[] given, ReaderMemory seen)
        {
            seen.Frame = 0;
            try
            {
                run(block, given);
                seen.Number = 1;
            }
            catch (Exception e)
            {
                // A narrow catch: the action is another mod's code, and its failing ends the run as the step's failure.
                GameLog.Say($"A mod's action on {block.CustomName} failed: {e.Message}");
                seen.Number = 0;
            }
        }

        /// <summary>The mod's action failing on <paramref name="block" />, which ends the run as a failed step, or nothing where it was done.</summary>
        static BlockTrouble Failed(IMyTerminalBlock block, object[] given, ReaderMemory seen)
        {
            return seen.Seen && seen.Number <= 0 ? BlockTrouble.Failure(Cause.ModFailed, "") : BlockTrouble.None;
        }

        static void Safely(Action act, Dictionary<string, object> member)
        {
            try
            {
                act();
            }
            catch (Exception e)
            {
                GameLog.Say($"A mod failed setting {Id(member)}: {e.Message}");
            }
        }

        /// <summary>Returns <paramref name="said" /> as a <typeparamref name="T" />, or <paramref name="otherwise" /> where it is another type or nothing.</summary>
        static T As<T>(object said, T otherwise) where T : struct
        {
            return said is T ? (T)said : otherwise;
        }

        static double Number(object read)
        {
            return read is double ? (double)read : read is float ? (float)read : read is long ? (long)read : read is int ? (int)read : 0.0;
        }

        static string Id(Dictionary<string, object> member) => ModWire.Part<string>(member, SprocketWire.Id) ?? "";

        static string Name(Dictionary<string, object> member)
        {
            var name = ModWire.Said(ModWire.Part<Func<string>>(member, SprocketWire.Named));
            return name.Length > 0 ? name : Id(member);
        }
    }
}
