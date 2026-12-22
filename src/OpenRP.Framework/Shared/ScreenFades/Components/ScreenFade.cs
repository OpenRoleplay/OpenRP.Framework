using SampSharp.Entities;
using SampSharp.Entities.SAMP;

namespace OpenRP.Framework.Shared.ScreenFades.Components
{
    /// <summary>
    /// The player's full-screen black box, on the player's entity. Made the first time the player's screen fades and
    /// kept for later fades.
    /// </summary>
    public class ScreenFade : Component
    {
        private readonly PlayerTextDraw _box;

        public ScreenFade(PlayerTextDraw box)
        {
            _box = box;
        }

        /// <summary>The black box textdraw, to show, recolour or hide.</summary>
        public PlayerTextDraw GetBox()
        {
            return _box;
        }
    }
}
