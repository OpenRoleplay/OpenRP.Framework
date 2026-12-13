using OpenRP.Framework.Features.Factions.Components;
using OpenRP.Framework.Features.Properties.Components;
using OpenRP.Framework.Shared;
using OpenRP.Framework.Shared.Dialogs;
using OpenRP.Framework.Shared.Dialogs.Enums;
using OpenRP.Framework.Shared.Dialogs.Extensions;
using SampSharp.Entities.SAMP;
using System;

namespace OpenRP.Framework.Features.Properties.Services.Dialogs
{
    /// <summary>
    /// The "Owner" row: nobody, a character (by id or full name) or a faction. A government is a faction too.
    /// </summary>
    public partial class PropertyDialogService
    {
        private void OpenSetPropertyOwner(Player player, Property property, Action onBack)
        {
            BetterListDialog ownerDialog = new BetterListDialog("Choose", "Back");
            ownerDialog.SetTitle(TitleType.Children, PropertiesTitle, $"Owner of {property.GetName()}");
            int nobodyRow = ownerDialog.AddRow("Nobody");
            int characterRow = ownerDialog.AddRow("A character");
            int factionRow = ownerDialog.AddRow("A faction or government");

            void OnOwnerKindChosen(ListDialogResponse response)
            {
                if (response.Response != DialogResponse.LeftButton)
                {
                    onBack();
                }
                else if (response.ItemIndex == nobodyRow)
                {
                    _propertyEditorService.ClearPropertyOwner(property);
                    onBack();
                }
                else if (response.ItemIndex == characterRow)
                {
                    OpenSetPropertyOwnerCharacter(player, property, onBack);
                }
                else if (response.ItemIndex == factionRow)
                {
                    OpenSetPropertyOwnerFaction(player, property, onBack);
                }
            }

            _dialogService.ShowIgnoringDisconnect(player, ownerDialog, OnOwnerKindChosen);
        }

        private void OpenSetPropertyOwnerCharacter(Player player, Property property, Action onBack)
        {
            void SetOwner(string text)
            {
                (ulong? characterId, string? error) = _characterService.FindCharacterId(text);
                if (error != null)
                {
                    ShowMessage(player, "Not possible", error, () => OpenSetPropertyOwnerCharacter(player, property, onBack));
                    return;
                }

                _propertyEditorService.SetPropertyOwnerCharacter(property, characterId!.Value);
                onBack();
            }

            OpenNameInput(player, $"Owner of {property.GetName()}", $"Enter the character id or full name (First Last) of the new owner of {ChatColor.Highlight}{property.GetName()}{ChatColor.White}:", SetOwner, onBack);
        }

        private void OpenSetPropertyOwnerFaction(Player player, Property property, Action onBack)
        {
            void SetOwner(Faction? faction)
            {
                if (faction != null)
                {
                    _propertyEditorService.SetPropertyOwnerFaction(property, faction.GetId());
                }
                onBack();
            }

            _factionDialogService.OpenFactionPicker(player, $"Owner of {property.GetName()}", null, SetOwner, onBack);
        }
    }
}
