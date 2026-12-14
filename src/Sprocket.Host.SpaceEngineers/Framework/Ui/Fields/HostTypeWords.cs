using Sprocket.Host.SpaceEngineers.Framework.Game.Blocks;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Host.SpaceEngineers.Framework.Text;
using System;
using System.Collections.Generic;

namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Fields
{
    /// <summary>How a player reads a host's type of choices a setting or a state holds, and which of them a new one may hold.</summary>
    public static class HostTypeWords
    {
        /// <summary>
        /// How a player reads <paramref name="fullName" />, a host's type of choices such as <c>sprocket.door_status</c>: Sprocket's own
        /// by its word in <paramref name="texts" />, any other by its id with its underscores as spaces.
        /// </summary>
        public static string Said(Texts texts, string fullName)
        {
            var type = HostNamespaces.FindType(fullName);
            if (type == ChoiceTypes.DoorStatus) return texts.HostTypeDoorStatus;
            if (type == ChoiceTypes.PistonStatus) return texts.HostTypePistonStatus;
            if (type == ChoiceTypes.LockStatus) return texts.HostTypeLockStatus;
            if (type == ChoiceTypes.MergeStatus) return texts.HostTypeMergeStatus;
            if (type == ChoiceTypes.JumpStatus) return texts.HostTypeJumpStatus;
            if (type == ChoiceTypes.LinkStatus) return texts.HostTypeLinkStatus;
            if (type == ChoiceTypes.RoomStatus) return texts.HostTypeRoomStatus;
            if (type == ChoiceTypes.DrillMode) return texts.HostTypeDrillMode;
            if (type == ChoiceTypes.AssemblerMode) return texts.HostTypeAssemblerMode;
            if (type == ChoiceTypes.ScreenContent) return texts.HostTypeScreenContent;
            if (type == ChoiceTypes.Alignment) return texts.HostTypeAlignment;
            if (type == ChoiceTypes.PlantGrowth) return texts.HostTypePlantGrowth;

            return fullName.Substring(fullName.LastIndexOf('.') + 1).Replace('_', ' ');
        }

        /// <summary>
        /// The host's types of choices a new setting or state may be made to hold, by full name, in the order <see cref="Said" />
        /// words them: every one the host's namespaces provide.
        /// </summary>
        public static List<string> Offered(Texts texts)
        {
            var offered = new List<string>();
            foreach (var type in HostNamespaces.AllTypes)
                offered.Add(HostNamespaces.FullName(type));

            offered.Sort((a, b) => string.Compare(Said(texts, a), Said(texts, b), StringComparison.CurrentCultureIgnoreCase));
            return offered;
        }

        /// <summary>The choices of the host's type <paramref name="fullName" /> as a field shows them, in order, each as a player reads it.</summary>
        public static List<string> Choices(string fullName)
        {
            var words = new List<string>();
            var type = HostNamespaces.FindType(fullName);
            for (var i = 0; type != null && i < type.Choices.Length; i++)
                words.Add(type.Shown(i));
            return words;
        }

        /// <summary>Whether <paramref name="type" />, held by a setting or a state, is a host's type of choices.</summary>
        public static bool Is(string type) => AutomationSystem.IsHostType(type);
    }
}
