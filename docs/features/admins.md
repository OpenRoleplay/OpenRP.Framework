# Admins

Admin and tester commands that don't belong to another feature. Other admin tools live with their feature: `/createfaction` in [Factions](factions.md), `/editproperties` in [Properties](properties.md), `/createvehicle`, `/deletevehicle` and `/repairvehicle` in [Vehicles](vehicles.md).

## How to use it

| Command | Groups | Does |
|---|---|---|
| `/givemoney [receiver] [currency code] [amount]` | Admin | Gives money; a negative amount takes it |
| `/giveitem [player] [item id] <amount>` | Admin | Gives a player new items with their normal defaults. The amount is 1 when left out. See the [item ids](items.md) and [what each kind of item gets](#what-giveitem-gives) |
| `/givepermissiongroup [player] [group]` | Admin | Gives a [permission group](../permissions.md), effective at once |
| `/gotopos [x] [y] [z] <interior> <virtual world>` | Admin | Teleports, for example into a GTA interior. Accepts `.` or `,` as the decimal separator |
| `/tprel [player] [distance] [direction]` | Admin | Moves a player a distance `forward`, `back`, `left`, `right`, `up` or `down` (or `f`, `b`, `l`, `r`, `u`, `d`), relative to where they face. In a vehicle, the vehicle moves with everyone in it |
| `/setweathertime [weather] [hour] [minutes]` | Admin | Sets your own weather and time; the world systems then skip you |
| `/sv`, `/spawnveh`, `/spawnvehicle [model] <color> <color>` | Admin, Tester | Spawns a temporary vehicle and puts you in it |
| `/testerkit` | Tester, Admin | Gives you the hotwire tools |

## What `/giveitem` gives

| Kind of item | What happens |
|---|---|
| Phone, radio, radio earpiece | Each one is made like `/givephone`, `/giveradio` or `/giveearpiece` would, with the same messages (a phone's number, for example). Only the standard items work (49, 50 and 51); another item of the same kind is refused |
| Wallet (any item that holds an inventory) | Each wallet gets its own empty inventory of 500 g, so it can hold money |
| Vehicle key | Refused: a key needs a vehicle. Use the **Give key** row in the [vehicle editor](vehicles/editor.md#giving-a-key) |
| Anything else | Added as a plain item. Items that don't stack each get their own row |

Phones, radios, earpieces and wallets are given one by one, at most 20 at a time. If one fails, it stops there and tells the admin how many were given. **Why at most 20:** each phone, radio and wallet is written to the database at once, so a huge amount would stall the server. Earpieces follow the same limit to keep the rule simple.

**Why through the other features:** a phone or radio only works with its own phone or radio behind it, and those features already make them for `/givephone` and `/giveradio`. `/giveitem` uses the same services instead of copying them.

**Why `/tprel`:** it only changes the position, so it works inside a property's own virtual world without knowing its number, for example to free someone stuck in a wall. `/gotopos` always sets the interior and virtual world.

## Known limitations

- **No moderation tools yet:** no kick, ban, mute, spectate, reports or admin chat.
- **Temporary vehicles.** `/sv` vehicles aren't saved and have no key, and `/deletevehicle` refuses them.
- **No `/help` group.** `/setweathertime` and `/testerkit` appear ungrouped in `/help`.

## Deep dive

- **Code:** `Features/Admins/`.
- **Component:** `WeatherTimeOverride` marks a player whose weather and time were set by hand.
- **Helper:** `RelativeDirections` reads the `/tprel` directions and turns them into an offset from the facing angle.

Want more? → [Commands](../commands.md) · [Permissions](../permissions.md)
