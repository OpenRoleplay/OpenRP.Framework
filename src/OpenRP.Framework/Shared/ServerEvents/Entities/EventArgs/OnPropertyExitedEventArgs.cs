using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Shared.ServerEvents.Entities.EventArgs
{
    /// <summary>
    /// A player went through a door out of a property, and has just been moved. DoorId is the door they used.
    /// </summary>
    public class OnPropertyExitedEventArgs : ServerEventArgs
    {
        public required Player Player { get; init; }
        public required ulong PropertyId { get; init; }
        public required ulong DoorId { get; init; }
    }
}
