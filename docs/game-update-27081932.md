# Game update 1.013.4 (Steam build 27081932): re-audit

On 2026-12-02 the game went from 26734308 (1.012.9) to 27081932 (1.013.4), a feature update (pinned recipes, zombie
fishing, an alchemy recipes window; the whole picture is in GK2 Donkey API's `docs/game-update-27081932.md`). This
file is what it means for the mods of this repository. **Nothing was rebuilt, deployed or run in the game yet**
(state of 2026-12-02, the study only). The detail behind every line: `docs/game-update-27081932-study.md`.

**No source line of the five mods or of the library has to change.** Every project compiles against the new game
with 0 errors and 0 warnings (Move Building does not, as since 1.011). What the public builds do on 1.013 until
they are rebuilt:

| Mod | Changed members (`DepManifest verify`) | On 1.013 as it is public |
|---|---|---|
| Event Decorations 1.0.1 in `dist/` (verified); 1.0.0 by the same member, not verified on its binary | `PlayerController.SetControlTakenType` (a new `ByTeleport` case; the library's modal window) | **disabled**: `Safety.StopOnChangedGameCode` is on by default in this mod |
| Global Storage | `WgoData.GetCraftableMultiInventory` (`!(Worker is ZombieWgoData)` added), `ZombieEquipmentInventoryWidgetData.UnequipToPlayer` (asks `CanAddItem` first) | runs, **its storage off** (`Plugin.ChangedGameCode`) |
| Built Count | `UIBuildingWidget.Redraw` (one added line, `RedrawPinButton()`) | runs with the warning |
| Tech Tree Search 1.1.0 | `PlayerController.SetControlTakenType` | runs with the warning |
| Owned Count (public) | `UITooltip.AddItemWidgets`, as since 1.012 | runs with the warning; the source build is identical on all 61 |

None of the changed members changes what our patches do: Global Storage's postfix runs for a `PlayerController`
worker only, and the unequip's new `CanAddItem` and `AddItem` both lie inside our suppression. Every
`new MultiInventory(` of the game was compared old against new: the three new ones take no `PlayerData`, so storage
is added nowhere new and lost nowhere.

## To check in the game, after the rebuild

1. The bench, Run all (Tech Tree Search's and Event Decorations' suites).
2. **Built Count and the new pin button:** a building already built ("Name (n)") whose recipe shows the pin: does
   "(n)" run under the button, with a long name, in German or Russian. A pinned entry must carry no "(n)".
3. **The ghost:** Halloween on Always, one night through. The game's scripted walks no longer teleport when the
   destination can't be reached; Player.log must hold no `MC: [npc_ghost...] cannot reach destination`.
4. **The library's Settings rows:** still in their strip, the log line naming the copied row as on 1.012.9; with
   VSync on, the FPS row is a divider row now (new stored setting `vsyncFrameDivider`), our rows unchanged after it.
5. **Owned Count:** the Owned lines on a pinned recipe's result and in the pinned-items panel; the tooltip not cut
   at the screen's edge.
6. **Global Storage:** an alchemy mix whose ingredients lie in a chest of another zone: the new recipes window marks
   it craftable and starting takes the items from that chest.
7. **Fonts (done, a tool run):** 7 font objects changed in the game's data; `l10n-fonts.py` on the new files gives
   the same character files as on 1.012.9 but for Chinese, which gained one character (U+5188) and lost none.
8. **Global Storage against the developers' notes:** "Garden storage has a capacity limit again", "zombies no longer
   drop star crops instead of putting them in the chest", "items disappeared after crafting on autocraft
   workbenches", "shift-clicking an item in a bag works again": one craft from storage with a garden storage in the
   zone, and a shift-click from a bag, to see that nothing of ours is in their way (not studied in the code).

## Noted

- Pinned recipes count the keeper's pocket alone, so with Global Storage a pin shows items "missing" that the bench
  would take from storage. The game's pins help to fetch; crafting from every storage and the totals across storage
  stay ours. The game added no tech tree search and no built count.
- Whether the new `chest_fishing` counts as storage depends on its data (not read).
- `GameSceneConfig` re-creates a destroyed content instance now, which is on Event Decorations' side.
- The Halloween classes, `TemporaryEventDates` (24 Oct to 7 Nov), `TechTreePageWidget`, `SaveSystem`,
  `EnvironmentEngine`, `EnergySystem` and the weather classes are unchanged. **No Christmas or winter content** was
  added (code, asset paths, a word search through every bundle; the `cook_christmas_*` food items were in 1.012.9).
- Steam Deck forces the gamepad and switches the mouse off: the Tech Tree Search box never shows there.

## Release consequences

- Event Decorations and Global Storage need a rebuilt release to work on 1.013; the other three only to lose the
  warning. The 1.0.1 zip in `release/` was built for 1.012.9 and would disable itself on 1.013: it must not be
  uploaded as it is. Versions and the shape of the releases are the user's decisions.

## In the game (2026-12-02, 23:31): the first run on 1.013.4

The user ran every suite on the bench (254 tests in 4 suites) with the rebuilt mods: **2486 passed, 0 failed, 1
warning**. Every mod's own check passed at the start; no warning or error line of ours outside the run. The game's
one-time fixer said "RequeueSavedDrops: queued 55 drop(s) for placement on screen, left 0 in place".

**The one warning is Event Decorations' and shows a change of the game's:** "the ghost couldn't be put on its walk
home (standing, 0.0 from home, its saved next step "went_home"): not tested". On 1.012.9 the morning's `go_home`
left the ghost walking to the village's edge with no saved next step (the bug 1.0.1's "put home before a save"
answers). **1.013 rewrote the ghost's script** (`npc_ghost.asset`, old and new dumped with `game-bundles.py graph`,
`ghost-graph-old.txt` / `ghost-graph-new.txt` in the audit folder):
- `go_home`: `Flow_StopGoTo`, then the walk with `fireEventOnFinish` "went_home" (a saved next step now), and a new
  `went_home` event that sets the ghost on `RT_spot` and turns it;
