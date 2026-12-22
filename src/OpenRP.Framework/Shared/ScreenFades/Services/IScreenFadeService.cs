using SampSharp.Entities.SAMP;
using System.Threading.Tasks;

namespace OpenRP.Framework.Shared.ScreenFades.Services
{
    /// <summary>
    /// Fades a player's screen to black and back, for moments the player shouldn't see, such as an interior loading.
    /// Start it from the main thread; it stops early when the player leaves.
    /// </summary>
    public interface IScreenFadeService
    {
        /// <summary>
        /// Fades the player's screen to black in a few steps. The screen stays black until <see cref="FadeIn"/>.
        /// </summary>
        Task FadeOut(Player player);

        /// <summary>
        /// Fades the player's screen from black back to the game in a few steps, then hides the box.
        /// </summary>
        Task FadeIn(Player player);

        /// <summary>
        /// Removes the black at once, for when something went wrong halfway. Does nothing when the screen isn't faded or
        /// the player has left.
        /// </summary>
        void Clear(Player player);
    }
}
