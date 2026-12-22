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
        // Each phone, radio or wallet is written to the database at once, on the main thread, so a huge amount would
        // stall the server.
        private const int MaxAmountOfLinkedItems = 20;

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

            if (IsPhoneOrRadioItem(item!))
            {
                GiveLinkedItems(admin, receiver, item!, amount);
                return;
            }

            Inventory inventory = receiver.GetPlayerCurrentlyPlayingAsCharacter().GetInventory()!;
            if (item!.IsItemInventory())
            {
                GiveItemsWithOwnInventory(admin, receiver, inventory, item, amount);
                return;
            }

            AddToInventory(inventory, item, (uint)amount);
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
        /// A wallet or other container gets its own empty inventory each, so it can hold money. Stops at the first one
        /// that doesn't fit, and only reports the ones that were given.
        /// </summary>
        private void GiveItemsWithOwnInventory(Player admin, Player receiver, Inventory inventory, Item item, int amount)
        {
            int givenAmount = 0;
            while (givenAmount < amount && _inventoryManager.AddItemWithOwnInventory(inventory, item))
            {
                givenAmount++;
            }

            if (givenAmount > 0)
            {
                SendItemGivenMessages(admin, receiver, item, givenAmount);
            }
            if (givenAmount < amount)
            {
                admin.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, $"Gave {givenAmount} of {amount}. The next {item.GetName()} doesn't fit in that player's inventory.");
            }
        }

        private static bool IsPhoneOrRadioItem(Item item)
        {
            return item.IsItemPhone() || item.IsItemRadio() || item.IsItemRadioEarpiece();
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

            string? linkedItemError = GetLinkedItemError(item, amount);
            if (linkedItemError != null)
                return linkedItemError;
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
        /// Why this phone, radio, earpiece or wallet can't be given like this, or null. Always null for other items.
        /// </summary>
        private static string? GetLinkedItemError(Item item, int amount)
        {
            int? standardItemId = GetStandardItemId(item);
            if (standardItemId.HasValue && item.GetId() != (ulong)standardItemId.Value)
                return $"{item.GetName()} can't be given. Use item id {standardItemId.Value} instead.";
            if ((standardItemId.HasValue || item.IsItemInventory()) && amount > MaxAmountOfLinkedItems)
                return $"You can give at most {MaxAmountOfLinkedItems}x {item.GetName()} at a time.";
            return null;
        }

        /// <summary>
        /// The only item id the phone and radio services can give for this kind of item, or null for other items.
        /// Without this check, asking for another phone model would silently give the standard one.
        /// </summary>
        private static int? GetStandardItemId(Item item)
        {
            if (item.IsItemPhone())
                return PhoneEditorService.PhoneItemId;
            if (item.IsItemRadio())
                return RadioEditorService.RadioItemId;
            return item.IsItemRadioEarpiece() ? RadioEditorService.EarpieceItemId : null;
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
