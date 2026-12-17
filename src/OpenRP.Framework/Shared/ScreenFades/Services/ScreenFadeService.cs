using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using OpenRP.Framework.Shared.ScreenFades.Components;
using System.Numerics;
using System.Threading.Tasks;

namespace OpenRP.Framework.Shared.ScreenFades.Services
{
    public class ScreenFadeService : IScreenFadeService
    {
        private const int FadeSteps = 8;
        private const int FadeStepIntervalInMilliseconds = 40;
        private const byte OpaqueAlpha = 255;
        private const float ScreenWidth = 640f;
        private const float ScreenHeight = 480f;
        // A box textdraw is as tall as its letters; this height covers the whole 480-unit screen.
        private const float BoxLetterHeight = 50f;

        private readonly IWorldService _worldService;

        public ScreenFadeService(IWorldService worldService)
        {
            _worldService = worldService;
        }

        public async Task FadeOut(Player player)
        {
            for (int step = 1; step <= FadeSteps; step++)
            {
                if (!ShowBox(player, GetAlpha(step)))
                {
                    return;
                }
                await Task.Delay(FadeStepIntervalInMilliseconds);
            }
        }

        public async Task FadeIn(Player player)
        {
            for (int step = FadeSteps - 1; step >= 0; step--)
            {
                if (!ShowBox(player, GetAlpha(step)))
                {
                    return;
                }
                await Task.Delay(FadeStepIntervalInMilliseconds);
            }
            HideBox(player);
        }

        private static byte GetAlpha(int step)
        {
            return (byte)(OpaqueAlpha * step / FadeSteps);
        }

        /// <summary>
        /// Shows the box at this alpha. False when the player has left.
        /// </summary>
        private bool ShowBox(Player player, byte alpha)
        {
            if (!player.IsComponentAlive)
            {
                return false;
            }

            PlayerTextDraw box = GetOrCreateBox(player);
            box.BoxColor = new Color((byte)0, (byte)0, (byte)0, alpha);
            box.Show(); // A box only changes colour when it's shown again.
            return true;
        }

        private static void HideBox(Player player)
        {
            if (player.IsComponentAlive)
            {
                player.GetComponent<ScreenFade>()?.GetBox().Hide();
            }
        }

        private PlayerTextDraw GetOrCreateBox(Player player)
        {
            ScreenFade? fade = player.GetComponent<ScreenFade>();
            if (fade != null)
            {
                return fade.GetBox();
            }

            PlayerTextDraw box = _worldService.CreatePlayerTextDraw(player, Vector2.Zero, "_", player.Entity);
            box.UseBox = true;
            box.LetterSize = new Vector2(0f, BoxLetterHeight);
            box.TextSize = new Vector2(ScreenWidth, ScreenHeight);
            player.AddComponent<ScreenFade>(box);
            return box;
        }
    }
}
