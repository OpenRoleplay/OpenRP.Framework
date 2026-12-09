using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Features.WorldWeather.Services
{
    public interface IPlayerWorldWeatherService
    {
        /// <summary>
        /// Shows the player the world weather at their spot: at once the first time, blended through Open Extensions
        /// after that when it's available, and nothing when the player already has that weather.
        /// </summary>
        void SetPlayerWorldWeather(Player player, int weatherId);
    }
}
