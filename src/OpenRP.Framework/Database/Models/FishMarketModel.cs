using OpenRP.Framework.Database.Entities;

namespace OpenRP.Framework.Database.Models
{
    /// <summary>
    /// A property that buys fish. It pays from its owner's chosen bank account, in its jurisdiction's currency, and keeps
    /// the fish in its own storage inventory.
    /// </summary>
    public class FishMarketModel : BaseModel
    {
        public ulong PropertyId { get; set; }
        // What the market pays per gram of fish, in the currency of the property's jurisdiction.
        public decimal PricePerGram { get; set; }
        public ulong StorageInventoryId { get; set; }
        // The bank account that pays for the fish, picked by the owner; null until one is picked.
        public ulong? PayingAccountId { get; set; }

        // Navigational Properties
        public PropertyModel? Property { get; set; }
        public InventoryModel? StorageInventory { get; set; }
        public BankAccountModel? PayingAccount { get; set; }
        public List<FishSellPointModel>? SellPoints { get; set; }
    }
}
