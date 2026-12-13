using OpenRP.Framework.Shared.BaseManager.Entities;
using SampSharp.Entities;

namespace OpenRP.Framework.Features.FishMarkets.Entities
{
    public static class FishMarketEntities
    {
        public static readonly Guid FishMarketType = new Guid("413A57BF-32D5-44F1-9D26-8F8F1D0361CD");

        public static readonly Guid FishSellPointType = new Guid("5C10A5BA-A87C-46EC-BC28-86996E0747D5");

        public static EntityId GetFishMarketId(int fishMarketId)
        {
            return RowEntityIds.Get(FishMarketType, fishMarketId);
        }

        public static EntityId GetFishSellPointId(int fishSellPointId)
        {
            return RowEntityIds.Get(FishSellPointType, fishSellPointId);
        }
    }
}
