namespace Sprocket.Host.SpaceEngineers.Framework.Ui.Parts
{
    /// <summary>What the link at the end of a part of a sentence asks, which its tip says.</summary>
    public enum SourceQuestion
    {
        /// <summary>Where a value comes from: its own value, a setting, a state or an expression.</summary>
        Value,

        /// <summary>What an if or a when checks: blocks, a slot, a state or an expression.</summary>
        Condition,

        /// <summary>Where the blocks of a step come from: blocks selected, or a slot the logic system has.</summary>
        Blocks
    }
}
