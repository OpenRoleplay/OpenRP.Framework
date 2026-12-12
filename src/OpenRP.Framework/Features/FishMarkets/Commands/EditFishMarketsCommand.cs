using OpenRP.Framework.Features.Commands.Attributes;
using OpenRP.Framework.Features.FishMarkets.Services.Dialogs;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Features.FishMarkets.Commands
{
    public class EditFishMarketsCommand : ISystem
    {
        [ServerCommand(PermissionGroups = new string[] { "Admin" },
            Description = "Make properties fish markets, set their price per gram and paying account, and place their sell points.",
            CommandGroups = new string[] { "Admin", "Fishing" })]
        public void EditFishMarkets(Player player, IFishMarketDialogService fishMarketDialogService)
        {
            fishMarketDialogService.OpenEditor(player);
        }
    }
}
