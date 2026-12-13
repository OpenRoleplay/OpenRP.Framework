# Interaction points

A spot in the world where a player can do something: a door, an ATM, a dropped item, a chicken coop, a plant. Players walk up, see a label, and press **Y** (on foot) or type the command. This module answers "where is it, am I close enough, which one is nearest"; what happens there stays in the feature that owns the spot.

## What players see

- **A label** with the spot's name and "Press Y or use /command". Coops and plants show their own text (eggs, leaves left).
- **Y and the command do the same,** and always pick the same spot.
- **Several spots within 1 unit of each other** (an item dropped next to an ATM): Y shows a short list to choose from. A single spot opens straight away.
- **Optionally a pickup** marks a spot that nothing in the world shows. It's only a marker: walking into it does nothing. Fish sell points use one.

| Spot | Range | Command | Interior and virtual world |
|---|---|---|---|
| [Property door](../features/properties.md) | 3 | `/enter`, `/exit` | The door's own |
| [ATM](../features/banking/cards-and-atms.md) | 2 | `/atm` | The map object's (-1: every one) |
| [Dropped item](../features/dropped-items.md) | 1.5 | `/pickup` | Every one (dropped items aren't saved per world) |
| [Chicken coop](../features/chicken-coops.md) | 3 | `/collectegg` | Every one |
| [Plant](../features/harvestables.md) | 3 | `/harvest [resource]` | The map object's |
| [Fish sell point](../features/fish-markets.md) | Set per point (3 in a shop, about 15 outdoors), with a $ marker | `/sellfish` | Its own, or its property's world |

**Why Y:** SA-MP syncs only a few keys, and Y is already the action key (fishing uses it for a bite). Players learn one key for everything, with or without Open Extensions.

**While a fish bites,** Y only lands the fish. See [Features that need Y themselves](#features-that-need-y-themselves).

**Why the pickup is only a marker:** a walk-in pickup opens menus by accident when you walk past or stand near it during a scene.

## How it works

1. **The feature puts a point on its own entity** with `IInteractionPointService.SetPoint(entity, options)`: position, interior, virtual world (-1 for any), range, prompt, command, and optionally its own label text and a marker pickup. The label and pickup are made with the point.
2. **The point is rebuilt from the feature's data** whenever that data loads or changes. Nothing about points is saved:
   - **Rows** (doors): from the manager's `OnComponentLoaded`, which also runs after a reload from another server, and after the editor's changes.
   - **Map objects** (ATMs, plants): from the spawn handler's `OnMapObjectSpawned` and `OnMapObjectMoved`.
   - **Runtime spots** (dropped items, coops): when they're created.
3. **Commands** use `GetNearest<T>(player)`: the nearest point in range, in the player's interior and virtual world, whose entity has the feature's component `T`.
4. **Y:** `InteractionPointKeySystem` first lets a feature [claim the key](#features-that-need-y-themselves). Otherwise it picks the nearest point (or asks, when several share the spot) and publishes [`OnPlayerInteracted`](../server-events.md#onplayerinteracted) (`Player`, `Point`). Each feature reacts in its own `[ServerEvent]` handler, only when `args.Point.GetComponent<T>()` is its own component.
5. **Removing** a point (`RemovePoint`, or destroying the entity) removes its label and pickup and leaves the feature's other children, such as its object, alone.

**Why the shared part saves nothing:** a point on its own means nothing. What it does, who owns it and where it is belong to the feature's own row or object, so the point is a copy that's rebuilt from it, never a second place to keep in step.

**Why an event for Y:** the key system never calls a feature, so a new kind of spot needs no change here.

### Features that need Y themselves

Some features need Y for something that isn't a spot, such as landing a fish. They implement `IInteractionKeyClaim` (`TryUseInteractionKey(player)`: use the key if needed now, and say so) and register it as a singleton in their own `Add…()`. Y asks every claim first and only uses a point when none took the key. Claims also run in a vehicle, where points don't.

| Claim | Takes Y when |
|---|---|
| `FishingInteractionKeyClaim` | A fish is biting on the player's line |

**Why one Y handler with claims:** if each feature had its own Y handler, the result would depend on which runs first. Fishing would land the catch, then a point would see no bite and pick up the item at the player's feet.

## Known limitations

- **Points on foot only.** In a vehicle Y only reaches [claims](#features-that-need-y-themselves), not points; commands still work.
- **Dropped items and coops are in every interior and virtual world,** as before: neither is saved per world.
- **No "you're near" hint** until a key or command: the label is the hint.

## Deep dive

- **Code:** `Shared/InteractionPoints/`.
- **`InteractionPoint`** (component): `IsPlayerInRange`, `GetDistanceTo`, `GetPrompt`, `SetLabelText` (for labels with live information).
- **`InteractionPointOptions`:** what a feature passes in. `GetLabelText()` gives the default "{Prompt}", then "Press Y or use {CommandHint}".
- **`IInteractionPointService`:** `SetPoint`, `RemovePoint`, `GetPointsInRange` (nearest first), `GetNearest<T>`, `UseInteractionKey` (claims, then the nearest point), `InteractAtNearestPoint`.
- **`IInteractionKeyClaim`:** for features that need Y themselves.
- **Used by:** Properties (`SetDoorPoint`), Banking (`SetAtmPoint`), DroppedItems, ChickenCoops and Harvestables, each with an `…InteractionServerSystem`, and FishMarkets (`SetSellPointPoint`, Y in `FishMarketServerSystem`).

Want more? → [Server events](../server-events.md) · [Dialogs](dialogs.md)
