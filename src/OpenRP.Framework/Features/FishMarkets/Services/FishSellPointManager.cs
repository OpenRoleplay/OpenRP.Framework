using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OpenRP.Framework.Database;
using OpenRP.Framework.Database.Models;
using OpenRP.Framework.Features.FishMarkets.Components;
using OpenRP.Framework.Features.FishMarkets.Entities;
using OpenRP.Framework.Shared.BaseManager.Helpers;
using SampSharp.Entities;

namespace OpenRP.Framework.Features.FishMarkets.Services
{
    public class FishSellPointManager : BaseManager<FishSellPointModel, FishSellPoint>, IFishSellPointManager
    {
        private readonly IFishMarketService _fishMarketService;

        public FishSellPointManager(BaseDataContext dataContext, IEntityManager entityManager, IFishMarketService fishMarketService, ILogger<FishSellPointManager> logger)
            : base(dataContext, entityManager, logger)
        {
            _fishMarketService = fishMarketService;
        }

        protected override DbSet<FishSellPointModel> GetDbSet() => _dataContext.FishSellPoints;

        protected override Guid EntityTypeKey => FishMarketEntities.FishSellPointType;

        protected override EntityId? GetParentEntityId(FishSellPointModel model)
        {
            return FishMarketEntities.GetFishMarketId((int)model.FishMarketId);
        }

        protected override FishSellPointModel GetModelFromComponent(FishSellPoint component)
        {
            return component.GetRawFishSellPointModel();
        }

        /// <summary>
        /// Also runs after a point was moved on another server, so the interaction point follows.
        /// </summary>
        protected override void OnComponentLoaded(FishSellPoint component)
        {
            _fishMarketService.SetSellPointPoint(component);
        }
    }
}
