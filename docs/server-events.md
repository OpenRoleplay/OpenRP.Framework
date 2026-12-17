# Server events

[Server events](glossary.md#server-event) are the Framework's own events. One feature publishes one when something happens; any feature can react.

**Why:** the publisher doesn't need to know who reacts, so features stay independent and new reactions need no changes to the publisher.

## Publish and handle

```csharp
// publish, in the service where it happens
await serverEventAggregator.PublishAsync(new OnCharacterSelectedEventArgs { Player = player, Character = character });

// handle, in any IServerSystem
[ServerEvent]
public void OnCharacterSelected(OnCharacterSelectedEventArgs args, ISkillService skillService) { … }
```

## The events

| Event | When | Published by | Handled by |
|---|---|---|---|
| `OnAccountLoggedIn` | a player logged in | [Accounts](features/accounts.md) | [AccountSettings](features/account-settings.md) (load settings), [MainMenu](features/main-menu.md) (open character selection) |
| `OnCharacterSelected` | a player picked a character | [Characters](features/characters.md) | Characters (spawn), [MainMenu](features/main-menu.md) (leave scene), [Permissions](permissions.md), [Currencies](features/currencies.md) (GTA money), [Skills](features/skills.md), [DebugSettings](features/debug-settings.md), [Discord](features/discord.md) ("now playing") |
| `OnPlayerCashUpdate` | a player's money changed | [Currencies](features/currencies.md), [DroppedItems](features/dropped-items.md) | Currencies (GTA money, if default currency) |
| <a id="onfactionpermissionschanged"></a>`OnFactionPermissionsChanged` | faction permissions may have changed | [Factions](features/factions.md) | [Permissions](permissions.md) (reload those online) |
| <a id="onresourceharvested"></a>`OnResourceHarvested` | a player harvested a resource | [Harvestables](features/harvestables.md) | nothing yet: for gamemodes to give rewards |
| <a id="onfishcaught"></a>`OnFishCaught` | a player brought up a fish, junk or a treasure, with a rod or a net (`Loot`, `WeightInGrams`, `Method`) | [Fishing](features/fishing.md) | nothing yet: for gamemodes to give rewards |
| <a id="onfishsold"></a>`OnFishSold` | a player sold fish to a fish market: they're in its storage and the player was paid (`Market`, `FishCount`, `TotalWeightInGrams`, `Amount`, `CurrencyId`) | [FishMarkets](features/fish-markets.md) | nothing yet: for trucks, stats or rewards later |
| <a id="onpropertydeleted"></a>`OnPropertyDeleted` | an admin deleted a property | [Properties](features/properties.md) | [Actors](features/actors.md) (actors inside it move outside), [FishMarkets](features/fish-markets.md) (delete its market; points inside it move outside) |
| <a id="onpropertyentered"></a>`OnPropertyEntered` | a player went through a door into a property and has just been moved (`Player`, `PropertyId`, `DoorId` of the door used) | [Properties](features/properties.md) | nothing yet: for gamemodes, ambience or doorbells later |
| <a id="onpropertyexited"></a>`OnPropertyExited` | a player went through a door out of a property and has just been moved (`Player`, `PropertyId`, `DoorId` of the door used) | [Properties](features/properties.md) | nothing yet |
| <a id="onvehicledeleted"></a>`OnVehicleDeleted` | an admin deleted a saved vehicle; its row is already gone (`VehicleId`). The loaded vehicle is destroyed right after publishing, so do your work before any `await` in the handler | [Vehicles](features/vehicles.md) | [Radios](features/radios.md) (forget its radio), [Fishing](features/fishing.md) (delete its net, storage and fish) |
| <a id="onjurisdictionsloaded"></a>`OnJurisdictionsLoaded` | the jurisdictions were loaded at startup | [Jurisdictions](features/jurisdictions.md) | [Vehicles](features/vehicles.md) (set plates again) |
| <a id="onjurisdictionplatetagchanged"></a>`OnJurisdictionPlateTagChanged` | a jurisdiction's tags changed, or it moved to another country | [Jurisdictions](features/jurisdictions.md) | [Vehicles](features/vehicles.md) (set plates again) |
| <a id="onjurisdictiongovernmentchanged"></a>`OnJurisdictionGovernmentChanged` | a jurisdiction got another government of its own (old and new faction id, null = none) | [Jurisdictions](features/jurisdictions.md) | nothing yet: for police, laws and taxes later |
| <a id="onjurisdictiondeleted"></a>`OnJurisdictionDeleted` | an admin deleted a jurisdiction | [Jurisdictions](features/jurisdictions.md) | [Properties](features/properties.md) and [Vehicles](features/vehicles.md) (have no jurisdiction) |
| <a id="onradiosloaded"></a>`OnRadiosLoaded` | the radios and frequencies were loaded at startup | [Radios](features/radios.md) | [911](features/emergency-calls.md) (creates the dispatch frequency) |
| <a id="onphoneringing"></a>`OnPhoneRinging` | a call started ringing on a phone someone carries | [Phones](features/phones.md) | Phones (opens the Answer or Decline dialog) |
| <a id="onplayerchatmessagesent"></a>`OnPlayerChatMessageSent` | a character's nearby chat was sent: /me, /do, /my, /say, /low or /shout | [Chat](shared/chat.md) | [ActorRoleplay](features/actor-roleplay.md) (actors hear it), [Phones](features/phones.md) (speech in a call) |
| <a id="onplayerinteracted"></a>`OnPlayerInteracted` | a player pressed Y at an [interaction point](shared/interaction-points.md) (`Player`, `Point`) | [Interaction points](shared/interaction-points.md) | [Properties](features/properties.md) (go through the door), [Banking](features/banking/cards-and-atms.md) (open the ATM), [DroppedItems](features/dropped-items.md) (pick up), [ChickenCoops](features/chicken-coops.md) (collect an egg), [Harvestables](features/harvestables.md) (harvest), [FishMarkets](features/fish-markets.md) (open the sell list) |
| <a id="onplayerinventoryitemused"></a>`OnPlayerInventoryItemUsed` | a player chose "Use" on an item in an inventory | [Inventories](features/inventories.md) | [Phones](features/phones.md) and [Radios](features/radios.md) (open the menu) |

The event args live in `Shared/ServerEvents/Entities/EventArgs/`. Their properties are mostly `Player`, plus what the event is about (`Account`, `Character`, `CurrencyId`, `FactionId` + `CharacterIds`, `ResourceName`, or the chat `Type`, `Text`, `Position` and `Range`).

## Adding an event

1. Add `On<Thing>EventArgs : ServerEventArgs`.
2. Publish it.
3. Handle it.

Nothing needs registering. Handlers must not depend on running in a particular order.

Want more? → [How the dispatcher works](shared/server-events.md)
