# GK2 Event Decorations

`GK2EventDecorations.dll` · GUID `dreas.gk2.eventdecorations` · config `BepInEx\config\dreas.gk2.eventdecorations.cfg`

Choose when and how the game's Halloween and Christmas show. The game turns its temporary events on by the PC's date:
Halloween (24 October to 7 November) and, since game 1.014, Christmas (17 December to 10 January). With this mod each
has a mode (Halloween's below; Christmas's is the same, on its own tab):

| Mode (window / cfg) | What happens |
|---|---|
| By date / `Auto` (default) | The game's own dates, or your own (`Start` / `End` as day-month, e.g. `01-10` to `30-11`). |
| Always / `On` | The event every day of the year. |
| Never / `Off` | Never, even on its dates: the whole event, whatever its parts are set to. |

Halloween is three things in the game. The mode above says when Halloween is on; each of the three then shows With
Halloween (`Event`) or is switched off on its own with Never (`Off`). A part has no "Always" of its own: for
decorations all year without the ghost, set Halloween to Always and the ghost to Never. `Off` as the mode is the whole event off; the options window greys
them then, and greys the areas and kinds whenever the decorations can't show:

- **Decorations**: pumpkins, garlands, scarecrows, pies, candles and lanterns, bats and glowing eyes, in the village,
  the port, the dungeons, your grounds and most interiors. Each **area** and each **kind** can be switched off, the
  **glow** too, and they can be made **walk-through**.
- **The ghost** that walks through the village at night.
- **The Halloween zombie head** some zombies get.

Christmas is three things too, each With Christmas or Never:

- **Decorations**: Christmas trees, wreaths, bells, candles, garlands, other decorations and Santa's shadow passing
  over the town, in the village, the port, the crossroads, your grounds, at the warehouse and inside your house, the
  tavern, the restaurant, the barracks, the warehouse and the astrologer's tower (11 areas). Each **area** and each
  **kind**, the **glow** (flames, lights, the trees' twinkling) and **walk-through** Christmas trees, as Halloween's.
- **The Santa hats**: two zombie heads and two of the townsfolk wear them.
- **The snow** on the day of Wrath each week. The game writes a snow day into the save (the weather and a player
  parameter) and ends it by that parameter alone, so one already falling ends at its usual time whatever is set.

**The game's own events switch** (game 1.014: the row "Event Decorations" in its Settings window, shown only while an
event is on, one switch for both) decides first: while it is off, nothing of any event shows, whatever the mod's
settings say (By date, Always or your own dates); while it is on, everything shows as the mod's settings say. While it
is off, every tab of the options window says so at its top, with a button "Turn it back on" that switches it on as the
game's row does, on any day, in the main menu too; the line stands out (a warm band across the window). A
change in the mod's options tells the game its events changed, as its own switch does: zombies on the ground or
carried redraw their heads, and a snow day starts or ends by the game's own rows.

- **Out of season nothing changes until you choose.** The default is By date: installed on any other day, the game
  looks as before. Set Halloween to Always for the decorations today.
- **Changes apply at once.** The decorations go up or down as you change a setting, and areas, kinds, glow and
  walk-through switch on the spot (villagers' paths follow walk-through at the next load). The ghost follows at its
  next step or evening; zombie pictures already drawn change when the game redraws them.
- **The mod adds nothing to your save.** The decorations are scenery the game adds at load, not saved objects, and
  the zombie head is a picture. The ghost is in every save from game 1.011 on, with or without the event, and the
  game saves where it stands, as any villager's place. Removing the mod returns Halloween to the game's dates.
- **The ghost goes home.** The game saves when the keeper wakes up, the hour of the ghost's walk home, and a save
  written during that walk loses its last step: the ghost then stands at the village's edge (the plain game does this
  on its own Halloween days). The mod keeps that out of your saves: before a save is written, a ghost on its walk
  home, or standing where that walk ends, is put home (since 1.0.1); nothing else it may be doing is touched. And while Halloween is off, a ghost found
  standing in the village is sent home (checked when a save has loaded and every ten seconds). `SendGhostHome = false`
  in the cfg switches both off.
- **Removing the mod needs no care.** Nothing it does stays in a save that the plain game can't finish by itself.
- **Later events.** If a game update adds another event (game 1.012 already holds Easter food items, not obtainable
  yet), this version leaves it to the game: it shows on the game's own dates, as without the mod, and the mod names it
  once in the log. Its options come with a version of the mod written for it, once what the event places, starts and
  saves has been read (as Halloween's and Christmas's were).
- **Settings window.** The game's **Settings** window (main menu or ESC) has a **GK2 Event Decorations** row (press **Open**): an
  options window in the game's own look: **General** ("Mod enabled", a Status line, and an "On today" line saying
  what of each event shows today) and the **Halloween** and **Christmas** tabs (each its mode and own dates, then the
  headings *Parts of the event*, *Areas* and *Kinds of decorations*); descriptions, Defaults, gamepad. The own dates are greyed
  unless the mode is `Auto`, and everything but "Mod enabled" is greyed while that is off. A change applies at once, as from the
  cfg. The window code is shared with GK2 Donkey API and GK2 Tech Tree Search (`lib\GK2DreasUI`, a git submodule
  compiled into this DLL: nothing to install).
