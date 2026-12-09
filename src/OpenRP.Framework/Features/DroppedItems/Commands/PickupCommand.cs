using OpenRP.Framework.Features.Commands.Attributes;
using OpenRP.Framework.Features.DroppedItems.Services;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using System.Threading.Tasks;

namespace OpenRP.Framework.Features.DroppedItems.Commands
{
    public class PickupCommand : ISystem
    {
        [ServerCommand(PermissionGroups = new string[] { "Default" },
            Description = "Pickup a dropped item from the ground.",
            CommandGroups = new string[] { "Inventory" })]
        public async Task Pickup(Player player, IDroppedItemService droppedItemService)
        {
            await droppedItemService.PickupNearbyItem(player);
        }
    }
}
