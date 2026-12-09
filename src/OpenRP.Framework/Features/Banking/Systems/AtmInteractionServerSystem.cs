using OpenRP.Framework.Features.Banking.Components;
using OpenRP.Framework.Features.Banking.Services.Dialogs;
using OpenRP.Framework.Shared.ServerEvents.Attributes;
using OpenRP.Framework.Shared.ServerEvents.Entities;
using OpenRP.Framework.Shared.ServerEvents.Entities.EventArgs;

namespace OpenRP.Framework.Features.Banking.Systems
{
    public class AtmInteractionServerSystem : IServerSystem
    {
        /// <summary>Y at an ATM opens it, the same as /atm.</summary>
        [ServerEvent]
        public void OnPlayerInteracted(OnPlayerInteractedEventArgs args, IBankDialogService bankDialogService)
        {
            Atm? atm = args.Point.GetComponent<Atm>();
            if (atm == null)
            {
                return;
            }

            bankDialogService.OpenAtm(args.Player, atm, null);
        }
    }
}
