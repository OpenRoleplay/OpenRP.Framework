using OpenRP.Framework.Features.Commands.Attributes;
using OpenRP.Framework.Features.FishMarkets.Components;
using OpenRP.Framework.Features.FishMarkets.Services;
using OpenRP.Framework.Features.FishMarkets.Services.Dialogs;
using OpenRP.Framework.Shared.Chat.Enums;
using OpenRP.Framework.Shared.Chat.Extensions;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Features.FishMarkets.Commands
{
    public class SellFishCommand : ISystem
    {
        [ServerCommand(PermissionGroups = new string[] { "Default" },
            Description = "Sell your fish at a fish market. Pressing Y there does the same.",
            CommandGroups = new string[] { "Jobs", "Fishing" })]
        public void SellFish(Player player, IFishMarketService fishMarketService, IFishMarketDialogService fishMarketDialogService)
        {
            FishSellPoint? point = fishMarketService.GetNearbySellPoint(player);
            if (point == null)
            {
                player.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, "You aren't at a fish market.");
                return;
            }

            fishMarketDialogService.OpenSellPoint(player, point);
        }
    }
}
