using OpenRP.Framework.Features.FishMarkets.Components;
using OpenRP.Framework.Features.FishMarkets.Entities;
using OpenRP.Framework.Features.Properties.Components;
using OpenRP.Framework.Shared;
using OpenRP.Framework.Shared.Dialogs;
using OpenRP.Framework.Shared.Dialogs.Enums;
using OpenRP.Framework.Shared.Dialogs.Extensions;
using SampSharp.Entities.SAMP;
using System.Globalization;

namespace OpenRP.Framework.Features.FishMarkets.Services.Dialogs
{
    /// <summary>
    /// /editfishmarkets: make a property a fish market, set its price per gram and paying account, and place its sell
    /// points where the admin stands.
    /// </summary>
    public partial class FishMarketDialogService
    {
        private const decimal GramsPerKilogram = 1000m;

        public void OpenEditor(Player player)
        {
            BetterListDialog marketsDialog = new BetterListDialog("Choose", "Close");
            marketsDialog.SetTitle(TitleType.Children, EditorTitle);
            int createRow = marketsDialog.AddRow($"{ChatColor.CornflowerBlue}Create a fish market");
            FishSellPoint? nearbyPoint = _fishMarketService.GetNearbySellPoint(player);
            int? nearbyPointRow = nearbyPoint == null ? null : marketsDialog.AddRow($"{ChatColor.CornflowerBlue}Sell point I'm standing at: {ChatColor.White}{GetSellPointLabel(nearbyPoint)}");
            Dictionary<int, FishMarket> marketsByRow = new Dictionary<int, FishMarket>();
            foreach (FishMarket market in _fishMarketService.GetMarkets().OrderBy(market => _fishMarketService.GetMarketName(market), StringComparer.OrdinalIgnoreCase))
            {
                marketsByRow[marketsDialog.AddRow(GetMarketLabel(market))] = market;
            }

            _dialogService.ShowIgnoringDisconnect(player, marketsDialog, response =>
            {
                Action reopenEditor = () => OpenEditor(player);
                if (response.Response != DialogResponse.LeftButton)
                    return;
                if (response.ItemIndex == createRow)
                    OpenCreateMarket(player, reopenEditor);
                else if (response.ItemIndex == nearbyPointRow && nearbyPoint != null)
                    OpenSellPointActions(player, nearbyPoint, reopenEditor);
                else if (marketsByRow.TryGetValue(response.ItemIndex, out FishMarket? market))
                    OpenMarketActions(player, market, reopenEditor);
            });
        }

        private void OpenCreateMarket(Player player, Action onBack)
        {
            List<Property> properties = _propertyEditorService.GetProperties()
                .Where(property => _fishMarketService.GetMarketOfProperty(property.GetId()) == null)
                .ToList();
            if (properties.Count == 0)
            {
                ShowMessage(player, EditorTitle, "Create a fish market", "Every property is a fish market already, or there are no properties. Create one in /editproperties first.", onBack);
                return;
            }

            BetterListDialog propertiesDialog = new BetterListDialog("Choose", "Back");
            propertiesDialog.SetTitle(TitleType.Children, EditorTitle, "Which property buys fish?");
            Dictionary<int, Property> propertiesByRow = new Dictionary<int, Property>();
            foreach (Property property in properties)
            {
                propertiesByRow[propertiesDialog.AddRow($"{property.GetName()} {ChatColor.LightGray}(#{property.GetId()})")] = property;
            }

            _dialogService.ShowIgnoringDisconnect(player, propertiesDialog, response =>
            {
                if (response.Response != DialogResponse.LeftButton || !propertiesByRow.TryGetValue(response.ItemIndex, out Property? property))
                {
                    onBack();
                    return;
                }

                (FishMarket? market, string? error) = _fishMarketEditorService.CreateMarket(property);
                if (error != null)
                {
                    ShowMessage(player, EditorTitle, "Not possible", error, onBack);
                    return;
                }
                OpenMarketActions(player, market!, onBack);
            });
        }

