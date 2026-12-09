using OpenRP.Framework.Features.ChickenCoops.Components;
using OpenRP.Framework.Features.ChickenCoops.Services;
using OpenRP.Framework.Shared.ServerEvents.Attributes;
using OpenRP.Framework.Shared.ServerEvents.Entities;
using OpenRP.Framework.Shared.ServerEvents.Entities.EventArgs;

namespace OpenRP.Framework.Features.ChickenCoops.Systems
{
    public class ChickenCoopInteractionServerSystem : IServerSystem
    {
        /// <summary>Y at a chicken coop starts collecting an egg, the same as /collectegg.</summary>
        [ServerEvent]
        public void OnPlayerInteracted(OnPlayerInteractedEventArgs args, IChickenCoopService chickenCoopService)
        {
            ChickenCoop? coop = args.Point.GetComponent<ChickenCoop>();
            if (coop == null)
            {
                return;
            }

            chickenCoopService.BeginCollectEgg(args.Player, coop);
        }
    }
}
