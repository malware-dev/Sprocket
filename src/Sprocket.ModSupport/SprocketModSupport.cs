using System;

namespace Sprocket.ModSupport
{
    /// <summary>A mod's way to make its blocks work with Sprocket: one registration, made as the mod loads.</summary>
    /// <example>
    /// <code>
    /// _sprocket = SprocketModSupport.Register(new SprocketMod
    ///     {
    ///         Namespace = "malware.connector_exchange",
    ///         Name = "Malware's Connector Exchange",
    ///         Author = "Malware",
    ///     },
    ///     api =>
    ///     {
    ///         var connector = api.Block("MyObjectBuilder_ShipConnector").InGroup("Connector Exchange");
    ///         connector.Flag("is_exchanging", b => IsExchanging(b))
    ///                  .Named("exchanging", "Whether the connector is moving things right now.")
    ///                  .Reading("is exchanging", "is not exchanging");
    ///     });
    /// </code>
    /// </example>
    public static partial class SprocketModSupport
    {
        static readonly ISprocketWiring Wiring = new Key();

        /// <summary>
        /// Registers <paramref name="mod" /> with Sprocket: <paramref name="build" /> describes its blocks once Sprocket
        /// answers, whichever of the two loads first, and never runs in a world without Sprocket.
        /// </summary>
        /// <remarks>
        /// Called from the mod's session component's <c>LoadData</c> or later, never a constructor or static field; the result
        /// is disposed in <c>UnloadData</c>. A bad namespace or a missing name throws here; a mistake in what
        /// <paramref name="build" /> describes refuses the registration, logged under the mod's name.
        /// </remarks>
        public static IDisposable Register(SprocketMod mod, Action<SprocketModBuilder> build)
        {
            var registration = new SprocketRegistration(Wiring, mod, build);
            ((ISprocketRegistry)registration).Listen();
            return registration;
        }
    }
}
