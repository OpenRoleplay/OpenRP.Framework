# WorldVisuals

Brings back parts of GTA San Andreas' world that SA-MP leaves out. For now that's the grass, for every player. It needs the Open Extensions component on the server and its client plugin on the player's side; without either, the world looks as in plain SA-MP.

## How it works

1. **At startup,** `WorldVisualsSystem` turns GTA SA's grass on for everyone (`SetSkyFeatureForAll(SkyFeature.Grass, true)`).
2. **The component keeps that setting** and sends it to each player whose plugin connects, also players who join later.
   - **Why at startup, not per player:** one setting for everyone covers every join, so nothing has to run on connect.
3. **Each player can turn it off** in `/settings` ([AccountSettings](account-settings.md)). That value is set per player on login, and it wins over the one for everyone.
4. **No component, no change.** When the server didn't load the component, the system does nothing.
   - **Why:** the component isn't public, so a server running the Framework without it must keep working.

## Known limitations

- **Players without the client plugin** see no grass, as in plain SA-MP.
- **Grass is a `SkyFeature`.** The component groups it with the sun, moon, stars, clouds, rainbow and procedural objects, so the call is the sky feature one.

## Deep dive

- **Code:** `Features/WorldVisuals/`.
- **Systems:** `WorldVisualsSystem` handles `OnGameModeInit`.
- **Services used:** `IOpenExtensionsService` from the `OpenRP.OpenMp.OpenExtensions` package, which the host registers with `AddOpenExtensions()` (see [Getting started](../getting-started.md)).

Want more? → [Hud](hud.md) · [Getting started](../getting-started.md)
