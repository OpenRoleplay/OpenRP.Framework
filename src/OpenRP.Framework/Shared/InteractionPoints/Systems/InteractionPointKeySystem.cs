using OpenRP.Framework.Shared.InteractionPoints.Services;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Shared.InteractionPoints.Systems
{
    public class InteractionPointKeySystem : ISystem
    {
        /// <summary>
        /// Y uses the interaction point the player stands at, the same as its command, unless a feature claims the key.
        /// This is the only Y handler, so the claim always wins whatever order handlers run in.
        /// </summary>
        [Event]
        public void OnPlayerKeyStateChange(Player player, Keys newKeys, Keys oldKeys, IInteractionPointService interactionPointService)
        {
            if (newKeys.HasFlag(Keys.Yes) && !oldKeys.HasFlag(Keys.Yes))
            {
                interactionPointService.UseInteractionKey(player);
            }
        }
    }
}
