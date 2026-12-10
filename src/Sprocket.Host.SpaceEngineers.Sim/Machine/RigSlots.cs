using Sprocket.Host.SpaceEngineers.Framework.Game.Blocks;
using Sprocket.Host.SpaceEngineers.Framework.Game.Members;
using Sprocket.Host.SpaceEngineers.Framework.Game.Wiring;
using Sprocket.Host.SpaceEngineers.Framework.Model;
using Sprocket.Sim.Fakes;
using System;
using System.Collections.Generic;
using Sandbox.ModAPI;
using VRage.Game.ModAPI;
using TerminalActionParameter = Sandbox.ModAPI.Ingame.TerminalActionParameter;

namespace Sprocket.Sim.Machine;

/// <summary>
/// The rig's toolbars, as the mod reads and writes them.
/// </summary>
/// <remarks>
/// The game's own conveniences for this cannot be answered by anything but the game: they reach past
/// <c>IMyToolbar</c> into its concrete item classes, so a fake toolbar is written to and then reads
/// back nothing at all - silently, which is the worst way for it to fail. This answers the same calls
/// over the rig's own slots instead.
/// </remarks>
public sealed class RigSlots : ISlots
{
    readonly Rig _rig;

    /// <summary>The toolbars of the blocks on <paramref name="rig" />.</summary>
    public RigSlots(Rig rig)
    {
        _rig = rig;
    }

    /// <inheritdoc />
    public IMyToolbar Of(IMyTerminalBlock block)
    {
        if (block == null)
            return null;

        // The rig knows which of its own blocks this is, which is the same question the game answers
        // by looking for a toolbar component on it.
        foreach (Fitting fitting in _rig.InWorld)
        {
            if (fitting.Block == block)
                return fitting.Toolbar;
        }

        return null;
    }

    /// <summary>The rig's blocks have one toolbar each, the first.</summary>
    public IMyToolbar Of(IMyTerminalBlock block, int index)
    {
        return index == 0 ? Of(block) : null;
    }

    /// <inheritdoc />
    public void Parameters(IMyToolbar toolbar, int slot, List<TerminalActionParameter> into)
    {
        var rigs = toolbar as Toolbar;
        if (rigs != null)
            rigs.Parameters(slot, into);
    }

    /// <inheritdoc />
    public bool Write(IMyToolbar toolbar, int slot, MyToolbarItemInfo item,
        List<TerminalActionParameter> parameters)
    {
        var rigs = toolbar as Toolbar;
        if (rigs == null)
            return false;

        // The parameters go with the item, which the game's own change builder only accepts through a
        // convenience method it alone can answer. Here they are one call.
        Toolbar.Changes changes = rigs.Changing();
        changes.Set(slot, item, parameters);
        return changes.Apply();
    }

    /// <inheritdoc />
    /// <remarks>A block's action as the rig offers it; the rig holds no groups or definitions, so those say their names.</remarks>
    public string Described(MyToolbarItemInfo item, out string picture)
    {
        picture = "";
        if (item.Kind == MyToolbarItemKind.GroupAction)
            return item.GroupName + ": " + item.ActionId;

        if (item.Kind != MyToolbarItemKind.BlockAction)
            return item.Kind == MyToolbarItemKind.Definition ? item.DefinitionId.SubtypeName : "";

        foreach (Fitting fitting in _rig.InWorld)
        {
            if (fitting.Block.EntityId != item.BlockEntityId)
                continue;

            picture = fitting.Block.BlockDefinition.TypeIdString + "/" + fitting.Block.BlockDefinition.SubtypeName;
            var offers = new List<Offer>();
            fitting.Offered(offers);
            foreach (var offer in offers)
            {
                if (offer.Id == item.ActionId)
                    return fitting.Name + ": " + offer.Text;
            }

            return fitting.Name + ": " + item.ActionId;
        }

        return item.ActionId ?? "";
    }

    /// <inheritdoc />
    public bool Offers(IMyTerminalBlock block, string actionId)
    {
        foreach (Fitting fitting in _rig.InWorld)
        {
            if (fitting.Block == block)
                return fitting.Offers(actionId);
        }

        return false;
    }

    /// <inheritdoc />
    public void Offered(IMyTerminalBlock block, List<Offer> into)
    {
        foreach (Fitting fitting in _rig.InWorld)
        {
            if (fitting.Block != block)
                continue;

            var from = into.Count;
            fitting.Offered(into);
            for (var i = from; i < into.Count; i++)
                into[i] = into[i].Shown(Shows(into[i].Id));

            return;
        }
    }

    /// <inheritdoc />
    public void Settable(IMyTerminalBlock block, List<Offer> into)
    {
        foreach (Fitting fitting in _rig.InWorld)
        {
            if (fitting.Block != block)
                continue;

            var from = into.Count;
            fitting.Carried(into);
            for (var i = from; i < into.Count; i++)
                into[i] = Ranged(into[i]).Shown(Shows(into[i].Id));

            return;
        }
    }

