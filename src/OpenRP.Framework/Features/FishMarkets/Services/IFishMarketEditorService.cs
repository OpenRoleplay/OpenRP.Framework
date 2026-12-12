using OpenRP.Framework.Features.FishMarkets.Components;
using OpenRP.Framework.Features.Properties.Components;
using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Features.FishMarkets.Services
{
    /// <summary>
    /// Creating, changing and deleting fish markets and their sell points, for /editfishmarkets. Changes show in the game
    /// right away. Methods that can fail return the reason, or null.
    /// </summary>
    public interface IFishMarketEditorService
    {
        /// <summary>Makes the property a fish market with an empty 500 kg fish storage. One market per property.</summary>
        (FishMarket? Market, string? Error) CreateMarket(Property property);

        /// <summary>Sets what the market pays per gram of fish, in its currency.</summary>
        string? SetPricePerGram(FishMarket market, decimal pricePerGram);

        /// <summary>Deletes the market, its sell points and its storage. Refused while the storage holds fish.</summary>
        string? DeleteMarket(FishMarket market);

        /// <summary>
        /// Adds a sell point where the player stands, in their interior. It's inside the property whose virtual world the
        /// player is in; otherwise inside the market's property when the player is in an interior, otherwise outside.
        /// </summary>
        (FishSellPoint? Point, string? Error) AddSellPoint(FishMarket market, Player player, float range);

        /// <summary>Moves the sell point to where the player stands, picking the property it's inside again.</summary>
        void MoveSellPointToPlayer(FishSellPoint point, Player player);

        string? SetSellPointRange(FishSellPoint point, float range);

        void DeleteSellPoint(FishSellPoint point);

        /// <summary>Puts the player on the sell point, in its interior and virtual world.</summary>
        void MovePlayerToSellPoint(Player player, FishSellPoint point);

        /// <summary>
        /// A property was deleted: its market goes with it, storage and all, and sell points inside it move outside.
        /// </summary>
        void RemoveDeletedProperty(ulong propertyId);
    }
}
