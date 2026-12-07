using System.Collections.Generic;

namespace Sprocket.Host.SpaceEngineers.Framework.Model
{
    /// <summary>How a list of a system's things stands on its screen: their order, the category each is under, and the categories with none.</summary>
    public sealed class Arrangement
    {
        /// <summary>Every one of the list, in its order.</summary>
        public List<ICategorized> Order { get; } = new List<ICategorized>();

        /// <summary>The category each of <see cref="Order" /> is under, at the same place, empty for none.</summary>
        public List<string> Placed { get; } = new List<string>();

        /// <summary>The group each of <see cref="Order" /> is in, at the same place, empty for none or where it cannot be in one.</summary>
        public List<string> Held { get; } = new List<string>();

        /// <summary>The categories with nothing under them.</summary>
        public List<EmptyCategory> Empty { get; } = new List<EmptyCategory>();

        /// <summary>The groups the list declares, or null where its things are never in one.</summary>
        public List<SequenceGroup> Groups { get; private set; }

        /// <summary>How <paramref name="list" /> stands now.</summary>
        public static Arrangement Of(ICategorizedList list)
        {
            var arrangement = new Arrangement();
            var items = list.Items;
            for (var i = 0; i < items.Count; i++)
            {
                arrangement.Order.Add(items[i]);
                arrangement.Placed.Add(items[i].Category);
                arrangement.Held.Add(HeldOf(items[i]));
            }

            arrangement.Empty.AddRange(list.Empty);
            if (list.Groups != null)
                arrangement.Groups = new List<SequenceGroup>(list.Groups);

            return arrangement;
        }

        /// <summary>An arrangement of nothing yet, declaring the groups <paramref name="list" /> declares.</summary>
        public static Arrangement Blank(ICategorizedList list)
        {
            var arrangement = new Arrangement();
            if (list.Groups != null)
                arrangement.Groups = new List<SequenceGroup>(list.Groups);

            return arrangement;
        }

        /// <summary>The group <paramref name="item" /> is in, or empty for none or where it cannot be in one.</summary>
        public static string HeldOf(ICategorized item)
        {
            var grouped = item as IGrouped;
            return grouped != null ? grouped.Group : "";
        }

        /// <summary>How the group called <paramref name="name" /> runs its sequences, or <see cref="GroupMode.None" /> where there is no such group.</summary>
        public GroupMode ModeOf(string name)
        {
            if (Groups == null)
                return GroupMode.None;

            foreach (var group in Groups)
            {
                if (group.Name == name)
                    return group.Mode;
            }

            return GroupMode.None;
        }

        /// <summary>Has the group called <paramref name="name" /> run its sequences as <paramref name="mode" /> says, declaring it where it is new; none removes it.</summary>
        public void Declare(string name, GroupMode mode)
        {
            if (Groups == null)
                return;

            Groups.RemoveAll(group => group.Name == name);
            if (mode != GroupMode.None)
                Groups.Add(new SequenceGroup(name, mode));
        }

        /// <summary>Stands <paramref name="list" /> as this says; a group none of its things is in is not kept.</summary>
        public void Put(ICategorizedList list)
        {
            list.Arrange(Order);
            for (var i = 0; i < Order.Count; i++)
            {
                Order[i].Category = Placed[i];
                var grouped = Order[i] as IGrouped;
                if (grouped != null)
                    grouped.Group = Held[i];
            }

            var empty = list.Empty;
            empty.Clear();
            for (var i = 0; i < Empty.Count; i++)
                empty.Add(Empty[i]);

            var groups = list.Groups;
            if (groups == null || Groups == null)
                return;

            groups.Clear();
            foreach (var group in Groups)
            {
                if (Held.Contains(group.Name))
                    groups.Add(group);
            }
        }

        /// <summary>Whether <paramref name="list" /> stands as this says.</summary>
        public bool Matches(ICategorizedList list)
        {
            return Same(Of(list));
        }

        /// <summary>Whether <paramref name="other" /> stands the same things the same way.</summary>
        public bool Same(Arrangement other)
        {
            if (other.Order.Count != Order.Count || other.Empty.Count != Empty.Count)
                return false;

            for (var i = 0; i < Order.Count; i++)
            {
                if (other.Order[i] != Order[i] || other.Placed[i] != Placed[i] || other.Held[i] != Held[i])
                    return false;
            }

            for (var i = 0; i < Empty.Count; i++)
            {
                if (other.Empty[i] != Empty[i])
                    return false;
            }

            if (Groups == null || other.Groups == null)
                return Groups == other.Groups;

            if (other.Groups.Count != Groups.Count)
                return false;

            for (var i = 0; i < Groups.Count; i++)
            {
                if (other.Groups[i].Name != Groups[i].Name || other.Groups[i].Mode != Groups[i].Mode)
                    return false;
            }

            return true;
        }
    }
}
