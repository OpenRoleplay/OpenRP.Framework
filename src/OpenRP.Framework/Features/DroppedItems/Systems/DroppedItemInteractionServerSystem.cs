using OpenRP.Framework.Features.DroppedItems.Components;
using OpenRP.Framework.Features.DroppedItems.Services;
using OpenRP.Framework.Shared.ServerEvents.Attributes;
using OpenRP.Framework.Shared.ServerEvents.Entities;
using OpenRP.Framework.Shared.ServerEvents.Entities.EventArgs;
using System.Threading.Tasks;

namespace OpenRP.Framework.Features.DroppedItems.Systems
{
    public class DroppedItemInteractionServerSystem : IServerSystem
    {
        /// <summary>Y at a dropped item picks it up, the same as /pickup.</summary>
        [ServerEvent]
        public async Task OnPlayerInteracted(OnPlayerInteractedEventArgs args, IDroppedItemService droppedItemService)
        {
            DroppedItem? droppedItem = args.Point.GetComponent<DroppedItem>();
            if (droppedItem == null)
            {
                return;
            }

            await droppedItemService.PickupItem(args.Player, droppedItem);
        }
    }
}
