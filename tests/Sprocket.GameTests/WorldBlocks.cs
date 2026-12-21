using System.Collections.Generic;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using Sandbox.ModAPI;

namespace Sprocket.GameTests
{
    /// <summary>The terminal blocks of the world, by name, for a test of a world loaded from a save.</summary>
    public static class WorldBlocks
    {
        /// <summary>Every terminal block in the world, by its name.</summary>
        public static Dictionary<string, IMyTerminalBlock> Named()
        {
            var named = new Dictionary<string, IMyTerminalBlock>();
            var grids = new HashSet<IMyEntity>();
            MyAPIGateway.Entities.GetEntities(grids, entity => entity is IMyCubeGrid);
            var blocks = new List<IMySlimBlock>();
            foreach (IMyCubeGrid grid in grids)
            {
                blocks.Clear();
                grid.GetBlocks(blocks, slim => slim.FatBlock is IMyTerminalBlock);
                foreach (var slim in blocks)
                {
                    var block = (IMyTerminalBlock)slim.FatBlock;
                    named[block.CustomName] = block;
                }
            }

            return named;
        }

        /// <summary>The block called <paramref name="name" /> in <paramref name="named" />, as a <typeparamref name="T" />, or null.</summary>
        public static T Block<T>(Dictionary<string, IMyTerminalBlock> named, string name) where T : class
        {
            IMyTerminalBlock block;
            return named.TryGetValue(name, out block) ? block as T : null;
        }
    }
}
