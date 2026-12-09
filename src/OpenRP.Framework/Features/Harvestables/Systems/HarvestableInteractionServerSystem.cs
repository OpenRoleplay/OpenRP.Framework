using OpenRP.Framework.Features.Harvestables.Services;
using OpenRP.Framework.Shared.ServerEvents.Attributes;
using OpenRP.Framework.Shared.ServerEvents.Entities;
using OpenRP.Framework.Shared.ServerEvents.Entities.EventArgs;

namespace OpenRP.Framework.Features.Harvestables.Systems
{
    public class HarvestableInteractionServerSystem : IServerSystem
    {
        /// <summary>Y at a plant starts harvesting it, the same as /harvest with its resource.</summary>
        [ServerEvent]
        public void OnPlayerInteracted(OnPlayerInteractedEventArgs args, IHarvestableService harvestableService)
        {
            harvestableService.BeginHarvestAt(args.Player, args.Point);
        }
    }
}
