using OpenRP.Framework.Database.Models;
using OpenRP.Framework.Shared.BaseManager.Entities;
using SampSharp.Entities;

namespace OpenRP.Framework.Features.FishMarkets.Components
{
    /// <summary>
    /// A property that buys fish. Its sell points are child entities.
    /// </summary>
    public class FishMarket : Component, IBaseDataComponent, IChangeable, IDeletable
    {
        private readonly FishMarketModel _marketModel;
        private bool _hasChanges;
        private bool _isDeleted;

        public FishMarket(FishMarketModel marketModel)
        {
            _marketModel = marketModel;
        }

        public bool HasChanges()
        {
            return _hasChanges;
        }

        public void ProcessChanges(bool processChanges = true)
        {
            _hasChanges = processChanges;
        }

        public bool IsDeleted()
        {
            return _isDeleted;
        }

        public void ProcessDeletion(bool processDeletion = true)
        {
            _isDeleted = processDeletion;
        }

        public FishMarketModel GetRawFishMarketModel()
        {
            return _marketModel;
        }

        public ulong GetId()
        {
            return _marketModel.Id;
        }

        public ulong GetPropertyId()
        {
            return _marketModel.PropertyId;
        }

        public ulong GetStorageInventoryId()
        {
            return _marketModel.StorageInventoryId;
        }

        /// <summary>What the market pays per gram of fish, in its property's jurisdiction currency.</summary>
        public decimal GetPricePerGram()
        {
            return _marketModel.PricePerGram;
        }

        public void SetPricePerGram(decimal pricePerGram)
        {
            _marketModel.PricePerGram = pricePerGram;
            ProcessChanges();
        }

        /// <summary>The bank account the owner picked to pay for fish, or null.</summary>
        public ulong? GetPayingAccountId()
        {
            return _marketModel.PayingAccountId;
        }

        public void SetPayingAccountId(ulong? payingAccountId)
        {
            _marketModel.PayingAccountId = payingAccountId;
            ProcessChanges();
        }

        /// <summary>The sell points of this market that are loaded and not deleted.</summary>
        public List<FishSellPoint> GetSellPoints()
        {
            return GetComponentsInChildren<FishSellPoint>().Where(point => !point.IsDeleted()).ToList();
        }
    }
}
