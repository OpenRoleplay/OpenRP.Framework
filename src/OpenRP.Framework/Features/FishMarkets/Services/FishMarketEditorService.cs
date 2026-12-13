using OpenRP.Framework.Database.Models;
using OpenRP.Framework.Features.FishMarkets.Components;
using OpenRP.Framework.Features.FishMarkets.Entities;
using OpenRP.Framework.Features.Inventories.Components;
using OpenRP.Framework.Features.Inventories.Services;
using OpenRP.Framework.Features.Properties.Components;
using OpenRP.Framework.Features.VirtualWorlds.Services;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Features.FishMarkets.Services
{
    public class FishMarketEditorService : IFishMarketEditorService
    {
        private const int OutsideInterior = 0;
        // A cap that catches typos: 1 per gram is 1,000 per kg.
        private const decimal MaxPricePerGram = 1m;

        private readonly IEntityManager _entityManager;
        private readonly IFishMarketService _fishMarketService;
        private readonly IFishMarketManager _fishMarketManager;
        private readonly IFishSellPointManager _fishSellPointManager;
        private readonly IInventoryManager _inventoryManager;
        private readonly IInventoryItemManager _inventoryItemManager;
        private readonly IVirtualWorldManager _virtualWorldManager;

        public FishMarketEditorService(IEntityManager entityManager, IFishMarketService fishMarketService, IFishMarketManager fishMarketManager,
            IFishSellPointManager fishSellPointManager, IInventoryManager inventoryManager, IInventoryItemManager inventoryItemManager,
            IVirtualWorldManager virtualWorldManager)
        {
            _inventoryItemManager = inventoryItemManager;
            _entityManager = entityManager;
            _fishMarketService = fishMarketService;
            _fishMarketManager = fishMarketManager;
            _fishSellPointManager = fishSellPointManager;
            _inventoryManager = inventoryManager;
            _virtualWorldManager = virtualWorldManager;
        }

        public (FishMarket? Market, string? Error) CreateMarket(Property property)
        {
            if (_fishMarketService.GetMarketOfProperty(property.GetId()) != null)
            {
                return (null, $"{property.GetName()} is already a fish market.");
            }

            Inventory storage = _inventoryManager.CreateInventory($"Fish storage of {property.GetName()}", FishMarketSettings.StorageMaxWeightInGrams);
            FishMarket market = _fishMarketManager.CreateAndLoad(new FishMarketModel
            {
                PropertyId = property.GetId(),
                StorageInventoryId = storage.GetId()
            });
            return (market, null);
        }

        public string? SetPricePerGram(FishMarket market, decimal pricePerGram)
        {
            if (pricePerGram < 0 || pricePerGram > MaxPricePerGram)
            {
                return $"The price per gram must be between 0 and {MaxPricePerGram}.";
            }

            market.SetPricePerGram(pricePerGram);
            return null;
        }

        public string? DeleteMarket(FishMarket market)
        {
            Inventory? storage = _fishMarketService.GetStorage(market);
            if (storage != null && storage.GetInventoryItems().Count > 0)
            {
                return "The storage still holds fish. Empty it first.";
            }

            DeleteMarketAndStorage(market, storage);
            return null;
        }

        public (FishSellPoint? Point, string? Error) AddSellPoint(FishMarket market, Player player, float range)
        {
            string? error = GetRangeError(range);
            if (error != null)
            {
                return (null, error);
            }

            Vector3 position = player.Position;
            FishSellPoint point = _fishSellPointManager.CreateAndLoad(new FishSellPointModel
            {
                FishMarketId = market.GetId(),
                X = position.X,
                Y = position.Y,
                Z = position.Z,
                Interior = player.Interior,
                InsidePropertyId = GetInsidePropertyIdForPlayer(market, player),
                Range = range
            });
            return (point, null);
        }

        public void MoveSellPointToPlayer(FishSellPoint point, Player player)
        {
            FishMarket? market = point.GetMarket();
            point.SetPlace(player.Position, player.Interior, market == null ? null : GetInsidePropertyIdForPlayer(market, player));
            _fishMarketService.SetSellPointPoint(point);
        }

        public string? SetSellPointRange(FishSellPoint point, float range)
        {
            string? error = GetRangeError(range);
            if (error != null)
            {
                return error;
            }

            point.SetRange(range);
            _fishMarketService.SetSellPointPoint(point);
            return null;
        }

        public void DeleteSellPoint(FishSellPoint point)
        {
            _fishMarketService.RemoveSellPointPoint(point);
            point.ProcessDeletion();
        }

        public void MovePlayerToSellPoint(Player player, FishSellPoint point)
        {
            player.Interior = point.GetInterior();
            player.VirtualWorld = _fishMarketService.GetSellPointVirtualWorld(point);
            player.Position = point.GetPosition();
        }

        public void RemoveDeletedProperty(ulong propertyId)
        {
            FishMarket? market = _fishMarketService.GetMarketOfProperty(propertyId);
            if (market != null)
            {
                DeleteMarketAndStorage(market, _fishMarketService.GetStorage(market));
            }
            MoveSellPointsOutsideOf(propertyId);
        }

        /// <summary>
        /// Rows go child first and are saved right away: points, then the market (it points at its storage), then the
        /// fish (deleted fish that aren't saved yet would still point at the storage), then the storage.
        /// </summary>
        private void DeleteMarketAndStorage(FishMarket market, Inventory? storage)
        {
            foreach (FishSellPoint point in market.GetSellPoints())
            {
                DeleteSellPoint(point);
            }
            _fishSellPointManager.SaveNow();
            market.ProcessDeletion();
            _fishMarketManager.SaveNow();

            if (storage != null)
            {
                storage.GetInventoryItems().ForEach(fish => fish.ProcessDeletion());
                _inventoryItemManager.SaveNow();
                storage.ProcessDeletion();
                _inventoryManager.SaveNow();
            }
        }

        /// <summary>
        /// The database puts these points outside too, but loaded points would save the old value back over it.
        /// </summary>
        private void MoveSellPointsOutsideOf(ulong propertyId)
        {
            foreach (FishSellPoint point in GetLoadedSellPoints().Where(point => point.GetInsidePropertyId() == propertyId).ToList())
            {
                point.SetPlace(point.GetPosition(), point.GetInterior(), null);
                _fishMarketService.SetSellPointPoint(point);
            }
        }

        private IEnumerable<FishSellPoint> GetLoadedSellPoints()
        {
            return _entityManager.GetComponents<FishSellPoint>().Where(point => !point.IsDeleted());
        }

        /// <summary>
        /// The same rule as doors: the property whose virtual world the player is in, otherwise the market's own property
        /// when the player is in an interior, otherwise outside.
        /// </summary>
        private ulong? GetInsidePropertyIdForPlayer(FishMarket market, Player player)
        {
            ulong? propertyOfVirtualWorld = _virtualWorldManager.GetPropertyIdOfVirtualWorld(player.VirtualWorld);
            if (propertyOfVirtualWorld.HasValue)
            {
                return propertyOfVirtualWorld;
            }

            return player.Interior != OutsideInterior ? market.GetPropertyId() : null;
        }

        private static string? GetRangeError(float range)
        {
            return range > 0 && range <= FishMarketSettings.MaxSellPointRange
                ? null
                : $"The range must be more than 0 and at most {FishMarketSettings.MaxSellPointRange}.";
        }
    }
}
