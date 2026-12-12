namespace Sprocket.Host.SpaceEngineers.Framework.Running
{
    /// <summary>Why a run that was asked for did not start.</summary>
    /// <remarks>Stored by number in the world's memory: a number is never changed or given to another value.</remarks>
    public enum RunRefusal
    {
        /// <summary>No reason is known, such as for a count read from a save that holds none.</summary>
        Unknown = 0,

        /// <summary>A run of it is already under way.</summary>
        Busy = 1,

        /// <summary>The block Sprocket runs on is unpowered or switched off.</summary>
        Unpowered = 2,

        /// <summary>Its logic system is switched off.</summary>
        SystemOff = 3,

        /// <summary>A slot it needs is empty.</summary>
        EmptySlot = 4,

        /// <summary>Another sequence with the same <c>exclusive</c> id is running in the same instance.</summary>
        Held = 5,

        /// <summary>One of its steps needs a namespace the host lacks.</summary>
        Uninstalled = 6,

        /// <summary>Its installation is switched off, in a logic system switched on.</summary>
        InstallationOff = 7
    }
}
