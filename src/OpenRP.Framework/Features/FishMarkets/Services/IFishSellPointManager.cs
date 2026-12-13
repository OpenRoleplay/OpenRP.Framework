using OpenRP.Framework.Database.Models;
using OpenRP.Framework.Features.FishMarkets.Components;
using OpenRP.Framework.Shared.BaseManager.Helpers;

namespace OpenRP.Framework.Features.FishMarkets.Services
{
    public interface IFishSellPointManager : IBaseManager
    {
        /// <summary>Inserts the sell point right away and loads it, so players can use it immediately.</summary>
        FishSellPoint CreateAndLoad(FishSellPointModel model);
    }
}
