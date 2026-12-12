using Microsoft.Extensions.Logging;
using OpenRP.Framework.Features.FishMarkets.Components;
using OpenRP.Framework.Features.FishMarkets.Entities;
using OpenRP.Framework.Features.Inventories.Components;
using OpenRP.Framework.Shared;
using OpenRP.Framework.Shared.Chat.Enums;
using OpenRP.Framework.Shared.Chat.Extensions;
using OpenRP.Framework.Shared.Dialogs;
using OpenRP.Framework.Shared.Dialogs.Enums;
using OpenRP.Framework.Shared.Dialogs.Extensions;
using OpenRP.Framework.Shared.Weights.Helpers;
using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Features.FishMarkets.Services.Dialogs
{
    /// <summary>
    /// At a sell point: selling, and for the market's managers its storage and paying account. Every answer checks
    /// again that the player is still at the point, because they can walk off while a dialog is open.
    /// </summary>
    public partial class FishMarketDialogService
    {
        public void OpenSellPoint(Player player, FishSellPoint point)
        {
            FishMarket? market = GetMarketAtPoint(player, point);
            if (market == null)
            {
                return;
            }

            bool isManager = _fishMarketService.IsPlayerMarketManager(player, market);
            List<InventoryItem> fish = _fishMarketService.GetPlayerFish(player);
            List<InventoryItem> netFish = _fishMarketService.GetNetFish(player);
            if (fish.Count == 0 && netFish.Count == 0 && !isManager)
            {
                player.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, "You have no fish to sell: none on you, and no fish in a Reefer net of yours here.");
                return;
            }

            BetterTablistDialog dialog = new BetterTablistDialog("Select", "Close", 3);
            dialog.SetTitle(TitleType.Children, _fishMarketService.GetMarketName(market));
            dialog.AddHeaders("Fish", "Weight", "Price");
            int? sellAllRow = fish.Count == 0 ? null : AddSellAllRow(dialog, market, fish, $"Sell all {fish.Count} fish");
            int? sellNetRow = netFish.Count == 0 ? null : AddSellAllRow(dialog, market, netFish, $"Sell all {netFish.Count} fish from the Reefer's net");
            int? storageRow = isManager ? dialog.AddRow($"{ChatColor.CornflowerBlue}Fish storage", GetStorageText(market), string.Empty) : null;
            int? accountRow = isManager ? dialog.AddRow($"{ChatColor.CornflowerBlue}Paying account", GetPayingAccountText(market), string.Empty) : null;
            Func<InventoryItem, string> getPrice = item => _fishMarketService.FormatMoney(market, _fishMarketService.GetPrice(market, item.GetTotalWeight()));
            Dictionary<int, InventoryItem> fishByRow = AddFishRows(dialog, fish, getPrice);
            int netRowsLeft = Math.Max(0, FishMarketSettings.MaxFishDialogRows - fishByRow.Count);
            Dictionary<int, InventoryItem> netFishByRow = AddFishRows(dialog, netFish.Take(netRowsLeft).ToList(), getPrice, " (net)");

            _dialogService.ShowIgnoringDisconnect(player, dialog, response =>
            {
                if (response.Response != DialogResponse.LeftButton || GetMarketAtPoint(player, point) == null)
                    return;
                if (response.ItemIndex == sellAllRow)
                    _ = SellAndReportAsync(player, point, _fishMarketService.GetPlayerFish(player), fromNet: false);
                else if (response.ItemIndex == sellNetRow)
                    _ = SellAndReportAsync(player, point, _fishMarketService.GetNetFish(player), fromNet: true);
                else if (response.ItemIndex == storageRow)
                    OpenStorage(player, point, market);
                else if (response.ItemIndex == accountRow)
                    OpenOwnerPayingAccount(player, point, market);
                else if (fishByRow.TryGetValue(response.ItemIndex, out InventoryItem? item))
                    _ = SellAndReportAsync(player, point, new[] { item }, fromNet: false);
                else if (netFishByRow.TryGetValue(response.ItemIndex, out InventoryItem? netItem))
                    _ = SellAndReportAsync(player, point, new[] { netItem }, fromNet: true);
            });
        }

        private int AddSellAllRow(BetterTablistDialog dialog, FishMarket market, List<InventoryItem> fish, string label)
        {
            uint totalWeight = (uint)fish.Sum(item => (long)item.GetTotalWeight());
            string price = _fishMarketService.FormatMoney(market, _fishMarketService.GetPrice(market, totalWeight));
            return dialog.AddRow($"{ChatColor.CornflowerBlue}{label}", WeightText.GetWeightText(totalWeight), price);
        }

        /// <summary>
        /// Not awaited by the dialog; errors are logged here so they aren't lost.
        /// </summary>
        private async Task SellAndReportAsync(Player player, FishSellPoint point, IReadOnlyList<InventoryItem> fish, bool fromNet)
        {
            try
            {
                (bool sold, string message) = fromNet
                    ? await _fishMarketService.SellNetFishAsync(player, point, fish)
                    : await _fishMarketService.SellFishAsync(player, point, fish);
                if (player.IsComponentAlive)
                {
                    player.SendPlayerInfoMessage(sold ? PlayerInfoMessageType.INFO : PlayerInfoMessageType.ERROR, message);
                }
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Selling fish at a fish market failed.");
            }
        }

        private void OpenStorage(Player player, FishSellPoint point, FishMarket market)
        {
            Inventory? storage = CanStillManage(player, point, market) ? _fishMarketService.GetStorage(market) : null;
            if (storage == null)
            {
                return;
            }

            BetterTablistDialog dialog = new BetterTablistDialog("Select", "Back", 2);
            dialog.SetTitle(TitleType.Children, _fishMarketService.GetMarketName(market), $"Fish storage ({GetStorageText(market)})");
            dialog.AddHeaders("Fish", "Weight");
            int putRow = dialog.AddRow($"{ChatColor.CornflowerBlue}Put a fish in", string.Empty);
            Dictionary<int, InventoryItem> fishByRow = AddFishRows(dialog, storage.GetInventoryItems(), null);

            _dialogService.ShowIgnoringDisconnect(player, dialog, response =>
            {
                if (response.Response != DialogResponse.LeftButton)
                    OpenSellPoint(player, point);
                else if (response.ItemIndex == putRow)
                    OpenPutFish(player, point, market);
                else if (fishByRow.TryGetValue(response.ItemIndex, out InventoryItem? fish))
                    TakeFish(player, point, market, fish);
            });
        }

        private void OpenPutFish(Player player, FishSellPoint point, FishMarket market)
        {
            List<InventoryItem> ownFish = _fishMarketService.GetPlayerFish(player);
            if (ownFish.Count == 0)
            {
                player.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, "You aren't carrying any fish.");
                OpenStorage(player, point, market);
                return;
            }

            BetterTablistDialog dialog = new BetterTablistDialog("Put In", "Back", 2);
            dialog.SetTitle(TitleType.Children, _fishMarketService.GetMarketName(market), "Put a fish in");
            dialog.AddHeaders("Fish", "Weight");
            Dictionary<int, InventoryItem> fishByRow = AddFishRows(dialog, ownFish, null);

            _dialogService.ShowIgnoringDisconnect(player, dialog, response =>
            {
                if (response.Response == DialogResponse.LeftButton && fishByRow.TryGetValue(response.ItemIndex, out InventoryItem? fish) && CanStillManage(player, point, market))
                {
                    SendResult(player, _fishMarketService.PutFishInStorage(player, market, fish), "You put the fish in the storage.");
                }
                OpenStorage(player, point, market);
            });
        }

        private void TakeFish(Player player, FishSellPoint point, FishMarket market, InventoryItem fish)
        {
            if (CanStillManage(player, point, market))
            {
                SendResult(player, _fishMarketService.TakeFishFromStorage(player, market, fish), "You took the fish from the storage.");
            }
            OpenStorage(player, point, market);
        }

        private void OpenOwnerPayingAccount(Player player, FishSellPoint point, FishMarket market)
        {
            if (CanStillManage(player, point, market))
            {
                OpenPayingAccountPicker(player, market, _fishMarketService.GetMarketName(market), () => OpenSellPoint(player, point));
            }
        }

        private FishMarket? GetMarketAtPoint(Player player, FishSellPoint point)
        {
            FishMarket? market = point.IsComponentAlive ? point.GetMarket() : null;
            if (market == null || market.IsDeleted() || !_fishMarketService.IsPlayerAtSellPoint(player, point))
            {
                player.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, "You're no longer at the fish market.");
                return null;
            }
            return market;
        }

        /// <summary>
        /// While a dialog is open the player can walk off or lose the right to run the market.
        /// </summary>
        private bool CanStillManage(Player player, FishSellPoint point, FishMarket market)
        {
            if (GetMarketAtPoint(player, point) == null)
            {
                return false;
            }
            if (!_fishMarketService.IsPlayerMarketManager(player, market))
            {
                player.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, "You can no longer run this fish market.");
                return false;
            }
            return true;
        }

        private string GetStorageText(FishMarket market)
        {
            Inventory? storage = _fishMarketService.GetStorage(market);
            if (storage == null)
            {
                return "Unavailable";
            }

            uint usedWeight = storage.GetMaxWeight() - storage.GetAvailableWeight();
            return $"{WeightText.GetWeightText(usedWeight)} / {WeightText.GetWeightText(FishMarketSettings.StorageMaxWeightInGrams)}";
        }

        /// <summary>
        /// The list is capped, because a dialog can only hold so much text. The price column is left empty when there's
        /// no price to show.
        /// </summary>
        private static Dictionary<int, InventoryItem> AddFishRows(BetterTablistDialog dialog, List<InventoryItem> fish, Func<InventoryItem, string>? getPrice, string nameSuffix = "")
        {
            Dictionary<int, InventoryItem> fishByRow = new Dictionary<int, InventoryItem>();
            foreach (InventoryItem item in fish.Take(FishMarketSettings.MaxFishDialogRows))
            {
                string weight = WeightText.GetWeightText(item.GetTotalWeight());
                string name = item.GetName() + nameSuffix;
                int row = getPrice == null ? dialog.AddRow(name, weight) : dialog.AddRow(name, weight, getPrice(item));
                fishByRow.Add(row, item);
            }
            return fishByRow;
        }
    }
}
