using Microsoft.Extensions.Options;
using OpenRP.Framework.Features.WorldWeather.Components;
using OpenRP.Framework.Features.WorldWeather.Entities;
using OpenRP.OpenMp.OpenExtensions;
using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Features.WorldWeather.Services
{
    public class PlayerWorldWeatherService : IPlayerWorldWeatherService
    {
        private readonly IOpenExtensionsService _openExtensions;
        private readonly WorldWeatherOptions _options;

        public PlayerWorldWeatherService(IOpenExtensionsService openExtensions, IOptions<WorldWeatherOptions> options)
        {
            _openExtensions = openExtensions;
            _options = options.Value;
        }

        public void SetPlayerWorldWeather(Player player, int weatherId)
        {
            if (IsFirstWorldWeather(player))
            {
                SetWeatherAtOnce(player, weatherId);
                return;
            }
            // Sending the same weather again would restart a blend that's still running, and the sky would jump.
            if (player.Weather == weatherId)
            {
                return;
            }
            BlendWeather(player, weatherId);
        }

        private static bool IsFirstWorldWeather(Player player)
        {
            return player.GetComponent<WorldWeatherShown>() == null;
        }

        // Otherwise a player would watch the server's default weather fade into the local one at login.
        private static void SetWeatherAtOnce(Player player, int weatherId)
        {
            player.Weather = weatherId;
            player.AddComponent<WorldWeatherShown>();
        }

        private void BlendWeather(Player player, int weatherId)
        {
            if (!_openExtensions.IsAvailable)
            {
                player.Weather = weatherId;
                return;
            }
            // Players without the client plugin get the weather at once from the component.
            _openExtensions.InterpolatePlayerWeather(player, weatherId, _options.WeatherBlendDuration);
        }
    }
}