        private void OpenMarketActions(Player player, FishMarket market, Action onBack)
        {
            if (market.IsDeleted())
            {
                ShowMessage(player, EditorTitle, "Fish market", "This fish market has been deleted.", onBack);
                return;
            }

            string name = _fishMarketService.GetMarketName(market);
            List<FishSellPoint> points = market.GetSellPoints();
            BetterListDialog actionsDialog = new BetterListDialog("Choose", "Back");
            actionsDialog.SetTitle(TitleType.Children, EditorTitle, name);
            int priceRow = actionsDialog.AddRow($"Price: {ChatColor.Highlight}{GetPriceText(market)}");
            int currencyRow = actionsDialog.AddRow($"Currency: {ChatColor.Highlight}{GetCurrencyText(market)}{ChatColor.LightGray} (from the property's jurisdiction)");
            int ownerRow = actionsDialog.AddRow($"Owner: {ChatColor.Highlight}{GetOwnerName(market)}{ChatColor.LightGray} (set in /editproperties)");
            int accountRow = actionsDialog.AddRow($"Paying account: {ChatColor.Highlight}{GetPayingAccountText(market)}");
            int storageRow = actionsDialog.AddRow($"Storage: {ChatColor.Highlight}{GetStorageText(market)}{ChatColor.LightGray} (owners open it at a sell point)");
            int addPointRow = actionsDialog.AddRow("Add a sell point here");
            int deleteRow = actionsDialog.AddRow("Delete");
            Dictionary<int, FishSellPoint> pointsByRow = new Dictionary<int, FishSellPoint>();
            foreach (FishSellPoint point in points)
            {
                pointsByRow[actionsDialog.AddRow(GetSellPointLabel(point))] = point;
            }

            _dialogService.ShowIgnoringDisconnect(player, actionsDialog, response =>
            {
                Action reopenActions = () => OpenMarketActions(player, market, onBack);
                if (response.Response != DialogResponse.LeftButton)
                    onBack();
                else if (response.ItemIndex == priceRow)
                    OpenSetPrice(player, market, reopenActions);
                else if (response.ItemIndex == accountRow)
                    OpenPayingAccountPicker(player, market, EditorTitle, reopenActions);
                else if (response.ItemIndex == addPointRow)
                    OpenAddSellPoint(player, market, reopenActions);
                else if (response.ItemIndex == deleteRow)
                    OpenDeleteMarket(player, market, onBack, reopenActions);
                else if (pointsByRow.TryGetValue(response.ItemIndex, out FishSellPoint? point))
                    OpenSellPointActions(player, point, reopenActions);
                else if (response.ItemIndex == currencyRow || response.ItemIndex == ownerRow || response.ItemIndex == storageRow)
                    reopenActions();
            });
        }

        private void OpenSetPrice(Player player, FishMarket market, Action onBack)
        {
            void SetPrice(string text)
            {
                decimal? pricePerGram = ParsePositiveDecimal(text);
                string? error = pricePerGram.HasValue ? _fishMarketEditorService.SetPricePerGram(market, pricePerGram.Value) : "Enter a number, for example 0.004.";
                if (error != null)
                {
                    ShowMessage(player, EditorTitle, "Not possible", error, () => OpenSetPrice(player, market, onBack));
                    return;
                }
                onBack();
            }

            OpenInput(player, "Price per gram", $"Enter what {ChatColor.Highlight}{_fishMarketService.GetMarketName(market)}{ChatColor.White} pays per gram of fish, in {GetCurrencyText(market)}. For example 0.004 pays 4 per kg. Enter 0 to stop buying.", SetPrice, onBack);
        }

        private void OpenAddSellPoint(Player player, FishMarket market, Action onBack)
        {
            void Add(string text)
            {
                float? range = ParseRange(text);
                (FishSellPoint? point, string? error) = range.HasValue
                    ? _fishMarketEditorService.AddSellPoint(market, player, range.Value)
                    : (null, "Enter a number, for example 3.");
                if (error != null)
                {
                    ShowMessage(player, EditorTitle, "Not possible", error, () => OpenAddSellPoint(player, market, onBack));
                    return;
                }
                OpenSellPointActions(player, point!, onBack);
            }

            OpenInput(player, "Add a sell point", $"The sell point is placed where you stand. Enter how near players have to be to sell, in metres: {FishMarketSettings.DefaultSellPointRange} inside a shop, about 15 for an outdoor market.", Add, onBack);
        }