- a new `StartEvent`: after 1 s, when it is not Halloween, `Flow_StopGoTo` and the ghost set on `RT_spot`. So the
  game itself puts a stray ghost home at every load.

In the run `go_home` was followed by `went_home` within the second and the ghost stood at home; no "cannot reach
destination" line. To study before Event Decorations is released for 1.013: what of the mod's ghost handling
(`GhostHome.cs`: sent home when Halloween is off, put home before a save) the game now does itself, whether the two
get in each other's way with Halloween on Always, and the scenario that could not set up its case.

## Text lookups are slow on 1.013 (2026-12-03): Tech Tree Search stuttered at every letter

Found in the Tech Tree Search 1.1.1 rehearsal (the user: the frame rate drops at every letter typed). `LLBase.L` and
`LLBase.HasL` walk the language's alias list at every call (`currentLang.aliases1.IndexOf(id)`, a list, the code the
same in 1.012.9 and 1.013.4). Measured on 1.013.4: 0.2 ms a text (216 tech names, two calls each: 84 ms; 436 unlock
headers: 97 ms); the same whole search took 23.8 ms on 1.012.9 (bench, 2026-11-17). 1.013 rewrote
`GameBalance.BuildAlchemyMixSources` and gave `LLBase.AddAliases` a hash set for its own adding, which points at a
much longer alias list; the list's length in the two builds was not counted.

The rule for our mods: never ask the game for a text in a loop that runs per frame or per key; read once and keep,
dropping what was kept when `LLBase.CurrentLang` changes. Tech Tree Search 1.1.1 does (CHANGELOG). Read 2026-12-03:
the API, Saddle Up, the packs and the library ask for no game text while playing; Owned Count asks in two places of
`Counter.cs`, not yet looked at.
