using OpenRP.Framework.Shared.InteractionPoints.Entities;
using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Features.Fishing.Services
{
    /// <summary>
    /// Y lands a biting fish instead of using a nearby interaction point, such as a catch that was dropped at the
    /// player's feet because it didn't fit.
    /// </summary>
    public class FishingInteractionKeyClaim : IInteractionKeyClaim
    {
        private readonly IFishingService _fishingService;

        public FishingInteractionKeyClaim(IFishingService fishingService)
        {
            _fishingService = fishingService;
        }

        public bool TryUseInteractionKey(Player player)
        {
            if (!_fishingService.IsBiting(player))
            {
                return false;
            }

            _fishingService.LandBite(player);
            return true;
        }
    }
}
