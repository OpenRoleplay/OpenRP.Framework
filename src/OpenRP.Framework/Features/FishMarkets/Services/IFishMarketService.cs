using OpenRP.Framework.Database.Models;
using OpenRP.Framework.Features.FishMarkets.Components;
using OpenRP.Framework.Features.Inventories.Components;
using OpenRP.Framework.Features.Properties.Components;
using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Features.FishMarkets.Services
{
    /// <summary>
    /// Selling fish to a fish market, its storage and its paying account. Methods that can fail return the reason, or null.
    /// </summary>
    public interface IFishMarketService
    {
        /// <summary>Every loaded fish market that isn't deleted.</summary>
        List<FishMarket> GetMarkets();

        /// <summary>The fish market of the property, or null when it has none.</summary>
        FishMarket? GetMarketOfProperty(ulong propertyId);

        /// <summary>The property the market belongs to, or null when it isn't loaded.</summary>
        Property? GetProperty(FishMarket market);

        /// <summary>The market's name: its property's name.</summary>
        string GetMarketName(FishMarket market);

        /// <summary>
        /// The currency the market pays in: its property's jurisdiction's, or a parent jurisdiction's. Null when the
        /// property has no jurisdiction or none of them has a currency; then the market can't buy.
        /// </summary>
        ulong? GetCurrencyId(FishMarket market);

        /// <summary>The name of the market's currency, or null when it has none.</summary>
        string? GetCurrencyName(FishMarket market);

        /// <summary>What the market pays for this weight, rounded down to what bills and coins can pay. 0 without a currency.</summary>
        decimal GetPrice(FishMarket market, uint weightInGrams);

        /// <summary>The amount written in the market's currency, such as "$12.50".</summary>
        string FormatMoney(FishMarket market, decimal amount);

        /// <summary>Puts the sell point's interaction point (label and $ marker) where the point is, or moves it there.</summary>
        void SetSellPointPoint(FishSellPoint point);

        /// <summary>The virtual world the point is in: its property's when it's inside one, otherwise the shared world.</summary>
        int GetSellPointVirtualWorld(FishSellPoint point);

        /// <summary>Removes the sell point's interaction point.</summary>
        void RemoveSellPointPoint(FishSellPoint point);

        /// <summary>The nearest sell point the player is in range of, or null.</summary>
        FishSellPoint? GetNearbySellPoint(Player player);

        /// <summary>Whether the point still exists and the player is within its range, interior and virtual world.</summary>
        bool IsPlayerAtSellPoint(Player player, FishSellPoint point);

        /// <summary>The fish in the player's inventory.</summary>
        List<InventoryItem> GetPlayerFish(Player player);

        /// <summary>
        /// The storage of the net on the Reefer the player is in, on or next to, when they may use it (owner, key or
        /// admin, as for /netstorage); otherwise null.
        /// </summary>
        Inventory? GetSellableNetStorage(Player player);

        /// <summary>The fish in the net of <see cref="GetSellableNetStorage"/>, or none.</summary>
        List<InventoryItem> GetNetFish(Player player);

        /// <summary>The market's 500 kg fish storage, or null when it can't be loaded.</summary>
        Inventory? GetStorage(FishMarket market);

        /// <summary>
        /// Whether the player may run the market: the property's manager (its owner, or a member of the owning faction with
        /// faction.properties), or an admin who can use /editfishmarkets.
        /// </summary>
        bool IsPlayerMarketManager(Player player, FishMarket market);

        /// <summary>
        /// The accounts that may pay for fish: open accounts in the market's currency of the owning faction, or of the
        /// property itself when a character or nobody owns it.
        /// </summary>
        List<BankAccountModel> GetPayableAccounts(FishMarket market);

        /// <summary>The picked paying account while it's still one of the payable accounts, otherwise null.</summary>
        BankAccountModel? GetPayingAccount(FishMarket market);

        /// <summary>Picks the account the market pays from; it must be one of the payer's payable accounts. Returns an error, or null.</summary>
        string? SetPayingAccount(FishMarket market, ulong accountId);

        /// <summary>
        /// Sells the fish that fit the market's storage: they go into the storage and the paying account pays the player
        /// in cash. Nothing changes when paying fails. Returns whether anything was sold, and the message for the player.
        /// </summary>
        Task<(bool Sold, string Message)> SellFishAsync(Player player, FishSellPoint point, IReadOnlyList<InventoryItem> fish);

        /// <summary>
        /// Like <see cref="SellFishAsync"/>, but the fish come from the net of the Reefer at the player, looked up again
        /// now. When paying fails they go back into the net.
        /// </summary>
        Task<(bool Sold, string Message)> SellNetFishAsync(Player player, FishSellPoint point, IReadOnlyList<InventoryItem> fish);

        /// <summary>Moves one fish from the market's storage into the player's inventory.</summary>
        string? TakeFishFromStorage(Player player, FishMarket market, InventoryItem fish);

        /// <summary>Moves one of the player's fish into the market's storage. Only fish go in.</summary>
        string? PutFishInStorage(Player player, FishMarket market, InventoryItem fish);
    }
}