        private void OpenSellPointActions(Player player, FishSellPoint point, Action onBack)
        {
            if (point.IsDeleted())
            {
                ShowMessage(player, EditorTitle, "Sell point", "This sell point has been deleted.", onBack);
                return;
            }

            BetterListDialog actionsDialog = new BetterListDialog("Choose", "Back");
            actionsDialog.SetTitle(TitleType.Children, EditorTitle, GetSellPointLabel(point));
            int moveRow = actionsDialog.AddRow("Move here");
            int rangeRow = actionsDialog.AddRow($"Range: {ChatColor.Highlight}{point.GetRange().ToString("0.#", CultureInfo.InvariantCulture)} m");
            int goToRow = actionsDialog.AddRow("Go to");
            int deleteRow = actionsDialog.AddRow("Delete");

            _dialogService.ShowIgnoringDisconnect(player, actionsDialog, response =>
            {
                Action reopenActions = () => OpenSellPointActions(player, point, onBack);
                if (response.Response != DialogResponse.LeftButton)
                    onBack();
                else if (response.ItemIndex == moveRow)
                    MoveSellPointHere(player, point, reopenActions);
                else if (response.ItemIndex == rangeRow)
                    OpenSetRange(player, point, reopenActions);
                else if (response.ItemIndex == goToRow)
                    _fishMarketEditorService.MovePlayerToSellPoint(player, point);
                else if (response.ItemIndex == deleteRow)
                    OpenDeleteSellPoint(player, point, onBack, reopenActions);
            });
        }

        private void MoveSellPointHere(Player player, FishSellPoint point, Action onDone)
        {
            _fishMarketEditorService.MoveSellPointToPlayer(point, player);
            onDone();
        }

        private void OpenSetRange(Player player, FishSellPoint point, Action onBack)
        {
            void SetRange(string text)
            {
                float? range = ParseRange(text);
                string? error = range.HasValue ? _fishMarketEditorService.SetSellPointRange(point, range.Value) : "Enter a number, for example 3.";
                if (error != null)
                {
                    ShowMessage(player, EditorTitle, "Not possible", error, () => OpenSetRange(player, point, onBack));
                    return;
                }
                onBack();
            }

            OpenInput(player, "Range", "Enter how near players have to be to sell here, in metres:", SetRange, onBack);
        }

        private void OpenDeleteSellPoint(Player player, FishSellPoint point, Action onDeleted, Action onBack)
        {
            void Delete()
            {
                _fishMarketEditorService.DeleteSellPoint(point);
                onDeleted();
            }

            ShowConfirmation(player, "Delete sell point", "Are you sure you want to delete this sell point?", Delete, onBack);
        }

        private void OpenDeleteMarket(Player player, FishMarket market, Action onDeleted, Action onBack)
        {
            void Delete()
            {
                string? error = _fishMarketEditorService.DeleteMarket(market);
                if (error != null)
                {
                    ShowMessage(player, EditorTitle, "Not possible", error, onBack);
                    return;
                }
                onDeleted();
            }

            ShowConfirmation(player, "Delete fish market", $"Are you sure {ChatColor.Highlight}{_fishMarketService.GetMarketName(market)}{ChatColor.White} should stop being a fish market? Its sell points and its empty storage are deleted.", Delete, onBack);
        }

        private string GetMarketLabel(FishMarket market)
        {
            int pointCount = market.GetSellPoints().Count;
            string points = pointCount == 1 ? "1 sell point" : $"{pointCount} sell points";
            return $"{_fishMarketService.GetMarketName(market)} {ChatColor.LightGray}(#{market.GetId()}) - {points}, {GetPriceText(market)}";
        }

        private string GetSellPointLabel(FishSellPoint point)
        {
            FishMarket? market = point.GetMarket();
            string marketName = market == null ? "Unknown market" : _fishMarketService.GetMarketName(market);
            ulong? insidePropertyId = point.GetInsidePropertyId();
            string where = insidePropertyId.HasValue ? $"inside {_propertyEditorService.GetProperty(insidePropertyId.Value)?.GetName() ?? "a property"}" : "outside";
            return $"{marketName}: sell point {ChatColor.LightGray}#{point.GetId()}, {where}{ChatColor.White}";
        }

        private string GetPriceText(FishMarket market)
        {
            decimal pricePerGram = market.GetPricePerGram();
            if (pricePerGram <= 0)
            {
                return "Not buying";
            }
            return $"{pricePerGram.ToString("0.######", CultureInfo.InvariantCulture)} per gram ({_fishMarketService.FormatMoney(market, pricePerGram * GramsPerKilogram)} per kg)";
        }

        private string GetCurrencyText(FishMarket market)
        {
            return _fishMarketService.GetCurrencyName(market) ?? "None: set the property's jurisdiction first";
        }

        private string GetOwnerName(FishMarket market)
        {
            Property? property = _fishMarketService.GetProperty(market);
            return property == null ? "Unknown" : _propertyOwnershipService.GetOwnerName(property);
        }

        private static decimal? ParsePositiveDecimal(string text)
        {
            string cleaned = text.Trim().TrimStart('$');
            return decimal.TryParse(cleaned, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal value) ? value : null;
        }

        private static float? ParseRange(string text)
        {
            return float.TryParse(text.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out float value) ? value : null;
        }
    }
}
