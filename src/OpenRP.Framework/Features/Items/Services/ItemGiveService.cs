using OpenRP.Framework.Features.Inventories.Components;
using OpenRP.Framework.Features.Inventories.Services;
using OpenRP.Framework.Features.Items.Components;
using OpenRP.Framework.Features.Phones.Services;
using OpenRP.Framework.Features.Players.Extensions;
using OpenRP.Framework.Features.Radios.Services;
using OpenRP.Framework.Shared.Chat.Enums;
using OpenRP.Framework.Shared.Chat.Extensions;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using System.Linq;

namespace OpenRP.Framework.Features.Items.Services
{
    public class ItemGiveService : IItemGiveService
    {
        private const string VehicleKeyRefusal = "A vehicle key needs a vehicle. Use the Give key row in the vehicle editor (/editvehicle) instead.";

        private readonly IEntityManager _entityManager;
        private readonly IInventoryManager _inventoryManager;
        private readonly IPhoneEditorService _phoneEditorService;
        private readonly IRadioEditorService _radioEditorService;

        public ItemGiveService(IEntityManager entityManager, IInventoryManager inventoryManager,
            IPhoneEditorService phoneEditorService, IRadioEditorService radioEditorService)
        {
            _entityManager = entityManager;
            _inventoryManager = inventoryManager;
            _phoneEditorService = phoneEditorService;
            _radioEditorService = radioEditorService;
        }

        public void GiveItem(Player admin, Player receiver, int itemId, int amount)
        {
            Item? item = FindItem(itemId);
            string? error = GetGiveItemError(receiver, item, itemId, amount);
            if (error != null)
            {
                admin.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, error);
                return;
            }

            if (item!.IsItemPhone() || item.IsItemRadio() || item.IsItemRadioEarpiece())
            {
                GiveLinkedItems(admin, receiver, item, amount);
                return;
            }

            Inventory inventory = receiver.GetPlayerCurrentlyPlayingAsCharacter().GetInventory()!;
            if (item.IsItemInventory())
            {
                AddItemsWithOwnInventory(inventory, item, (uint)amount);
            }
            else
            {
                AddToInventory(inventory, item, (uint)amount);
            }
            SendItemGivenMessages(admin, receiver, item, amount);
        }

        /// <summary>
        /// Phones and radios need a phone or radio behind the item, so they come from the same services as /givephone,
        /// /giveradio and /giveearpiece, one at a time, with their messages. Stops at the first one that fails.
        /// </summary>
        private void GiveLinkedItems(Player admin, Player receiver, Item item, int amount)
        {
            for (int i = 0; i < amount; i++)
            {
                string? error = GiveLinkedItem(admin, receiver, item);
                if (error != null)
                {
                    admin.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, i == 0 ? error : $"Gave {i} of {amount}. {error}");
                    return;
                }
            }
        }

        private string? GiveLinkedItem(Player admin, Player receiver, Item item)
        {
            if (item.IsItemPhone())
                return _phoneEditorService.GivePhoneFromAdmin(admin, receiver);
            if (item.IsItemRadio())
                return _radioEditorService.GiveRadioFromAdmin(admin, receiver);
            return _radioEditorService.GiveEarpieceFromAdmin(admin, receiver);
        }

        /// <summary>
        /// A wallet or other container gets its own empty inventory each, so it can hold money.
        /// </summary>
        private void AddItemsWithOwnInventory(Inventory inventory, Item item, uint amount)
        {
            for (uint i = 0; i < amount; i++)
            {
                _inventoryManager.AddItemWithOwnInventory(inventory, item);
            }
        }

        private Item? FindItem(int itemId)
        {
            return itemId < 1 ? null : _entityManager.GetComponents<Item>().FirstOrDefault(item => item.GetId() == (ulong)itemId);
        }

        private static string? GetGiveItemError(Player receiver, Item? item, int itemId, int amount)
        {
            if (amount < 1)
                return "The amount must be at least 1.";
            if (item == null)
                return $"There is no item with id {itemId}.";
            if (item.IsItemVehicleKey())
                return VehicleKeyRefusal;
            if (!receiver.IsPlayerPlayingAsCharacter())
                return "That player is not playing as a character.";

            Inventory? inventory = receiver.GetPlayerCurrentlyPlayingAsCharacter().GetInventory();
            if (inventory == null)
                return "That player's inventory is not loaded yet.";
            if (!inventory.DoesItemFit(item, (uint)amount))
                return $"{amount}x {item.GetName()} doesn't fit in that player's inventory.";
            return null;
        }

        /// <summary>
        /// Items that don't stack each get their own row, so every rod wears out by itself.
        /// </summary>
        private static void AddToInventory(Inventory inventory, Item item, uint amount)
        {
            if (item.IsStackable())
            {
                inventory.AddItem(item, amount);
                return;
            }

            for (uint i = 0; i < amount; i++)
            {
                inventory.AddItem(item, 1);
            }
        }

        private static void SendItemGivenMessages(Player admin, Player receiver, Item item, int amount)
        {
            string characterName = receiver.GetPlayerCurrentlyPlayingAsCharacter().GetName();
            admin.SendPlayerInfoMessage(PlayerInfoMessageType.INFO, $"You gave {amount}x {item.GetName()} to {characterName}.");
            if (receiver.Entity != admin.Entity)
            {
                receiver.SendPlayerInfoMessage(PlayerInfoMessageType.INFO, $"An admin gave you {amount}x {item.GetName()}.");
            }
        }
    }
}
