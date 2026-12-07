# Hud

Every player gets the roleplay HUD: everything but the radar. It needs the Open Extensions component on the server and its client plugin on the player's side; without either, the HUD stays as GTA shows it.

## How it works

1. **On connect,** `RoleplayHudSystem` sets the player's HUD to `HudComponents.Roleplay` (every part except the radar).
2. **The component keeps that value** for a player who is still joining and applies it once their plugin connects, and again after a gamemode restart.
   - **Why on connect:** that one call covers the first join and every later reconnect of the plugin, so nothing else has to set it again.
3. **No component, no change.** When the server didn't load the component, the system does nothing.
   - **Why:** the component isn't public, so a server running the Framework without it must keep working.

## Known limitations

- **Players without the client plugin** keep GTA's full HUD, radar included.

## Deep dive

- **Code:** `Features/Hud/`.
- **Systems:** `RoleplayHudSystem` handles `OnPlayerConnect`.
- **Services used:** `IOpenExtensionsService` from the `OpenRP.OpenMp.OpenExtensions` package, which the host registers with `AddOpenExtensions()` (see [Getting started](../getting-started.md)).

Want more? → [WorldVisuals](world-visuals.md) · [Getting started](../getting-started.md)
