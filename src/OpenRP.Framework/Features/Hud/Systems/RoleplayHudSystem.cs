using OpenRP.OpenMp.OpenExtensions;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Features.Hud.Systems
{
    /// <summary>
    /// Gives every player the roleplay HUD: everything but the radar. Needs the Open Extensions component and, on the
    /// player's side, its client plugin; without either nothing changes.
    /// </summary>
    public class RoleplayHudSystem : ISystem
    {
        // The component keeps a value set for a player who is still joining and applies it once their plugin
        // connects (and again after a gamemode restart), so connecting is the one moment to set it.
        [Event]
        public void OnPlayerConnect(Player player, IOpenExtensionsService openExtensions)
        {
            if (!openExtensions.IsAvailable)
            {
                return;
            }
            openExtensions.SetPlayerHudComponents(player, HudComponents.Roleplay);
        }
    }
}
