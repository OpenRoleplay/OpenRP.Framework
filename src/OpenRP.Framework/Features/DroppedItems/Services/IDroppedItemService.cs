using OpenRP.Framework.Features.DroppedItems.Components;
using OpenRP.Framework.Features.Inventories.Components;
using OpenRP.Framework.Features.Items.Components;
using SampSharp.Entities.SAMP;
using System.Threading.Tasks;

namespace OpenRP.Framework.Features.DroppedItems.Services
{
    public interface IDroppedItemService
    {
        /// <summary>
        /// Puts every dropped item from the database back on the ground. Called once at startup.
        /// </summary>
        void LoadDroppedItems();

        /// <summary>
        /// Drops this amount of the inventory item on the ground below the player. False when it can't be dropped.
        /// </summary>
        Task<bool> DropItem(Player player, InventoryItem inventoryItem, uint amount);

        /// <summary>
        /// Puts one new item on the ground below the player, with its own weight when it has one. False when that fails.
        /// </summary>
        bool DropNewItem(Player player, Item item, uint? weightPerItemInGrams);

        /// <summary>
        /// Picks up the nearest dropped item the player is standing next to, if it fits in their inventory.
        /// </summary>
        Task PickupNearbyItem(Player player);

        /// <summary>
        /// Picks up this dropped item, if it fits in the player's inventory and nobody took it first.
        /// </summary>
        Task PickupItem(Player player, DroppedItem droppedItem);
    }
}
