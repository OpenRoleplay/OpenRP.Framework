using Microsoft.Extensions.Logging;
using OpenRP.Framework.Database.Models;
using OpenRP.Framework.Features.FishMarkets.Components;
using OpenRP.Framework.Features.Properties.Services;
using OpenRP.Framework.Shared;
using OpenRP.Framework.Shared.Chat.Enums;
using OpenRP.Framework.Shared.Chat.Extensions;
using OpenRP.Framework.Shared.Dialogs;
using OpenRP.Framework.Shared.Dialogs.Enums;
using OpenRP.Framework.Shared.Dialogs.Extensions;
using OpenRP.Framework.Shared.Dialogs.Helpers;
using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Features.FishMarkets.Services.Dialogs
{
    /// <summary>
    /// The fish market menus. One file per flow: selling (with the owner's storage and paying account) and the editor.
    /// </summary>
    public partial class FishMarketDialogService : IFishMarketDialogService
    {
        private const string EditorTitle = "Fish Markets";

        private readonly IDialogService _dialogService;
        private readonly IFishMarketService _fishMarketService;
        private readonly IFishMarketEditorService _fishMarketEditorService;
        private readonly IPropertyEditorService _propertyEditorService;
        private readonly IPropertyOwnershipService _propertyOwnershipService;
        private readonly ILogger<FishMarketDialogService> _logger;

        public FishMarketDialogService(IDialogService dialogService, IFishMarketService fishMarketService, IFishMarketEditorService fishMarketEditorService,
            IPropertyEditorService propertyEditorService, IPropertyOwnershipService propertyOwnershipService, ILogger<FishMarketDialogService> logger)
        {
            _dialogService = dialogService;
            _fishMarketService = fishMarketService;
            _fishMarketEditorService = fishMarketEditorService;
            _propertyEditorService = propertyEditorService;
            _propertyOwnershipService = propertyOwnershipService;
            _logger = logger;
        }

        /// <summary>
        /// The accounts that may pay, for the owner at a sell point and for admins in the editor.
        /// </summary>
        private void OpenPayingAccountPicker(Player player, FishMarket market, string title, Action onBack)
        {
            List<BankAccountModel> accounts = _fishMarketService.GetPayableAccounts(market);
            if (accounts.Count == 0)
            {
                ShowMessage(player, title, "Paying account", GetNoPayableAccountText(market), onBack);
                return;
            }

            BetterTablistDialog dialog = new BetterTablistDialog("Pick", "Back", 2);
            dialog.SetTitle(TitleType.Children, title, "Paying account");
            dialog.AddHeaders("Account", "Balance");
            Dictionary<int, BankAccountModel> accountsByRow = new Dictionary<int, BankAccountModel>();
            foreach (BankAccountModel account in accounts)
            {
                accountsByRow[dialog.AddRow($"{account.Name} {ChatColor.LightGray}({account.Oban})", _fishMarketService.FormatMoney(market, account.Balance))] = account;
            }

            _dialogService.ShowIgnoringDisconnect(player, dialog, response =>
            {
                if (response.Response == DialogResponse.LeftButton && accountsByRow.TryGetValue(response.ItemIndex, out BankAccountModel? account))
                {
                    SendResult(player, _fishMarketService.SetPayingAccount(market, account.Id), $"{account.Name} now pays for the fish.");
                }
                onBack();
            });
        }

        private string GetNoPayableAccountText(FishMarket market)
        {
            if (!_fishMarketService.GetCurrencyId(market).HasValue)
            {
                return "The market has no currency yet: its property needs a jurisdiction with a currency. An admin sets it in /editproperties.";
            }

            bool isFactionOwned = _fishMarketService.GetProperty(market)?.GetOwnerFactionId().HasValue == true;
            return isFactionOwned
                ? "The owning faction has no open bank account in the market's currency. Members with the bank permission can open one at a bank."
                : "The property has no open bank account in the market's currency. The owner can open one at a bank teller, or an admin in /editbanks.";
        }

        private string GetPayingAccountText(FishMarket market)
        {
            BankAccountModel? account = _fishMarketService.GetPayingAccount(market);
            return account == null ? "None picked" : $"{account.Name} ({_fishMarketService.FormatMoney(market, account.Balance)})";
        }

        private void ShowMessage(Player player, string title, string subtitle, string text, Action onClose)
        {
            BetterMessageDialog messageDialog = new BetterMessageDialog("Back");
            messageDialog.SetTitle(TitleType.Children, title, subtitle);
            messageDialog.SetContent(text);
            _dialogService.ShowIgnoringDisconnect(player, messageDialog, _ => onClose());
        }

        private void ShowConfirmation(Player player, string title, string question, Action onConfirmed, Action onCancelled)
        {
            BetterMessageDialog confirmationDialog = new BetterMessageDialog(DialogHelper.Yes, DialogHelper.No);
            confirmationDialog.SetTitle(TitleType.Children, EditorTitle, title);
            confirmationDialog.SetContent(question);
            _dialogService.ShowIgnoringDisconnect(player, confirmationDialog, response =>
            {
                if (response.Response == DialogResponse.LeftButton)
                {
                    onConfirmed();
                    return;
                }
                onCancelled();
            });
        }

        private void OpenInput(Player player, string title, string prompt, Action<string> onEntered, Action onBack)
        {
            BetterInputDialog inputDialog = new BetterInputDialog("Continue", "Back");
            inputDialog.SetTitle(TitleType.Children, EditorTitle, title);
            inputDialog.SetContent(prompt);
            _dialogService.ShowIgnoringDisconnect(player, inputDialog, response =>
            {
                if (response.Response != DialogResponse.LeftButton)
                {
                    onBack();
                    return;
                }
                onEntered(response.InputText ?? string.Empty);
            });
        }

        private static void SendResult(Player player, string? error, string successMessage)
        {
            if (error != null)
            {
                player.SendPlayerInfoMessage(PlayerInfoMessageType.ERROR, error);
                return;
            }
            player.SendPlayerInfoMessage(PlayerInfoMessageType.INFO, successMessage);
        }
    }
}