    /// <summary><paramref name="offer" /> with its bounds read off each made-up block, as the game reads a number's limits off each block.</summary>
    Offer Ranged(Offer offer)
    {
        if (offer.Sets != ValueKind.Real)
            return offer;

        var id = offer.Id;
        var ranged = new Offer(id, offer.Text, offer.Sets, "", "").Ranged(new BlockRange(block => Bound(block, id, true), block => Bound(block, id, false)));
        return offer.Unreadable ? ranged.Unread() : ranged;
    }

    /// <summary>The least, or the most where <paramref name="least" /> is false, the made-up block <paramref name="block" /> accepts for its value <paramref name="id" />.</summary>
    string Bound(IMyTerminalBlock block, string id, bool least)
    {
        foreach (Fitting fitting in _rig.InWorld)
        {
            if (fitting.Block == block)
                return fitting.Bound(id, least);
        }

        return "";
    }

    /// <summary>The test that tells whether a made-up block shows its value or action <paramref name="id" />, as the terminal asks a control.</summary>
    Func<IMyTerminalBlock, bool> Shows(string id)
    {
        return block =>
        {
            foreach (Fitting fitting in _rig.InWorld)
            {
                if (fitting.Block == block)
                    return !fitting.Hides(id);
            }

            return true;
        };
    }

    /// <inheritdoc />
    public bool Set(IMyTerminalBlock block, string propertyId, Literal value)
    {
        var entry = StandInLedger.Entering();
        try
        {
            foreach (Fitting fitting in _rig.InWorld)
            {
                if (fitting.Block == block)
                    return fitting.Set(propertyId, value);
            }

            return false;
        }
        finally
        {
            StandInLedger.Left(entry);
        }
    }

    /// <inheritdoc />
    public Gauge Gauge(IMyTerminalBlock block, string propertyId)
    {
        var entry = StandInLedger.Entering();
        try
        {
            foreach (Fitting fitting in _rig.InWorld)
            {
                if (fitting.Block == block)
                    return fitting.Gauge(propertyId);
            }

            return null;
        }
        finally
        {
            StandInLedger.Left(entry);
        }
    }

    /// <summary>
    /// A made-up block's action or value, made ready the way the game's are: each value built as the
    /// type it is taken as, which the fitting keeps for a test to look at when it is given.
    /// </summary>
    public BlockOrder Prepare(IMyTerminalBlock block, string id, ReachKind form, IList<Literal> arguments,
        IList<Primitive> types)
    {
        foreach (Fitting fitting in _rig.InWorld)
        {
            if (fitting.Block != block)
                continue;

            if (form == ReachKind.Value)
                return arguments == null || arguments.Count == 0 ? null : new Told(fitting, id, arguments, null, true);

            if (!fitting.Offers(id))
                return null;

            var handed = new List<object>();
            for (var i = 0; arguments != null && i < arguments.Count; i++)
            {
                var type = types == null || i >= types.Count ? Primitive.None : types[i];
                handed.Add(arguments[i].Native(type));
            }

            return new Told(fitting, id, arguments, handed, false);
        }

        return null;
    }

    sealed class Told : BlockOrder
    {
        readonly Fitting _fitting;
        readonly string _id;
        readonly IList<Literal> _values;
        readonly IList<object> _handed;
        readonly bool _sets;

        public Told(Fitting fitting, string id, IList<Literal> arguments, IList<object> handed, bool sets)
        {
            _fitting = fitting;
            _id = id;
            _values = arguments;
            _handed = handed;
            _sets = sets;
        }

        /// <inheritdoc />
        public override void Give()
        {
            var entry = StandInLedger.Entering();
            try
            {
                if (_sets)
                {
                    _fitting.Set(_id, _values[0]);
                    return;
                }

                _fitting.Handed = _handed;
                _fitting.Perform(_id, _values);
            }
            finally
            {
                StandInLedger.Left(entry);
            }
        }
    }

    /// <inheritdoc />
    public bool Perform(IMyTerminalBlock block, string actionId, IList<Literal> arguments)
    {
        var entry = StandInLedger.Entering();
        try
        {
            foreach (Fitting fitting in _rig.InWorld)
            {
                if (fitting.Block != block || !fitting.Offers(actionId))
                    continue;

                fitting.Perform(actionId, arguments);
                return true;
            }

            return false;
        }
        finally
        {
            StandInLedger.Left(entry);
        }
    }

    /// <summary>
    /// Whether the rig still has the block a slot names.
    /// </summary>
    /// <remarks>
    /// The rig is the whole world here, so removing a fitting is what the game does when a block is
    /// ground off, cut, or left behind on a grid that undocked - which is the case this answers.
    /// </remarks>
    public bool Exists(long entityId)
    {
        foreach (Fitting fitting in _rig.InWorld)
        {
            if (fitting.Block.EntityId == entityId)
                return true;
        }

        return _rig.HasGrid(entityId);
    }

    /// <inheritdoc />
    public bool Clear(IMyToolbar toolbar, int slot)
    {
        var rigs = toolbar as Toolbar;
        if (rigs == null)
            return false;

        Toolbar.Changes changes = rigs.Changing();
        changes.Clear(slot);
        return changes.Apply();
    }
}