- **Your own dates** are typed day-month (`24-10` is 24 October; month-day in 1.0.0, whose dates 1.0.1 converts at
  its first start). A date box takes digits and the dash, and a text that is no day of the year is not kept: the box
  says again what it held.
- **In the game's language.** The window follows the game's language: English, German, Spanish, French, Brazilian
  Portuguese, Russian, Polish, Turkish, Japanese, Simplified Chinese and Korean (`Languages\<id>.csv` beside the
  DLL).
- Optional: with [GK2 Mod Framework](https://www.nexusmods.com/graveyardkeeper2/mods/42) installed, the mod is in the
  game's Mods menu too, and its **Settings** button opens the same options window (one set of settings for everyone).
  The same DLL works without it.

## Settings

```
[General]
Enabled = true               # off: the events follow the game (its dates and its own events switch)
DateForm = day-month         # written by the mod, leave it: a file without this line is 1.0.0's (month-day dates),
                             # and its two dates are turned round once so the same days stay set

[Halloween]
Mode = Auto                  # Auto / On / Off
Start =                      # Auto only: own dates as day-month, e.g. 01-10 (empty: the game's 24-10)
End =                        #                                    e.g. 30-11 (empty: the game's 07-11); may wrap the new year
Decorations = Event          # Event (with Halloween) / Off (never), the three parts
Ghost = Event
ZombieHead = Event
SendGhostHome = true         # cfg only (no row in the window): false stops sending a stray ghost home
# Areas, true / false each:
Village, Port, PlayerZone (your grounds), PlayerInterior (your house), TavernInterior, RestaurantInterior,
Barracks, BarracksInterior, AstrologerInterior, WarehouseInterior, Dungeons
# Kinds of decorations, true / false each:
Pumpkins, Garlands, Scarecrows, Pies, Plants, OtherProps, Bats (bats and glowing eyes)
CandleGlow = true            # off: unlit
BlockTheWay = true           # off: walk through them

[Christmas]
Mode = Auto                  # Auto / On / Off
Start =                      # Auto only: own dates as day-month (empty: the game's 17-12)
End =                        #                                   (empty: the game's 10-01); may wrap the new year
Decorations = Event          # Event (with Christmas) / Off (never), the three parts
SantaHats = Event
Snow = Event                 # Off: no new snow day; one already falling ends at its usual time
# Areas, true / false each:
Village, Port, Crossroads, PlayerZone (your grounds), Warehouse, InteriorPlayerHouse (your house), InteriorTavern,
InteriorPortClub (the restaurant), InteriorBarracks, InteriorWarehouse, InteriorStargazer (the astrologer's tower)
# Kinds of decorations, true / false each:
Trees, Wreaths, Bells, Candles, Garlands, OtherDecorations, SantaShadow
CandleGlow = true            # off: unlit (flames, lights, the trees' twinkling)
BlockTheWay = true           # off: walk through the Christmas trees

[Safety]                     # the dependency check, as in every mod of this repo; cfg only (no row in the window)
StopOnChangedGameCode = true # this mod: on by default, it stays off after a game update that changed its game code
```

## How it works

The game asks `TemporaryEventDates.IsHalloweenEvent()` whenever it needs to know whether Halloween is on. The mod
answers on three paths: the decorations' condition (`HalloweenConditionalLoadContentPart.ShouldLoad`, asked while a
save loads), the zombie head table (since game 1.014 the shared `TemporaryEventHeadSkinOverride.Resolve`, before
`HalloweenHeadSkinOverride.Resolve`), and the gate itself for what is left, the event's scripts (the ghost's two daily
triggers and its walking script). Christmas the same way: `IsChristmasEvent()`, `ChristmasConditionalLoadContentPart.ShouldLoad`,
the same head lookup (Halloween's table first, then Christmas's, as the game orders them, each by its own part), and
the gate for the snow rows. The game's own `ShouldLoad` and `Resolve` ask
that gate too, so when a part follows the game's dates they run with the gate bypassed: the game's real date check,
never the ghost's setting. `tests/HarmonyHarness-EventDecorations` checks every combination of the settings. `Auto` asks the game's own date check, or the
mod's dates. The decorations are one scenery content part the game keeps loaded; taking them down and putting them up
is the game's own `GameSceneConfig.TryUnloadSceneDataContent` / `TryLoadSceneDataContentByName`, and areas, kinds,
glow and walk-through switch its groups, items, `DecorLight` objects and solid colliders (the log says what is on
after each change: groups, items, glows, blocking colliders). Any other
`Is<Name>Event` method on `TemporaryEventDates` (a later game's event) is named once in the log and left alone. The
investigation, with the evidence: [`docs/seasonal-events.md`](../../docs/seasonal-events.md); what is tested and
where: [`docs/event-decorations-tests.md`](../../docs/event-decorations-tests.md).
