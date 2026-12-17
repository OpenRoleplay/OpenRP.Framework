using OpenRP.Framework.Features.Properties.Components;
using OpenRP.Framework.Features.Properties.Services;
using OpenRP.Framework.Shared.ServerEvents.Attributes;
using OpenRP.Framework.Shared.ServerEvents.Entities;
using OpenRP.Framework.Shared.ServerEvents.Entities.EventArgs;

using System.Threading.Tasks;

namespace OpenRP.Framework.Features.Properties.Systems
{
    public class PropertyDoorInteractionServerSystem : IServerSystem
    {
        /// <summary>Y at a door goes through it, the same as /enter and /exit.</summary>
        [ServerEvent]
        public Task OnPlayerInteracted(OnPlayerInteractedEventArgs args, IPropertyService propertyService)
        {
            PropertyDoor? door = args.Point.GetComponent<PropertyDoor>();
            if (door == null)
            {
                return Task.CompletedTask;
            }

            return propertyService.UseDoor(args.Player, door);
        }
    }
}
