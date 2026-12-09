using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OpenRP.Framework.Database;
using OpenRP.Framework.Database.Models;
using OpenRP.Framework.Features.Characters.Components;
using OpenRP.Framework.Features.DroppedItems.Components;
using OpenRP.Framework.Features.DroppedItems.Entities;
using OpenRP.Framework.Features.Inventories.Components;
using OpenRP.Framework.Features.Inventories.Entities;
using OpenRP.Framework.Features.Inventories.Helpers;
using OpenRP.Framework.Features.Items.Components;
using OpenRP.Framework.Features.Items.Entities;
using OpenRP.Framework.Features.Players.Extensions;
using OpenRP.Framework.Shared.Chat.Enums;
using OpenRP.Framework.Shared.Chat.Extensions;
using OpenRP.Framework.Shared.InteractionPoints.Entities;
using OpenRP.Framework.Shared.InteractionPoints.Services;
using OpenRP.Framework.Shared.ServerEvents.Entities.EventArgs;
using OpenRP.Framework.Shared.ServerEvents.Services;
using OpenRP.OpenMp.Streamer;
using SampSharp.ColAndreas.Entities.Services;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OpenRP.Framework.Features.DroppedItems.Services
{
    public class DroppedItemService : IDroppedItemService
    {
        // Dropped items are inventory items in this inventory (see InventoryModelDefaultData).
        private const ulong WorldInventoryId = 1;
        private const int DefaultDropModelId = 1575;
        private const float LabelHeightAboveItem = 0.25f;
        private const float LabelDrawDistance = 1.5f;
        private const float PickupRange = 1.5f;
        private const string PickupCommand = "/pickup";
        private const float GroundRayCastEndZ = -100f;

        private readonly BaseDataContext _dataContext;
        private readonly IEntityManager _entityManager;
        private readonly IStreamerService _streamerService;
        private readonly IInteractionPointService _interactionPointService;
        private readonly IColAndreasService _colAndreasService;
        private readonly IServerEventAggregator _serverEventAggregator;
        private readonly ILogger<DroppedItemService> _logger;

        public DroppedItemService(BaseDataContext dataContext, IEntityManager entityManager, IStreamerService streamerService, IInteractionPointService interactionPointService,
            IColAndreasService colAndreasService, IServerEventAggregator serverEventAggregator, ILogger<DroppedItemService> logger)
        {
            _interactionPointService = interactionPointService;
            _dataContext = dataContext;
            _entityManager = entityManager;
            _streamerService = streamerService;
            _colAndreasService = colAndreasService;
            _serverEventAggregator = serverEventAggregator;
            _logger = logger;
        }

        public void LoadDroppedItems()
        {
            List<DroppedInventoryItemModel> droppedItemModels = _dataContext.DroppedInventoryItems
                .Include(droppedItem => droppedItem.InventoryItem)
                    .ThenInclude(inventoryItem => inventoryItem.Item)
                .AsNoTracking()
                .ToList();

            foreach (DroppedInventoryItemModel droppedItemModel in droppedItemModels)
            {
                CreateDroppedItemEntity(droppedItemModel, droppedItemModel.InventoryItem.Item);
            }
            _logger.LogInformation("Loaded {Count} dropped items.", droppedItemModels.Count);
        }

        public async Task<bool> DropItem(Player player, InventoryItem inventoryItem, uint amount)
        {
            try
            {
                Item item = inventoryItem.GetItem();
                if (amount == 0 || !inventoryItem.HasAmount(amount) || !item.IsDroppable())
                {
                    return false;
                }

                (Vector3 position, Vector3 rotation) = GetDropPosition(player);
                DroppedInventoryItemModel droppedItemModel = CreateWorldItem(inventoryItem, amount, position, rotation);
                AddWorldItemComponent(droppedItemModel.InventoryItem);
                RemoveFromInventory(inventoryItem, amount);
                CreateDroppedItemEntity(droppedItemModel, item.GetRawItemModel());

                player.SendPlayerInfoMessage(PlayerInfoMessageType.INFO, $"You have dropped {amount}x {item.GetName()}.");
                await PublishCashUpdateIfCurrency(player, item);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to drop an item.");
                return false;
            }
        }

        public bool DropNewItem(Player player, Item item, uint? weightPerItemInGrams)
        {
            try
            {
                (Vector3 position, Vector3 rotation) = GetDropPosition(player);
                ItemModel itemModel = item.GetRawItemModel();
                DroppedInventoryItemModel droppedItemModel = SaveWorldItem(new InventoryItemModel
                {
                    ItemId = item.GetId(),
                    Amount = 1,
                    UsesRemaining = itemModel.MaxUses,
                    KeepOnDeath = itemModel.KeepOnDeath,
                    CanDrop = itemModel.CanDrop,
                    CanDestroy = itemModel.CanDestroy,
                    Weight = weightPerItemInGrams,
                    InventoryId = WorldInventoryId,
                }, position, rotation);
                AddWorldItemComponent(droppedItemModel.InventoryItem);
                CreateDroppedItemEntity(droppedItemModel, itemModel);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to drop a new {ItemName}.", item.GetName());
                return false;
            }
        }

        public async Task PickupNearbyItem(Player player)
        {
            DroppedItem? droppedItem = GetNearbyDroppedItem(player);
            if (droppedItem == null)
            {
                player.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, "You are not near any dropped items!");
                return;
            }

            await PickupItem(player, droppedItem);
        }

        public async Task PickupItem(Player player, DroppedItem droppedItem)
        {
            try
            {
                if (!droppedItem.IsComponentAlive)
                {
                    player.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, "Someone else already picked this up.");
                    return;
                }

                Item? item = GetItem(droppedItem);
                Inventory? inventory = player.GetPlayerCurrentlyPlayingAsCharacter().GetInventory();
                uint amount = droppedItem.GetAmount();
                if (item == null || inventory == null || !DoesDroppedItemFit(droppedItem, item, inventory))
                {
                    player.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, "You don't have enough space in your inventory to pick this up!");
                    return;
                }

                // Claim the item before giving it: only one server can delete the row, so it can't be picked up twice.
                bool claimed = DeleteWorldItem(droppedItem.GetInventoryItemId());
                ItemAdditionalData? additionalData = droppedItem.GetAdditionalData();
                uint? weightPerItem = droppedItem.GetWeightPerItem();
                uint? usesRemaining = droppedItem.GetUsesRemaining();
                droppedItem.DestroyEntity();
                if (!claimed)
                {
                    player.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, "Someone else already picked this up.");
                    return;
                }

                if (!inventory.AddExistingItem(item, amount, usesRemaining, weightPerItem, additionalData))
                {
                    _logger.LogError("Picked up {Amount}x {ItemName}, but it didn't fit in the inventory, so it was lost.", amount, item.GetName());
                    player.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, "You don't have enough space in your inventory to pick this up!");
                    return;
                }

                player.SendPlayerInfoMessage(PlayerInfoMessageType.INFO, $"You have picked up {amount}x {item.GetName()}.");
                await PublishCashUpdateIfCurrency(player, item);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to pick up an item.");
            }
        }

        /// <summary>
        /// An item with its own weight, such as a fish, is checked by that weight instead of what the item normally weighs.
        /// </summary>
        private static bool DoesDroppedItemFit(DroppedItem droppedItem, Item item, Inventory inventory)
        {
            uint? weightPerItem = droppedItem.GetWeightPerItem();
            return weightPerItem.HasValue
                ? inventory.DoesWeightFit(weightPerItem.Value * droppedItem.GetAmount())
                : inventory.DoesItemFit(item, droppedItem.GetAmount());
        }

        private DroppedItem? GetNearbyDroppedItem(Player player)
        {
            return _interactionPointService.GetNearest<DroppedItem>(player);
        }

        private Item? GetItem(DroppedItem droppedItem)
        {
            return _entityManager.GetComponent<Item>(ItemEntities.GetItemId((int)droppedItem.GetItemId()));
        }

        /// <summary>
        /// The spot on the ground below the player, tilted to the slope when the ground is found.
        /// </summary>
        private (Vector3 Position, Vector3 Rotation) GetDropPosition(Player player)
        {
            Vector3 start = player.Position;
            Vector3 end = new Vector3(start.XY, GroundRayCastEndZ);
            if (_colAndreasService.RayCastLineAngle(start, end, out Vector3 hitPosition, out Vector3 hitRotation))
            {
                return (hitPosition, hitRotation);
            }
            float groundZ = _colAndreasService.FindZ_For2DCoord(start.XY, out float z) ? z : start.Z;
            return (new Vector3(start.XY, groundZ), Vector3.Zero);
        }

        /// <summary>
        /// Saves the dropped part as a new item in the world inventory, together with where it lies.
        /// </summary>
        private DroppedInventoryItemModel CreateWorldItem(InventoryItem inventoryItem, uint amount, Vector3 position, Vector3 rotation)
        {
            InventoryItemModel source = inventoryItem.GetRawInventoryItemModel();
            return SaveWorldItem(new InventoryItemModel
            {
                ItemId = source.ItemId,
                Amount = amount,
                UsesRemaining = source.UsesRemaining,
                KeepOnDeath = source.KeepOnDeath,
                CanDrop = source.CanDrop,
                CanDestroy = source.CanDestroy,
                Weight = source.Weight,
                InventoryId = WorldInventoryId,
                AdditionalData = GetAdditionalDataWithoutPersonalData(source.AdditionalData),
            }, position, rotation);
        }

        /// <summary>
        /// Saves the world item together with where it lies.
        /// </summary>
        private DroppedInventoryItemModel SaveWorldItem(InventoryItemModel worldItemModel, Vector3 position, Vector3 rotation)
        {
            DroppedInventoryItemModel droppedItemModel = new DroppedInventoryItemModel
            {
                PosX = position.X,
                PosY = position.Y,
                PosZ = position.Z,
                RotX = rotation.X,
                RotY = rotation.Y,
                RotZ = rotation.Z,
                InventoryItem = worldItemModel,
            };

            _dataContext.DroppedInventoryItems.Add(droppedItemModel);
            _dataContext.SaveChanges();
            DetachFromDataContext(droppedItemModel);
            return droppedItemModel;
        }

        private static string? GetAdditionalDataWithoutPersonalData(string? additionalData)
        {
            string cleaned = ItemAdditionalData.RemovePersonalizedData(ItemAdditionalData.Parse(additionalData)).ToString();
            return cleaned.Length == 0 ? null : cleaned;
        }

        private void DetachFromDataContext(DroppedInventoryItemModel droppedItemModel)
        {
            _dataContext.Entry(droppedItemModel).State = EntityState.Detached;
            _dataContext.Entry(droppedItemModel.InventoryItem).State = EntityState.Detached;

            // The world inventory item component keeps this model; it must not drag the dropped row along when saved.
            droppedItemModel.InventoryItem.DroppedInventoryItem = null;
        }

        /// <summary>
        /// Loads the new world item right away, so the inventory item manager sees it as already loaded.
        /// </summary>
        private void AddWorldItemComponent(InventoryItemModel worldItemModel)
        {
            EntityId worldInventoryEntityId = InventoryEntities.GetInventoryId((int)WorldInventoryId);
            EntityId worldItemEntityId = InventoryEntities.GetInventoryItemId((int)worldItemModel.Id);
            if (!_entityManager.Exists(worldInventoryEntityId) || _entityManager.Exists(worldItemEntityId))
            {
                return;
            }

            _entityManager.AddComponent<InventoryItem>(worldItemEntityId, worldInventoryEntityId, worldItemModel);
        }

        private static void RemoveFromInventory(InventoryItem inventoryItem, uint amount)
        {
            if (inventoryItem.GetAmount() <= amount)
            {
                inventoryItem.ProcessDeletion();
                return;
            }
            inventoryItem.Subtract(amount);
        }

        /// <summary>
        /// Removes the world item from the database (its dropped row is deleted with it) and from memory.
        /// Returns false when the row was already gone, because another server picked the item up.
        /// </summary>
        private bool DeleteWorldItem(ulong worldItemId)
        {
            int deletedRows = _dataContext.InventoryItems.Where(inventoryItem => inventoryItem.Id == worldItemId).ExecuteDelete();

            EntityId worldItemEntityId = InventoryEntities.GetInventoryItemId((int)worldItemId);
            if (_entityManager.Exists(worldItemEntityId))
            {
                _entityManager.Destroy(worldItemEntityId);
            }
            return deletedRows > 0;
        }

        private void CreateDroppedItemEntity(DroppedInventoryItemModel droppedItemModel, ItemModel itemModel)
        {
            EntityId droppedItemEntityId = DroppedItemEntities.GetDroppedItemId((int)droppedItemModel.Id);
            DroppedItem droppedItem = _entityManager.AddComponent<DroppedItem>(droppedItemEntityId, droppedItemModel);

            Vector3 position = droppedItem.GetPosition();
            _streamerService.CreateDynamicObject(itemModel.DropModelId ?? DefaultDropModelId, position, droppedItem.GetRotation(), parent: droppedItemEntityId);
            // Dropped items aren't saved per interior or virtual world, so their points are in every one, as their objects are.
            _interactionPointService.SetPoint(droppedItemEntityId, new InteractionPointOptions
            {
                Position = position,
                Range = PickupRange,
                Prompt = $"{droppedItem.GetAmount()}x {itemModel.Name}",
                CommandHint = PickupCommand,
                LabelColor = Color.WhiteSmoke,
                LabelDrawDistance = LabelDrawDistance,
                LabelTestLos = true,
                LabelOffset = new Vector3(0, 0, LabelHeightAboveItem),
            });
        }

        /// <summary>
        /// Money on the ground no longer counts, so the HUD money has to be refreshed.
        /// </summary>
        private async Task PublishCashUpdateIfCurrency(Player player, Item item)
        {
            Character character = player.GetPlayerCurrentlyPlayingAsCharacter();
            ulong? defaultCurrencyId = character.GetPreferences()?.GetDefaultCurrencyId();
            if (!item.IsItemCurrency() || defaultCurrencyId == null)
            {
                return;
            }

            await _serverEventAggregator.PublishAsync(new OnPlayerCashUpdateEventArgs
            {
                Player = player,
                CurrencyId = defaultCurrencyId.Value,
            });
        }
    }
}
