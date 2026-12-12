# FishMarkets

A property that buys fish. Players sell their catch at its sell points for cash, paid from the owner's bank account, and the fish go into the market's 500 kg storage. Nobody can take them out yet: trucks will empty it later.

## How to use it

| Command | Groups | Does |
|---|---|---|
| `/sellfish` (or Y) | Default | At a sell point: the sell list. Owners also get the storage and the paying account |
| `/editfishmarkets` | Admin | Make a property a fish market, set its price and place its sell points |

**Setting one up:**
1. In `/editproperties`, give the property a jurisdiction (that sets the currency) and an owner.
2. Open a bank account for whoever pays, at a bank teller: the owner picks "Property: {name}" under "Open an account" (or a faction account for a faction owner). Admins can also open a property account in `/editbanks`.
3. In `/editfishmarkets`, create the market, set the price per gram, and stand where each sell point goes: "Add a sell point here". Use range 3 inside a shop and about 15 for an outdoor market.
4. The owner (or an admin) picks the paying account at a sell point, or an admin does in the editor.

## How it works

1. **Sell points** are [interaction points](../shared/interaction-points.md) with a $ marker that does nothing on walk-in.
   - A point placed inside a property follows that property's [virtual world](../glossary.md#virtual-world), like a door. A point at the docks is outside, in the shared world.
2. **Selling.** The list shows each fish with its weight and price, plus "Sell all". Only fish are bought; junk and treasures aren't.
   - **From a Reefer's net:** when you're in, on or next to a Reefer with a net that you may use (owner, key or admin, as for `/netstorage`), the list also shows the net's fish, marked "(net)", and "Sell all … from the Reefer's net". They go straight from the net into the storage. **Why:** net-only fish weigh 25 kg or more, too much to carry, so this is the only way to sell them.
   - **The price** is the total weight × the price per gram, rounded down to what bills and coins can pay. **Why per batch:** many small fish still add up.
   - **Storage first.** Fish that don't fit the 500 kg storage stay with the player, and the message says how many.
   - **The fish go into the storage, then the paying account pays in cash.** If the account can't pay or the cash doesn't fit in the wallet, the account is refunded and the fish come back (to the net, for net fish). **Why this order:** the fish leave the player before the payment, so they can't be dropped or sold twice meanwhile.
3. **The currency** is the property's [jurisdiction's](jurisdictions.md), or a parent's. **Why not a setting:** one source of truth; a property moved to another jurisdiction pays in that currency.
4. **Who pays:** a faction owner (a government too) pays from one of its own accounts; otherwise the property pays from its own. The owner picks which account. A picked account that's closed, in another currency or no longer the owner's stops paying until a new one is picked.
5. **Managers** are the property's owner, members of the owning faction whose rank has `faction.properties`, and admins who can use `/editfishmarkets`. At a sell point they also see:
   - **Fish storage:** see what's in it, or put one of your fish in. Only fish go in. **Why fish only:** a later truck load is always fish.
     **Why nothing comes out:** a manager could take a fish out and sell it again, as often as they like, each time paid from the owner's account. For a faction market that would move the faction's money to anyone with `faction.properties`, without `faction.bank`.
   - **Paying account:** pick from the payer's open accounts in the market's currency.
6. **A sale publishes [`OnFishSold`](../server-events.md#onfishsold)** with the count, weight, amount and currency.
7. **Deleting the property** deletes its market, its sell points and its storage with the fish in it. Sell points inside the property move outside.

**Why the price is admin only:** prices are kept steady until there's competition. Letting owners set it is one more row in their menu.

## Known limitations

- **No trucks or port market yet.** The storage only fills. Once it holds 500 kg the market buys nothing more, until an admin deletes and recreates the market.
- **The price is set by admins,** not by owners.
- **Owners reach the storage only at a sell point.**
- **One sale pays in one go:** if the account can't pay for everything chosen, nothing is sold. Sell fewer fish, or Sell one by one.

## Deep dive

- **Code:** `Features/FishMarkets/`.
- **Tables:** `FishMarkets` (property, price per gram, storage inventory, paying account) and `FishSellPoints` (market, position, interior, inside property, range). See [Database](../database.md).
- **Components:** `FishMarket`, with its `FishSellPoint`s as child entities; each point carries its own interaction point.
- **Services:**
  - `IFishMarketService`: lookups, currency, price, payer and payable accounts, `SellFishAsync` and `SellNetFishAsync` (the net is looked up again at sale time, through `IFishingNetService`), storage moves;
  - `IFishMarketEditorService`: create and delete markets, price, sell points;
  - `IFishMarketDialogService`: the sell list, storage, paying account and the editor;
  - `FishMarketManager` and `FishSellPointManager`: [BaseManager](../persistence/base-manager.md)s, synced every 60 s.
- **Paying** goes through [Banking](banking.md)'s `PayOutCashAsync` (transaction types Purchase and Purchase refunded). Rounding uses `ICurrencyService.GetLargestPayableAmount`.
- **Who may run it:** `IPropertyOwnershipService.IsPlayerPropertyManager` (see [Properties](properties.md)).
- **Systems:** `FishMarketSystem` loads and saves; `FishMarketServerSystem` handles Y (`OnPlayerInteracted`) and `OnPropertyDeleted`.

Want more? → [Fishing](fishing.md) · [Properties](properties.md) · [Banking](banking.md)
