using Sprocket.Host.SpaceEngineers.Framework.Model;
using System.Collections.Generic;

namespace Sprocket.Host.SpaceEngineers.Framework.Running
{
    /// <summary>The blocks a reading in an expression reads, for the values it was given, kept for as long as those blocks and values stand.</summary>
    public sealed class HeldReading
    {
        /// <summary>A reading given <paramref name="given" />, each setting in it already replaced by what the installation gives.</summary>
        public HeldReading(IList<Literal> given)
        {
            Given = new List<Literal>(given);
        }

        /// <summary>The values the reading was given, each setting replaced by what the installation gives.</summary>
        public List<Literal> Given { get; }

        /// <summary>What reads each block, one for each facet a block's slot holds.</summary>
        public List<Probe> Probes { get; } = new List<Probe>();

        /// <summary>Whether <paramref name="arguments" />, settled through <paramref name="instance" />, are the values these blocks were read for.</summary>
        /// <remarks>Asked each time the reading is worked out, so it allocates nothing.</remarks>
        public bool Takes(SystemInstance instance, IList<Literal> arguments)
        {
            if (arguments.Count != Given.Count)
                return false;

            for (var i = 0; i < arguments.Count; i++)
            {
                Literal settled;
                if (!SystemInstance.Settled(instance, arguments[i], out settled))
                    settled = arguments[i];

                var held = Given[i];
                if (settled.Kind != held.Kind || settled.Value.Bits != held.Value.Bits || settled.Text != held.Text)
                    return false;
            }

            return true;
        }
    }
}
