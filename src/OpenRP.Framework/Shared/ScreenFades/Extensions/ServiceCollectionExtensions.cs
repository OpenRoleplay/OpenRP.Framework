using Microsoft.Extensions.DependencyInjection;
using OpenRP.Framework.Shared.ScreenFades.Services;

namespace OpenRP.Framework.Shared.ScreenFades.Extensions
{
    public static partial class ServiceCollectionExtensions
    {
        public static IServiceCollection AddScreenFades(this IServiceCollection self)
        {
            return self.AddSingleton<IScreenFadeService, ScreenFadeService>();
        }
    }
}
