using Microsoft.Extensions.Logging;
using OpenRP.Framework.Database.Models;
using OpenRP.Framework.Features.Banking.Enums;
using OpenRP.Framework.Features.Banking.Services;
using OpenRP.Framework.Features.Characters.Components;
using OpenRP.Framework.Features.Currencies.Services;
using OpenRP.Framework.Features.FishMarkets.Components;
using OpenRP.Framework.Features.FishMarkets.Entities;
using OpenRP.Framework.Features.Fishing.Components;
using OpenRP.Framework.Features.Fishing.Services;
using OpenRP.Framework.Features.Inventories.Components;
using OpenRP.Framework.Features.Inventories.Services;
using OpenRP.Framework.Features.Jurisdictions.Components;
using OpenRP.Framework.Features.Jurisdictions.Services;
using OpenRP.Framework.Features.Permissions.Components;
using OpenRP.Framework.Features.Players.Extensions;
using OpenRP.Framework.Features.Properties.Components;
using OpenRP.Framework.Features.Properties.Services;
using OpenRP.Framework.Features.VirtualWorlds.Services;
using OpenRP.Framework.Shared.InteractionPoints.Components;
using OpenRP.Framework.Shared.InteractionPoints.Entities;
using OpenRP.Framework.Shared.InteractionPoints.Services;
using OpenRP.Framework.Shared.ServerEvents.Entities.EventArgs;
using OpenRP.Framework.Shared.ServerEvents.Services;
using OpenRP.Framework.Shared.Weights.Helpers;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Features.FishMarkets.Services
{
    public class FishMarketService : IFishMarketService
    {
        // Admins can run every market: whoever may use /editfishmarkets.
        private const string AdminPermission = "cmd.editfishmarkets";
        private const int OutsideVirtualWorld = 0;
        private const string NotBuyingError = "This fish market isn't buying fish right now.";

        private readonly IEntityManager _entityManager;
        private readonly IInteractionPointService _interactionPointService;
        private readonly IVirtualWorldManager _virtualWorldManager;
        private readonly IPropertyEditorService _propertyEditorService;
        private readonly IPropertyOwnershipService _propertyOwnershipService;
        private readonly IJurisdictionService _jurisdictionService;
        private readonly ICurrencyService _currencyService;
        private readonly IBankAccountService _bankAccountService;
        private readonly IBankTransactionService _bankTransactionService;
        private readonly IInventoryManager _inventoryManager;
        private readonly IFishingNetService _fishingNetService;
        private readonly IServerEventAggregator _serverEventAggregator;
        private readonly ILogger<FishMarketService> _logger;

        public FishMarketService(IEntityManager entityManager, IInteractionPointService interactionPointService, IVirtualWorldManager virtualWorldManager,
            IPropertyEditorService propertyEditorService, IPropertyOwnershipService propertyOwnershipService, IJurisdictionService jurisdictionService,
            ICurrencyService currencyService, IBankAccountService bankAccountService, IBankTransactionService bankTransactionService,
            IInventoryManager inventoryManager, IFishingNetService fishingNetService, IServerEventAggregator serverEventAggregator, ILogger<FishMarketService> logger)
        {
            _fishingNetService = fishingNetService;
            _entityManager = entityManager;
            _interactionPointService = interactionPointService;
            _virtualWorldManager = virtualWorldManager;
            _propertyEditorService = propertyEditorService;
            _propertyOwnershipService = propertyOwnershipService;
            _jurisdictionService = jurisdictionService;
            _currencyService = currencyService;
            _bankAccountService = bankAccountService;
            _bankTransactionService = bankTransactionService;
            _inventoryManager = inventoryManager;
            _serverEventAggregator = serverEventAggregator;
            _logger = logger;
        }

        public List<FishMarket> GetMarkets()
        {
            return _entityManager.GetComponents<FishMarket>().Where(market => !market.IsDeleted()).ToList();
        }

        public FishMarket? GetMarketOfProperty(ulong propertyId)
        {
            return GetMarkets().FirstOrDefault(market => market.GetPropertyId() == propertyId);
        }

        public Property? GetProperty(FishMarket market)
        {
            return _propertyEditorService.GetProperty(market.GetPropertyId());
        }

        public string GetMarketName(FishMarket market)
        {
            return GetProperty(market)?.GetName() ?? $"Fish market #{market.GetId()}";
        }

        public ulong? GetCurrencyId(FishMarket market)
        {
            ulong? jurisdictionId = GetProperty(market)?.GetJurisdictionId();
            Jurisdiction? jurisdiction = jurisdictionId.HasValue ? _jurisdictionService.GetJurisdiction(jurisdictionId.Value) : null;
            return jurisdiction == null ? null : _jurisdictionService.GetCurrencyId(jurisdiction);
        }

        public string? GetCurrencyName(FishMarket market)
        {
            ulong? currencyId = GetCurrencyId(market);
            return currencyId.HasValue ? _currencyService.GetCurrencies().FirstOrDefault(currency => currency.Id == currencyId.Value)?.Name : null;
        }

        /// <summary>
        /// Worked out for the whole weight at once, so many small fish still add up to something.
        /// </summary>
        public decimal GetPrice(FishMarket market, uint weightInGrams)
        {
            ulong? currencyId = GetCurrencyId(market);
            return currencyId.HasValue ? _currencyService.GetLargestPayableAmount(currencyId.Value, weightInGrams * market.GetPricePerGram()) : 0;
        }

        public string FormatMoney(FishMarket market, decimal amount)
        {
            ulong? currencyId = GetCurrencyId(market);
            return currencyId.HasValue ? _currencyService.GetCurrencyFormat(currencyId.Value, amount) : amount.ToString("0.00####");
        }

        public void SetSellPointPoint(FishSellPoint point)
        {
            _interactionPointService.SetPoint(point.Entity, new InteractionPointOptions
            {
                Position = point.GetPosition(),
                Interior = point.GetInterior(),
                VirtualWorld = GetSellPointVirtualWorld(point),
                Range = point.GetRange(),
                Prompt = FishMarketSettings.SellPointPrompt,
                CommandHint = FishMarketSettings.SellCommand,
                LabelDrawDistance = Math.Max(InteractionPointOptions.DefaultLabelDrawDistance, point.GetRange()),
                MarkerModel = FishMarketSettings.SellPointMarkerModel
            });
        }

        public void RemoveSellPointPoint(FishSellPoint point)
        {
            _interactionPointService.RemovePoint(point.Entity);
        }

        public FishSellPoint? GetNearbySellPoint(Player player)
        {
            return _interactionPointService.GetNearest<FishSellPoint>(player);
        }

        public bool IsPlayerAtSellPoint(Player player, FishSellPoint point)
        {
            return point.IsComponentAlive && !point.IsDeleted() && point.GetComponent<InteractionPoint>()?.IsPlayerInRange(player) == true;
        }

        public List<InventoryItem> GetPlayerFish(Player player)
        {
            Inventory? inventory = player.IsPlayerPlayingAsCharacter() ? player.GetPlayerCurrentlyPlayingAsCharacter().GetInventory() : null;
            return inventory?.GetInventoryItems().Where(item => item.GetItem().IsItemFish()).ToList() ?? new List<InventoryItem>();
        }

        public Inventory? GetSellableNetStorage(Player player)
        {
            Vehicle? reefer = _fishingNetService.FindReeferAtPlayer(player);
            if (reefer == null || !_fishingNetService.CanUseNetOf(player, reefer))
            {
                return null;
            }

            VehicleFishingNet? net = _fishingNetService.GetNet(reefer);
            return net == null ? null : _fishingNetService.GetStorage(net);
        }

        public List<InventoryItem> GetNetFish(Player player)
        {
            return GetSellableNetStorage(player)?.GetInventoryItems().Where(item => item.GetItem().IsItemFish()).ToList() ?? new List<InventoryItem>();
        }

        public Inventory? GetStorage(FishMarket market)
        {
            return _inventoryManager.LoadInventory(market.GetStorageInventoryId());
        }

        public bool IsPlayerMarketManager(Player player, FishMarket market)
        {
            if (!player.IsPlayerPlayingAsCharacter())
            {
                return false;
            }
            if (IsAdmin(player.GetPlayerCurrentlyPlayingAsCharacter()))
            {
                return true;
            }

            Property? property = GetProperty(market);
            return property != null && _propertyOwnershipService.IsPlayerPropertyManager(player, property);
        }

        public List<BankAccountModel> GetPayableAccounts(FishMarket market)
        {
            Property? property = GetProperty(market);
            ulong? currencyId = GetCurrencyId(market);
            if (property == null || !currencyId.HasValue)
            {
                return new List<BankAccountModel>();
            }

            (BankAccountOwnerType ownerType, ulong ownerId) = GetPayer(property);
            return _bankAccountService.GetOpenAccountsOf(ownerType, ownerId, currencyId.Value);
        }

        public BankAccountModel? GetPayingAccount(FishMarket market)
        {
            ulong? payingAccountId = market.GetPayingAccountId();
            return payingAccountId.HasValue ? GetPayableAccounts(market).FirstOrDefault(account => account.Id == payingAccountId.Value) : null;
        }

        public string? SetPayingAccount(FishMarket market, ulong accountId)
        {
            if (!GetPayableAccounts(market).Any(account => account.Id == accountId))
            {
                return "That account can't pay for this fish market: it must be an open account of the owner, in the market's currency.";
            }

            market.SetPayingAccountId(accountId);
            return null;
        }

        public Task<(bool Sold, string Message)> SellFishAsync(Player player, FishSellPoint point, IReadOnlyList<InventoryItem> fish)
        {
            Inventory? inventory = player.IsPlayerPlayingAsCharacter() ? player.GetPlayerCurrentlyPlayingAsCharacter().GetInventory() : null;
            return SellFromInventoryAsync(player, point, fish, inventory, "You no longer have those fish.");
        }

        public Task<(bool Sold, string Message)> SellNetFishAsync(Player player, FishSellPoint point, IReadOnlyList<InventoryItem> fish)
        {
            Inventory? netStorage = GetSellableNetStorage(player);
            return netStorage == null
                ? Task.FromResult((false, "Your Reefer's net isn't here."))
                : SellFromInventoryAsync(player, point, fish, netStorage, "Those fish are no longer in the net.");
        }

        /// <summary>
        /// The source is decided by the caller in this service, never by a dialog, so a dialog answer can't sell fish
        /// from somewhere the player has no right to.
        /// </summary>
        private async Task<(bool Sold, string Message)> SellFromInventoryAsync(Player player, FishSellPoint point, IReadOnlyList<InventoryItem> fish, Inventory? source, string goneError)
        {
            FishMarket? market = point.GetMarket();
            string? error = GetSellError(player, point, market);
            if (error != null)
            {
                return (false, error);
            }

            Inventory? storage = GetStorage(market!);
            List<InventoryItem> sourceFish = fish.Where(item => IsFishIn(item, source)).ToList();
            if (storage == null || source == null || sourceFish.Count == 0)
            {
                return (false, storage == null ? NotBuyingError : goneError);
            }

            List<InventoryItem> fishToSell = GetFishThatFit(sourceFish, storage);
            if (fishToSell.Count == 0)
            {
                return (false, "The fish market's storage is full. It can't take any more fish.");
            }

            return await SellFishThatFitAsync(player, market!, source, storage, fishToSell, CountFish(sourceFish));
        }

        public string? TakeFishFromStorage(Player player, FishMarket market, InventoryItem fish)
        {
            Inventory? inventory = player.GetPlayerCurrentlyPlayingAsCharacter().GetInventory();
            if (inventory == null || !IsFishIn(fish, GetStorage(market)))
            {
                return "That fish is no longer in the storage.";
            }

            string fishName = fish.GetName();
            return fish.Transfer(inventory, 1) ? null : $"The {fishName} is too heavy for your inventory, so it stays in the storage.";
        }

        public string? PutFishInStorage(Player player, FishMarket market, InventoryItem fish)
        {
            Inventory? storage = GetStorage(market);
            if (storage == null || !IsFishIn(fish, player.GetPlayerCurrentlyPlayingAsCharacter().GetInventory()))
            {
                return "You no longer have that fish.";
            }

            string fishName = fish.GetName();
            return fish.Transfer(storage, 1) ? null : $"The {fishName} doesn't fit in the storage.";
        }

        /// <summary>
        /// The fish go into the storage before the payment, so they can't be dropped or sold twice while the cash is
        /// handed out. When paying fails they go back. The price is worked out from what really arrived in the storage.
        /// </summary>
        private async Task<(bool Sold, string Message)> SellFishThatFitAsync(Player player, FishMarket market, Inventory inventory, Inventory storage, List<InventoryItem> fishToSell, int fishOffered)
        {
            List<(InventoryItem Item, uint Amount)> movedFish = MoveFish(fishToSell, storage);
            uint totalWeight = (uint)movedFish.Sum(moved => (long)moved.Item.GetWeight() * moved.Amount);
            int fishCount = (int)movedFish.Sum(moved => (long)moved.Amount);
            decimal amount = GetPrice(market, totalWeight);
            if (fishCount == 0 || amount <= 0)
            {
                MoveFishBack(movedFish, inventory);
                return (false, fishCount == 0 ? "The fish market's storage is full. It can't take any more fish." : "These fish aren't worth enough to pay for.");
            }

            string summary = $"{fishCount} fish ({WeightText.GetWeightText(totalWeight)})";
            // Read before the await: the market or its property may be deleted while the cash is handed out.
            ulong currencyId = GetCurrencyId(market)!.Value;
            string soldMessage = GetSoldMessage(market, summary, amount, fishOffered - fishCount);
            string? payError = await _bankTransactionService.PayOutCashAsync(player, GetPayingAccount(market)!.Id, amount, $"Bought {summary}");
            if (payError != null)
            {
                MoveFishBack(movedFish, inventory);
                return (false, $"{payError} The fish weren't sold.");
            }

            await _serverEventAggregator.PublishAsync(new OnFishSoldEventArgs
            {
                Player = player,
                Market = market,
                FishCount = fishCount,
                TotalWeightInGrams = totalWeight,
                Amount = amount,
                CurrencyId = currencyId
            });
            return (true, soldMessage);
        }

        private string? GetSellError(Player player, FishSellPoint point, FishMarket? market)
        {
            if (!player.IsPlayerPlayingAsCharacter())
                return "You must be playing a character to sell fish.";
            if (market == null || market.IsDeleted() || !IsPlayerAtSellPoint(player, point))
                return "You're no longer at the fish market.";
            if (market.GetPricePerGram() <= 0 || !GetCurrencyId(market).HasValue)
                return NotBuyingError;
            if (GetPayingAccount(market) == null)
                return $"{NotBuyingError} The owner hasn't picked an account to pay from.";
            return null;
        }

        private string GetSoldMessage(FishMarket market, string summary, decimal amount, int fishLeftOver)
        {
            string message = $"You sold {summary} for {FormatMoney(market, amount)}.";
            if (fishLeftOver > 0)
            {
                message += $" {fishLeftOver} more didn't fit in the market's storage, so they weren't sold.";
            }
            return message;
        }

        /// <summary>
        /// The fish that fit in the storage, in the order they were chosen.
        /// </summary>
        private static List<InventoryItem> GetFishThatFit(List<InventoryItem> fish, Inventory storage)
        {
            List<InventoryItem> fitting = new List<InventoryItem>();
            uint spaceLeft = storage.GetAvailableWeight();
            foreach (InventoryItem item in fish)
            {
                // Strictly less, the same rule InventoryItem.Transfer uses, so every fish chosen here really moves.
                uint weight = item.GetTotalWeight();
                if (weight < spaceLeft)
                {
                    fitting.Add(item);
                    spaceLeft -= weight;
                }
            }
            return fitting;
        }

        /// <summary>
        /// Moves the whole stacks and returns what arrived in the storage, so it can be moved back. Moved items are
        /// copies, so the storage's stacks are compared before and after.
        /// </summary>
        private static List<(InventoryItem Item, uint Amount)> MoveFish(List<InventoryItem> fish, Inventory storage)
        {
            Dictionary<InventoryItem, uint> amountsBefore = storage.GetInventoryItems().ToDictionary(item => item, item => item.GetAmount());
            foreach (InventoryItem item in fish)
            {
                item.Transfer(storage);
            }

            return storage.GetInventoryItems()
                .Select(item => (Item: item, Amount: item.GetAmount() - amountsBefore.GetValueOrDefault(item)))
                .Where(moved => moved.Amount > 0)
                .ToList();
        }

        private void MoveFishBack(List<(InventoryItem Item, uint Amount)> movedFish, Inventory inventory)
        {
            foreach ((InventoryItem item, uint amount) in movedFish)
            {
                if (!item.IsComponentAlive || item.IsDeleted() || !inventory.IsComponentAlive || !ReturnFish(item, amount, inventory))
                {
                    _logger.LogError("A fish that wasn't paid for couldn't be moved back from a fish market's storage to inventory {InventoryId}.", inventory.GetId());
                }
            }
        }

        /// <summary>
        /// Transfer needs strictly more room than the fish weighs, so it fails when the fish exactly refills the place it
        /// came from (an inventory or net that was full). Adding the copy directly allows an exact fit.
        /// </summary>
        private static bool ReturnFish(InventoryItem item, uint amount, Inventory inventory)
        {
            if (item.Transfer(inventory, amount))
            {
                return true;
            }

            InventoryItemModel model = item.GetRawInventoryItemModel();
            if (!inventory.AddExistingItem(item.GetItem(), amount, model.UsesRemaining, model.Weight, item.GetAdditionalData()))
            {
                return false;
            }
            inventory.ProcessChanges();
            item.Subtract(amount);
            if (item.GetAmount() == 0)
            {
                item.ProcessDeletion();
            }
            return true;
        }

        private static int CountFish(List<InventoryItem> fish)
        {
            return (int)fish.Sum(item => (long)item.GetAmount());
        }

        private static bool IsFishIn(InventoryItem fish, Inventory? inventory)
        {
            return inventory != null && fish.IsComponentAlive && !fish.IsDeleted() && fish.GetItem().IsItemFish() && fish.GetInventoryIn().GetId() == inventory.GetId();
        }

        /// <summary>
        /// A faction owner (a government too) pays from its own accounts; otherwise the property pays from its own.
        /// </summary>
        private static (BankAccountOwnerType OwnerType, ulong OwnerId) GetPayer(Property property)
        {
            ulong? ownerFactionId = property.GetOwnerFactionId();
            return ownerFactionId.HasValue ? (BankAccountOwnerType.Faction, ownerFactionId.Value) : (BankAccountOwnerType.Property, property.GetId());
        }

        public int GetSellPointVirtualWorld(FishSellPoint point)
        {
            ulong? insidePropertyId = point.GetInsidePropertyId();
            return insidePropertyId.HasValue ? _virtualWorldManager.GetPropertyVirtualWorld(insidePropertyId.Value) : OutsideVirtualWorld;
        }

        private static bool IsAdmin(Character character)
        {
            CharacterPermissions? permissions = character.GetComponent<CharacterPermissions>();
            return permissions != null && permissions.DoesCharacterHavePermission(AdminPermission);
        }
    }
}
