using OpenRP.Framework.Features.Properties.Components;
using OpenRP.Framework.Features.Properties.Services;
using OpenRP.Framework.Shared.ServerEvents.Attributes;
using OpenRP.Framework.Shared.ServerEvents.Entities;
using OpenRP.Framework.Shared.ServerEvents.Entities.EventArgs;

namespace OpenRP.Framework.Features.Properties.Systems
{
    public class PropertyDoorInteractionServerSystem : IServerSystem
    {
        /// <summary>Y at a door goes through it, the same as /enter and /exit.</summary>
        [ServerEvent]
        public void OnPlayerInteracted(OnPlayerInteractedEventArgs args, IPropertyService propertyService)
        {
            PropertyDoor? door = args.Point.GetComponent<PropertyDoor>();
            if (door == null)
            {
                return;
            }

            propertyService.UseDoor(args.Player, door);
        }
    }
}
