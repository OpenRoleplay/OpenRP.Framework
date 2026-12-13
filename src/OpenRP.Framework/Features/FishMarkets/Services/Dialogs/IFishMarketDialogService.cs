using OpenRP.Framework.Features.FishMarkets.Components;
using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Features.FishMarkets.Services.Dialogs
{
    public interface IFishMarketDialogService
    {
        /// <summary>
        /// The sell list at a sell point: each fish with its price and "Sell all". The market's managers also get its
        /// storage and its paying account.
        /// </summary>
        void OpenSellPoint(Player player, FishSellPoint point);

        /// <summary>The /editfishmarkets editor.</summary>
        void OpenEditor(Player player);
    }
}
