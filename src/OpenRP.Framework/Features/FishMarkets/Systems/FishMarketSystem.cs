using OpenRP.Framework.Features.FishMarkets.Entities;
using OpenRP.Framework.Features.FishMarkets.Services;
using SampSharp.Entities;

namespace OpenRP.Framework.Features.FishMarkets.Systems
{
    public class FishMarketSystem : ISystem
    {
        /// <summary>
        /// Markets go first because sell points are their child entities.
        /// </summary>
        [Event]
        public void OnGameModeInit(IFishMarketManager fishMarketManager, IFishSellPointManager fishSellPointManager)
        {
            fishMarketManager.LoadAll();
            fishSellPointManager.LoadAll();
        }

        [Timer(FishMarketSettings.SyncIntervalInMilliseconds)]
        public void ProcessChanges(IFishMarketManager fishMarketManager, IFishSellPointManager fishSellPointManager)
        {
            fishMarketManager.ProcessChanges();
            fishSellPointManager.ProcessChanges();
        }

        [Event]
        public void OnGameModeExit(IFishMarketManager fishMarketManager, IFishSellPointManager fishSellPointManager)
        {
            fishMarketManager.SaveNow();
            fishSellPointManager.SaveNow();
        }
    }
}
