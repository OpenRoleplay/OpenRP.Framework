using Microsoft.Extensions.DependencyInjection;
using OpenRP.Framework.Shared.InteractionPoints.Services;

namespace OpenRP.Framework.Shared.InteractionPoints.Extensions
{
    public static partial class ServiceCollectionExtensions
    {
        public static IServiceCollection AddInteractionPoints(this IServiceCollection self)
        {
            return self.AddSingleton<IInteractionPointService, InteractionPointService>();
        }
    }
}
