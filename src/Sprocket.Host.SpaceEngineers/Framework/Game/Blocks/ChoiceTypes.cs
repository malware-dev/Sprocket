using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using System.Collections.Generic;

namespace Sprocket.Host.SpaceEngineers.Framework.Game.Blocks
{
    /// <summary>Every type of choices this host provides, each in one of its namespaces.</summary>
    public static class ChoiceTypes
    {
        /// <summary>A door's status.</summary>
        public static readonly ChoiceType DoorStatus = new ChoiceType(BlockKinds.Own, "door_status", "open", "closed", "opening", "closing");

        /// <summary>A piston's status.</summary>
        public static readonly ChoiceType PistonStatus = new ChoiceType(BlockKinds.Own, "piston_status", "extended", "retracted", "extending", "retracting", "stopped");

        /// <summary>Whether a connector or a landing gear is locked.</summary>
        public static readonly ChoiceType LockStatus = new ChoiceType(BlockKinds.Own, "lock_status", "unlocked", "ready-to-lock", "locked");

        /// <summary>A merge block's status.</summary>
        public static readonly ChoiceType MergeStatus = new ChoiceType(BlockKinds.Own, "merge_status", "merged", "ready-to-merge", "nothing-in-reach", "not-working");

        /// <summary>A jump drive's status.</summary>
        public static readonly ChoiceType JumpStatus = new ChoiceType(BlockKinds.Own, "jump_status", "charging", "ready", "jumping");

        /// <summary>A laser antenna's link.</summary>
        public static readonly ChoiceType LinkStatus = new ChoiceType(BlockKinds.Own, "link_status", "idle", "turning", "searching", "connecting", "connected", "out-of-range");

        /// <summary>What an air vent is doing to its room.</summary>
        public static readonly ChoiceType RoomStatus = new ChoiceType(BlockKinds.Own, "room_status", "filling", "full", "emptying", "empty", "stopped");

        /// <summary>A drill's mode.</summary>
        public static readonly ChoiceType DrillMode = new ChoiceType(BlockKinds.Own, "drill_mode", "mining", "clearing-terrain");

        /// <summary>An assembler's mode.</summary>
        public static readonly ChoiceType AssemblerMode = new ChoiceType(BlockKinds.Own, "assembler_mode", "assembling", "disassembling");

        /// <summary>What a screen shows.</summary>
        public static readonly ChoiceType ScreenContent = new ChoiceType(BlockKinds.Own, "screen_content", "nothing", "text and images", "app");

        /// <summary>How a screen's text is aligned.</summary>
        public static readonly ChoiceType Alignment = new ChoiceType(BlockKinds.Own, "alignment", "left", "center", "right");

        /// <summary>Whether a piston move's speed is each piston's or all of theirs together.</summary>
        public static readonly ChoiceType SpeedSplit = new ChoiceType(BlockKinds.Own, "speed_split", "each", "total");

        /// <summary>What a step that is stuck does: hold until it can finish, or move on.</summary>
        /// <remarks>The order is persisted: a program may write a choice as its position.</remarks>
        public static readonly ChoiceType WhenStuck = new ChoiceType(BlockKinds.Own, "when_stuck", Vent.Hold, Vent.MoveOn);

        /// <summary>What a step does where a block has no answer for a value it reads: stop there, or wait for one.</summary>
        /// <remarks>The order is persisted: a program may write a choice as its position.</remarks>
        public static readonly ChoiceType NoAnswer = new ChoiceType(BlockKinds.Own, "no_answer", OwnValue.StopsWithNoAnswer, OwnValue.WaitsForAnswer);

        /// <summary>How far a farm plot's plant has come: none planted, growing, ready to harvest, or dead.</summary>
        /// <remarks>The order is persisted: a program may write a choice as its position.</remarks>
        public static readonly ChoiceType PlantGrowth = new ChoiceType(BlockKinds.Own, "plant_growth", "empty", "growing", "ready", "dead");

        // Every type, for finding one by its name; an immutable table read where a program names a type.
        static readonly ChoiceType[] All =
        {
            DoorStatus, PistonStatus, LockStatus, MergeStatus, JumpStatus, LinkStatus, RoomStatus, DrillMode, AssemblerMode,
            ScreenContent, Alignment, SpeedSplit, WhenStuck, NoAnswer, PlantGrowth
        };

        // The types a setting or a state may hold: what blocks are and do. How Sprocket's own steps behave, such as WhenStuck,
        // is chosen in the step and stored nowhere else.
        static readonly ChoiceType[] Held =
        {
            DoorStatus, PistonStatus, LockStatus, MergeStatus, JumpStatus, LinkStatus, RoomStatus, DrillMode, AssemblerMode,
            ScreenContent, Alignment, PlantGrowth
        };

        /// <summary>Every type of choices this host provides of its own for a setting or a state to hold.</summary>
        public static IEnumerable<ChoiceType> Every => Held;

        /// <summary>The one type that has the choice <paramref name="choice" />, or null where none or more than one has it.</summary>
        public static ChoiceType Having(string choice)
        {
            ChoiceType having = null;
            foreach (var type in All)
            {
                if (!type.Has(choice))
                    continue;

                if (having != null)
                    return null;

                having = type;
            }

            return having;
        }

        /// <summary>The one type called <paramref name="id" /> in any of the host's namespaces, or null where none or more than one is.</summary>
        public static ChoiceType Named(string id)
        {
            ChoiceType named = null;
            foreach (var type in All)
            {
                if (type.Id != id)
                    continue;

                if (named != null)
                    return null;

                named = type;
            }

            return named;
        }

        /// <summary>The type called <paramref name="id" /> in the host's namespace <paramref name="space" />, or null where it has none.</summary>
        public static ChoiceType Named(string space, string id)
        {
            foreach (var type in All)
            {
                if (type.Namespace == space && type.Id == id)
                    return type;
            }

            return null;
        }

        /// <summary>Adds to <paramref name="spellings" /> each type called <paramref name="id" />, qualified by its namespace.</summary>
        public static void Spellings(string id, IList<string> spellings)
        {
            foreach (var type in All)
            {
                if (type.Id == id)
                    spellings.Add($"{type.Namespace}.{type.Id}");
            }
        }
    }
}
