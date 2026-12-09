using OpenRP.Framework.Shared.InteractionPoints.Components;
using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Shared.ServerEvents.Entities.EventArgs
{
    /// <summary>
    /// A player pressed Y at an interaction point. The feature whose component is on the point's entity reacts, for
    /// example <c>args.Point.GetComponent&lt;Atm&gt;()</c>.
    /// </summary>
    public class OnPlayerInteractedEventArgs : ServerEventArgs
    {
        public required Player Player { get; init; }
        public required InteractionPoint Point { get; init; }
    }
}
