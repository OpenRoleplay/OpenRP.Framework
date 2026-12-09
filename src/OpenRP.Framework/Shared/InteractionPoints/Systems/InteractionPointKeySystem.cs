using OpenRP.Framework.Shared.InteractionPoints.Services;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Shared.InteractionPoints.Systems
{
    public class InteractionPointKeySystem : ISystem
    {
        /// <summary>Y uses the interaction point the player stands at, the same as its command.</summary>
        [Event]
        public void OnPlayerKeyStateChange(Player player, Keys newKeys, Keys oldKeys, IInteractionPointService interactionPointService)
        {
            if (newKeys.HasFlag(Keys.Yes) && !oldKeys.HasFlag(Keys.Yes))
            {
                interactionPointService.InteractAtNearestPoint(player);
            }
        }
    }
}
