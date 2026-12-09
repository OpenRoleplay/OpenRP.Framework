# WorldWeather

Weather that differs across the map and changes over time. The map has temperate, humid and arid climates, each with its own weather types and temperatures.

**Why:** a living world. The desert should be dry and the coast foggy, rather than one weather for everyone.

## How to use it

The host registers it, even with empty options:

| Option | Default | Meaning |
|---|---|---|
| `TemperateWeatherIds` | 0–9, 13–16 | GTA weather ids for temperate areas |
| `HumidWeatherIds` | 5–9, 13–16 | GTA weather ids for humid areas |
| `AridWeatherIds` | 10–12, 17–19 | GTA weather ids for arid areas |
| `MinTemperature…` / `MaxTemperature…` | Humid 0–20, Arid 25–40, Temperate 10–25 | °C |
| `MapXMin/XMax/YMin/YMax` | ±3000 | The map's size |
| `WeatherBlendDuration` | 30 seconds | How long a weather change takes to fade in, with Open Extensions |
| `Seed` | random | Set it for weather that repeats after a restart |

## How it works

Every 5 seconds:
- **Weather.** Each player gets the weather at their spot, but only when it changed. Players with a `/setweathertime` override are skipped.
  - **With Open Extensions** (see [Getting started](../getting-started.md)): a change fades in over `WeatherBlendDuration` (`InterpolatePlayerWeather`). Without it, the weather changes at once.
  - **The first weather after joining is always instant.**
- **Debug.** Weather debug messages (weather, wind, temperature) go to those who turned them on.

**Why a blend:** with the clock held, GTA SA changes the weather at once, so walking into another climate made the sky snap. Open Extensions blends it while the clock stays put.

**Why only on a change:** sending the same weather again every 5 seconds would restart a blend that's still running, and the sky would jump.

**Why the first one is instant:** otherwise a player would watch the server's default weather fade into the local one at login.

The weather comes from noise (`Shared/FastNoiseLite`). The wind has a direction that changes over time.

## Known limitations

- **No effect from wind or temperature yet.** The wind doesn't move the weather (`GetWindOffset` is unused).
- **The temperature debug setting does nothing.**
- **Blends need Open Extensions on both sides:** the component on the server and the client plugin on the player's. A player without the plugin gets each change at once.
- **A change during a blend starts from whichever weather showed more,** because GTA SA blends only two weathers at a time. The sky can jump a little.

## Deep dive

- **Code:** `Features/WorldWeather/`.
- **Services:**
  - `IWorldWeatherService`: `GetWeatherAt`, `PredictWeather`, `GetWindSpeedAt`, `GetTemperatureAt`, `IsPositionHumid` and `IsPositionArid`;
  - `IWorldWindDirectionService`;
  - `IPlayerWorldWeatherService`: `SetPlayerWorldWeather`, which picks between instant and blended. The `WorldWeatherShown` component marks a player who has had a world weather.
- **Services used:** `IOpenExtensionsService` from the `OpenRP.OpenMp.OpenExtensions` package, which the host registers with `AddOpenExtensions()` (see [Getting started](../getting-started.md)).

Want more? → [WorldTime](world-time.md) · [DebugSettings](debug-settings.md)
