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
    public class FishMarketManager : BaseManager<FishMarketModel, FishMarket>, IFishMarketManager
    {
        public FishMarketManager(BaseDataContext dataContext, IEntityManager entityManager, ILogger<FishMarketManager> logger)
            : base(dataContext, entityManager, logger)
        {
        }

        protected override DbSet<FishMarketModel> GetDbSet() => _dataContext.FishMarkets;

        protected override Guid EntityTypeKey => FishMarketEntities.FishMarketType;

        protected override FishMarketModel GetModelFromComponent(FishMarket component)
        {
            return component.GetRawFishMarketModel();
        }
    }
}
