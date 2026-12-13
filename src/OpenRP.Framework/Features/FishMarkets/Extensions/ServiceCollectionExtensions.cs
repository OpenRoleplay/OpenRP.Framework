using Microsoft.Extensions.DependencyInjection;
using OpenRP.Framework.Features.FishMarkets.Services;
using OpenRP.Framework.Features.FishMarkets.Services.Dialogs;

namespace OpenRP.Framework.Features.FishMarkets.Extensions
{
    public static partial class ServiceCollectionExtensions
    {
        public static IServiceCollection AddFishMarkets(this IServiceCollection self)
        {
            return self
                .AddSingleton<IFishMarketService, FishMarketService>()
                .AddSingleton<IFishMarketManager, FishMarketManager>()
                .AddSingleton<IFishSellPointManager, FishSellPointManager>()
                .AddSingleton<IFishMarketEditorService, FishMarketEditorService>()
                .AddSingleton<IFishMarketDialogService, FishMarketDialogService>();
        }
    }
}
