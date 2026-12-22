# Screen fades

`IScreenFadeService` fades a player's screen to black and back, so they don't see what they shouldn't, such as an interior loading.

## How to use it

```csharp
player.ToggleControllable(false);
await screenFadeService.FadeOut(player);
// move the player, wait for the world to load...
if (!player.IsComponentAlive) return;
player.ToggleControllable(true);
await screenFadeService.FadeIn(player);
```

Start it from the main thread with `await`. `FadeOut` and `FadeIn` stop early when the player leaves, so check `player.IsComponentAlive` after each `await` before you use the player.

If something can go wrong between the two, call `Clear(player)` in a `finally`: it removes the black at once, and does nothing when the screen isn't faded.

## How it works

1. **One black box per player:** a full-screen player textdraw, made at the first fade and kept in a `ScreenFade` component on the player. It goes away with the player.
2. **8 steps of 40 ms** change the box's alpha, about a third of a second each way. `FadeIn` hides the box at the end.
   - **Why steps instead of a timer:** an `await Task.Delay` between steps returns to the main thread by itself, see [Threading](../architecture/threading.md).
3. **Used by** [Properties](../features/properties.md) when going through a door.
   - **Why in Shared:** death, teleports and cutscenes will want the same fade.

Want more? → [Threading](../architecture/threading.md) · [Server events](server-events.md)
