using OpenRP.Framework.Database.Models;
using OpenRP.Framework.Features.FishMarkets.Components;
using OpenRP.Framework.Shared.BaseManager.Helpers;

namespace OpenRP.Framework.Features.FishMarkets.Services
{
    public interface IFishMarketManager : IBaseManager
    {
        /// <summary>Inserts the market right away and loads it, so sell points can be added immediately.</summary>
        FishMarket CreateAndLoad(FishMarketModel model);
    }
}
