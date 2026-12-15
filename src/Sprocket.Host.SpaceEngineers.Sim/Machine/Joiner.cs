using System;
using Sprocket.Sim.Fakes;
using SpaceEngineers.Game.ModAPI;
using VRage.ObjectBuilders;
using MergeState = SpaceEngineers.Game.ModAPI.Ingame.MergeState;

namespace Sprocket.Sim.Machine;

/// <summary>A merge block on the rig, which a test merges and lets go as the game would, with nothing on the other side.</summary>
/// <remarks>Announces each change of its state through <c>MergeStateChanged</c>, as the game does.</remarks>
public sealed class Joiner : Fitting
{
    MergeState _state = MergeState.None;
    Action<IMyShipMergeBlock>? _changed;

    /// <summary>A merge block with nothing in reach, <paramref name="id" />, called <paramref name="name" />, of the block type <paramref name="type" /> and <paramref name="subtype" />, shown as <paramref name="display" />.</summary>
    public Joiner(long id, string name, MyObjectBuilderType type, string subtype, string display)
        : base(id, name, type, subtype, display)
    {
        var merge = Pretend.To<IMyShipMergeBlock>()
            .Gives("State", () => _state)
            .Gives("IsConnected", () => _state == MergeState.Locked)
            .Does("add_MergeStateChanged", handler => { _changed += (Action<IMyShipMergeBlock>)handler[0]; })
            .Does("remove_MergeStateChanged", handler => { _changed -= (Action<IMyShipMergeBlock>)handler[0]; });

        Fit(merge);
    }

    /// <summary>Puts the merge block in <paramref name="state" />, announcing the change as the game does.</summary>
    public void Merge(MergeState state)
    {
        if (_state == state)
            return;

        _state = state;
        _changed?.Invoke((IMyShipMergeBlock)Block);
    }
}
