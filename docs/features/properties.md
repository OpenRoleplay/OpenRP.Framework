# Properties

Buildings and places with doors. A door can lead to another door, usually an entrance outside to an exit inside. Players go through with Y, `/enter` or `/exit`; admins build everything in-game with `/editproperties`.

## How to use it

| Command | Groups | Does |
|---|---|---|
| `/enter`, `/exit` (or Y) | Default | Go through the nearest door you're standing at (within 3 units, in its interior and virtual world) |
| `/editproperties` | Admin | The property editor |

To build a house:
1. Create the property at the building, and add a door "Entrance".
2. `/gotopos` into the interior, and add a door "Exit".
3. Link Exit to Entrance.

See [The property editor](properties/editor.md).

## How it works

1. **Doors.** A door has a position, a facing angle, an [interior](../glossary.md#interior) and a name. Each door is an [interaction point](../shared/interaction-points.md). Its label reads, for example, "Entrance of Little Lady", then "Press Y or use /enter".
2. **Going through** puts you at the door it leads to: its spot, its angle, its interior and its virtual world.
   - **The transition:** you're frozen, the screen [fades to black](../shared/screen-fades.md), you're moved, and after about a second you can move again while the screen fades back in. Using a door again during this is ignored.
   - **When it stops halfway:** if you die, or the other door is deleted during the fade, you stay where you are, unfrozen and without the black screen. The same happens after an error.
   - **Not from a vehicle:** get out first.
   - **Why the wait:** the interior's objects stream in during that second, so you don't see the world pop in or fall through the floor.
   - **Events:** after the move, going into a property publishes `OnPropertyEntered` and coming out of one publishes `OnPropertyExited` (with the player, the property and the door used). Going straight from one property into another publishes both; moving between doors inside one property publishes neither. See [Server events](../server-events.md#onpropertyentered).
   - **One link per pair.** Linking an entrance to its exit stores only "entrance → exit"; the exit has no link of its own, so it leads back to the door that links to it.
   - **Why:** seed data can't hold two doors that point at each other (EF Core can't insert such rows), so with one link per pair the links ship with the [default data](properties/default-data.md).
3. **Each door is outside or inside a property.** Outside doors are in the shared world (virtual world 0); a door inside a property is in that property's own [virtual world](../glossary.md#virtual-world).
   - **Why own virtual worlds:** two properties can use the same GTA interior without their visitors meeting.
   - **Why a setting instead of the interior number:** rooms built into the map at interior 0 (Palomino Bank) can be reused for another property, and a property can be inside another (an apartment off a building's hallway). The editor picks a sensible default, see [The property editor](properties/editor.md).
4. **Several doors can lead to the same door.**
   - **Why:** a building can have a front and a back entrance into one interior.
   - **Leading back:** an exit without a link of its own leads back to the lowest-numbered door that links to it. Give it a link of its own to choose another.
5. **On every startup,** the properties are exported as seed-data code. See [Default data export](properties/default-data.md).
6. **[Actors](actors.md) can be inside a property too,** in its virtual world. Deleting a property publishes `OnPropertyDeleted`, and the actors inside it move outside.
7. **A property can lie in one [jurisdiction](jurisdictions.md),** where it would pay property tax. Pick the most specific one, for example the city. Deleting the jurisdiction leaves the property without one.
8. **A property can have an owner:** a character, or a faction (a government is a faction too). Admins set it in `/editproperties`.
   - **Who runs it:** the owner, or the owning faction's leader and members whose rank has `faction.properties`. Features ask `IPropertyOwnershipService.IsPlayerPropertyManager`, for example a [fish market's](fish-markets.md) storage and paying account, and [Banking](banking/accounts.md) for who may open and use the property's bank accounts.
   - **Why only admins set owners for now:** buying and renting don't exist yet.
9. **A property can be a bank branch,** set in `/editbanks`. Its menu then shows "Branch of …", and the bank's tellers only work inside its branches (see [Banking](banking.md)).
   - **Why not the owner's:** property tax goes to where the building stands, not to where its owner is registered.

## Known limitations

- **Owners are set by admins:** no buying, renting, locks, storage or furniture yet.
- **Labels only:** no pickup or map icon.
- **Virtual worlds can change.** A property's virtual world can differ after a restart.

Want more?
- [The property editor](properties/editor.md)
- [Default data export](properties/default-data.md)
- [How it's built](properties/internals.md)
