using OpenRP.Framework.Features.FishMarkets.Components;
using OpenRP.Framework.Features.FishMarkets.Services;
using OpenRP.Framework.Features.FishMarkets.Services.Dialogs;
using OpenRP.Framework.Shared.ServerEvents.Attributes;
using OpenRP.Framework.Shared.ServerEvents.Entities;
using OpenRP.Framework.Shared.ServerEvents.Entities.EventArgs;

namespace OpenRP.Framework.Features.FishMarkets.Systems
{
    public class FishMarketServerSystem : IServerSystem
    {
        /// <summary>Y at a sell point opens the sell list, the same as /sellfish.</summary>
        [ServerEvent]
        public void OnPlayerInteracted(OnPlayerInteractedEventArgs args, IFishMarketDialogService fishMarketDialogService)
        {
            FishSellPoint? point = args.Point.GetComponent<FishSellPoint>();
            if (point == null)
            {
                return;
            }

            fishMarketDialogService.OpenSellPoint(args.Player, point);
        }

        /// <summary>A deleted property's market goes with it, and sell points inside it move outside.</summary>
        [ServerEvent]
        public void OnPropertyDeleted(OnPropertyDeletedEventArgs args, IFishMarketEditorService fishMarketEditorService)
        {
            fishMarketEditorService.RemoveDeletedProperty(args.PropertyId);
        }
    }
}
