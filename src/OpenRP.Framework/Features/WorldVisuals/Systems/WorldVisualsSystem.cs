using OpenRP.OpenMp.OpenExtensions;
using SampSharp.Entities;

namespace OpenRP.Framework.Features.WorldVisuals.Systems
{
    /// <summary>
    /// Brings back parts of GTA San Andreas' world that SA-MP leaves out, for every player: for now the grass. Needs
    /// the Open Extensions component and, on the player's side, its client plugin; without either nothing changes.
    /// </summary>
    public class WorldVisualsSystem : ISystem
    {
        // A setting for everyone is kept by the component and sent to each player whose plugin connects, also later
        // joiners, so it's set once at startup.
        [Event]
        public void OnGameModeInit(IOpenExtensionsService openExtensions)
        {
            if (!openExtensions.IsAvailable)
            {
                return;
            }
            openExtensions.SetSkyFeatureForAll(SkyFeature.Grass, true);
        }
    }
}
