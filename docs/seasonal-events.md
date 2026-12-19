# Seasonal events: what the game has and how a mod can switch them

Investigated 2026-11-11 on game 1.011.1 (Steam build 26404424, `Assembly-CSharp` MVID
`7274b6c4-2447-4669-baff-1ced3407f34e`) for a possible new QOL mod that turns the game's seasonal content on or off
by the mod's own setting instead of the PC's date. Built 2026-11-11 as **GK2 Event Decorations**
(`src/GK2EventDecorations`): design points 1, 3 and 5 below (the gate per event, discovery of new events, the ghost
home), seen in game on 1.012 (Halloween forced On: the decorations up, 2026-11-13). On 2026-11-13 also points 2 and 4
(per-piece switches; the live switch), own dates, areas, kinds, glow and walk-through: built and deployed; the live
switch seen in game 2026-11-15 (three take-downs and put-ups from the options window), the rest **not yet seen in game**.
On 2026-11-15 the settings were gone through: the live switch is always on (its setting gone), SendGhostHome is cfg
only, and every group and every item of 1.012's decorations is under one of the areas and kinds (layout: section
"Game 1.012"). The same day a leak was found and fixed: the game's `ShouldLoad` (`return IsHalloweenEvent();`) and
`Resolve` (`if (!IsHalloweenEvent()) return headId;`) ask the gate the mod answers with the Ghost setting, so a part
following the game's dates took the ghost's answer; they now run with the gate bypassed (`Events.Bypass`). A recursive
sweep of the 1.012 decompile (game and LazyBear) finds five files naming the gate: those two, `TemporaryEventDates`
itself, `LazyExpression` and `Flow_IsHalloweenEvent` (the ghost's rows and graph only). `tests/HarmonyHarness-
EventDecorations` holds the truth table (2430 combinations, both seasons forced).

## Verdict

**Feasible, and simple at the core.** The game has exactly **one** seasonal event, Halloween, and everything it does
goes through **one static method**, `TemporaryEventDates.IsHalloweenEvent()`. It is a plain date check (24 Oct to 7 Nov
inclusive, `DateTime.Now`). A Harmony prefix on that method forces Halloween on or off on any date.

- **Applied when a save loads:** low risk. This is when the game itself checks the date for the decorations, and the
  decorations write nothing into the save (checked below).
- **Switched live in the middle of a session:** possible through two existing `GameSceneConfig` methods, but it has
  three open points that need one in-game probe run (section "Open points").

## What is seasonal in the game

Searched in the decompile (code), the addressables catalog and every one of the 25,284 bundles (assets and visual
scripts), and in `resources.assets` (GameBalance), `globalgamemanagers.assets`, `sharedassets0.assets`, `level0` and
every `Managed\*.dll`.

| Searched for | Found |
|---|---|
| `halloween`, `christmas`, `xmas`, `easter`, `valentin`, `holiday`, `festiv`, `seasonal`, `new year`, `TemporaryEvent` | Halloween only. "easter" hits are the `PixelFonts/Eastern` font; "xmas" hits in DLLs are words like `IndexMask`. |
| Real-date reads in code (`DateTime.Now/Today/UtcNow`, `.Month`, `DayOfYear`) | Only `TemporaryEventDates`. The rest are bug-report timestamps, the save slot's date and the Workshop console. LBT's `Common.GetYearDay()` has no callers. |
| Date logic in data (the expression engine's `#NOW#`, `#TODAY#`, `MonthOf`, `DayOf(`, `YearOf`, `DaysBetween`, `HourOf`, `MinuteOf`, `AddMonths`, `AddDays`) | None in any bundle or in GameBalance. They exist only as function classes in LBT. |
| Conditional scene content (`ConditionalLoadContentPart` subclasses; `conditionalLoads` in all 6 `GameSceneConfig`s) | One subclass (`HalloweenConditionalLoadContentPart`), one asset (`HalloweenConditionalLoad`), one content entry (RuinedTemple index 29). |

The class name `TemporaryEventDates` and the generic `ConditionalLoadContentPart` base suggest the developers plan more
events (Christmas would be the obvious next one). The mod should therefore discover events instead of hard-coding
Halloween (see "Mod design").

### What Halloween changes (four pieces, one gate)

| # | Piece | How it is gated | When it is checked |
|---|---|---|---|
| 1 | **Decorations**: `RuinedTemple_ContentPart_6_HalloweenData`. Pumpkins (6 kinds), flags, scarecrows, pies, candles, `DecorLight`s, 11 particle systems, 3 FX trigger zones (`SPBats`, `BirdsTriggerZone`), 104 `Obstacle` objects (107 colliders in all). Grouped as HalloweenVillage, Port, Dungeons, PlayerZone, PlayerInterior, TavernInterior, RestaurantInterior, BarracksInterior, Barracks, AstrologerInterior, WarehouseInterior, DecorationsStatic, FX. | `GameSceneConfig.CanLoadContent` → `HalloweenConditionalLoadContentPart.ShouldLoad()` → gate; the part's own `conditionalLoad` is checked again in `TryLoadSceneWgoContentData`. | Only in `WorldData.PrepareForGame` → `AddMissingConditionalContent`, i.e. when a save is loaded. **A session started on 7 Nov keeps the decorations past midnight.** |
| 2 | **The ghost's night walks** (`npc_ghost`). The ghost itself is a permanent WGO in every save (placed by `RuinedTemple_ContentPart_2`; the 1.011 save fixer adds it to older saves). It waits at `RT_spot`, where the game places it (both at (-199.68, 0, 0) in RuinedTemple). | Two GameBalance `GameLogicDef` rows with condition `IsHalloweenEvent()`: `halloween_npc_ghost_start_action` (fires `WGOFireEvent("npc_ghost","start_action")`) and `halloween_npc_ghost_go_home` (fires `go_home`). The ghost's graph (`VisualScripts/WGODataScripts/npc_ghost.asset`) checks `Is Halloween Event` again on every `roll_action`: yes → walk to a random village point; no → teleport back to `RT_spot`. | Each day at the rows' in-game times, and at every step of the walk. **Mostly self-correcting:** when the gate turns false, the ghost goes home at its next step, also across a save (see "Save safety"); one exception, the walk home. |
| 3 | **Head swap**: `HalloweenHeadSkinOverride.asset` maps head 1051 → 1060 (a zombie head; the keeper is not affected; see docs in GK2DonkeyAPI `game-update-26297960.md` check 5). | `HalloweenHeadSkinOverride.Resolve` → gate. Callers: `SkinPresetGK2` (3×), `SkinChangerGK2`, `UIWorkerIcon`, `DropViewAtomMesh.ActivateZombie` (lying/carried zombies). | When a view or icon is built; already-built views keep their head until rebuilt. |
| 4 | **Script hooks** for designers: the FlowCanvas node `Flow_IsHalloweenEvent` and the expression function `IsHalloweenEvent()` (`LazyExpression`). | Gate. | Only piece 2 uses them today (the ghost graph and the two GameLogic rows). |

Four bat/eyes VFX prefabs live in `WorldFxs/Halloween/` (`world_vfx_bats_left/right`, `bats_circling_vfx`,
`glowing_eyes`). They are not gated themselves; they are most likely spawned by the decorations' FX trigger zones
(not traced).

## Save safety

- **Decorations write nothing into the save.** The part's `wgos`, `wsos`, `worldZones`, `wgoUniqueIds` and
  `wsoUniqueIds` are all empty (read from the bundle). `AddDataToSceneFromContentData` copies only those three lists,
  and the part is a plain `SceneWgoContentPart`, not a `FightingLevel`. The instance is plain GameObjects kept in
  `GameSceneConfig.contentDataRefInstances` (`keepLoaded = 1`) and released on `UnPrepareFromGame` (back to the menu).
- **The ghost's position and walk are saved** like any NPC's: `WgoData.movementComponent` serializes the path,
  status and `onPathCompleteEvent`; `MovementComponent.Init` resumes a `Moving`/`PathBuilding` walk after load and
  `WgoData.OnPathComplete` fires the saved event. So a save made during a village walk loads with the walk going on,
  its `roll_action` fires at the end, and with Halloween off the graph teleports the ghost home.
- **Exception, the walk home (`go_home`):** that `Flow_GoTo` has no `fireEventOnFinish`; its next step (teleport to
  `RT_spot`) is the flow's C# callback (`onFinishPath`), which is not saved. A save made during the morning walk
  home loads with the ghost walking to `village_brothers_jeffry_02`, where it then **stays** while the gate is off
  (in the vanilla game too, after 7 Nov). The mod fixes it (design point 5).
  **Read again 2026-11-19, and closed at the save itself in 1.0.1.** The game writes a save in one place, when the
  keeper wakes up (`EnergySystem.StopSleeping` -> `SaveSystem.Save`, its only caller in 1.012.9): in the morning,
  the hour of this walk, so the state is not rare. `MovementComponent.onPathCompleteEvent` is serialized and
  `onFinishPath` is not; after a load `Init` resumes the walk and `WgoData.OnPathComplete` fires the saved event,
  on `Completion == Success` only. `go_home`'s walk has an empty event, the night walk's legs have `roll_action`
  (the ghost's graph, read with `tools/game-bundles.py graph`: `roll_action` asks the gate and either walks on or
  places the ghost at `RT_spot`; `go_home` is Stop GoTo, GoTo `village_brothers_jeffry_02`, then Set WGO Position
  `RT_spot`; both daily rows of the balance have the condition `IsHalloweenEvent()`). So a ghost in a save is one
  of: at home; on a night leg (mends itself in the plain game, at the leg's end); on its walk home (stays at the
  village's edge: until the evening while the gate is on, until the next Halloween once it is off); standing on no
  walk (stays the same way). Before the save is written the mod now puts home a ghost on its walk home (a walk
  with no saved event that leads to `village_brothers_jeffry_02`) and one standing at that point on no walk; a
  ghost walking or standing anywhere else is left, so nothing a later game has it do is cut short
  (`GhostHome.BeforeSave`, on `SaveSystem.OnSaveWriteStarted`, raised at the top of `Save` before anything is
  serialized): `ForceStop` drops the pending callback, `Position = home` is what the graph's own last node does.
  Not seen by loading such a save: read from the code, and tested in the game by telling the ghost its events and
  calling the handler.
- **Head swap is display only:** all five `Resolve` sites only read it; `SkinPresetGK2.GetHeadPartForDisplay`
  builds a separate override part; the preset's head id (1051) is never changed.
- Forcing Halloween on or off and later removing the mod leaves nothing behind, apart from the ghost case above
  (which the vanilla game has as well).

## Mod design (proposal)

A new plugin (own project, own GUID `dreas.gk2.eventdecorations`, built as GK2 Event Decorations, the optional Mods-menu link like the other QOL mods).

1. **The gate.** A Harmony prefix on both `TemporaryEventDates.IsHalloweenEvent()` and `IsHalloweenEvent(DateTime)`,
   applied in `Awake` (before the game JITs its callers). Setting per event: `Auto` (the game's dates) / `On` / `Off`.
   The method is tiny, so Mono could inline it into callers; the probe must show that all four pieces see the forced
   value (our earlier `HalloweenSwap` patched `HalloweenHeadSkinOverride.Resolve`, never the gate itself).
2. **Optional per-piece switches** (if wanted): decorations via `HalloweenConditionalLoadContentPart.ShouldLoad`,
   head swap via `HalloweenHeadSkinOverride.Resolve`, ghost via the gate only (its two triggers and its graph use
   nothing else).
3. **Discovery, so future events are covered** (built 2026-11-11, **taken out 2026-11-18** at the user's word: an
   event nobody has read gets no switch; the mod names it in the log and leaves it to the game, and
   `tests/CecilScan-EventDecorations` names it at the game update. What follows is the proposal as it was)**:**
   - every public static `bool Is*Event()` on `TemporaryEventDates` becomes an event row (name from the method);
   - every concrete `ConditionalLoadContentPart` subclass, and the `conditionalLoads` entries of
     `MainGame.Instance.gameSceneConfigs`, are listed at start (logged; a new one we don't know gets a warning, as
     with our dependency check).
   No hard-coded index 29 or content name.
4. **Live switching (stage 2, after the probe):** off → `GameSceneConfig.TryUnloadSceneDataContent(name)` for each
   loaded conditional part; on → `TryLoadSceneDataContentByName(name, out _)` (the name is the asset name without
   `Data`, here `RuinedTemple_ContentPart_6_Halloween`; the gate must already answer `true`, because the load checks
   `ShouldLoad` again). Head swap live needs the views redrawn; the ghost needs nothing beyond point 5.
5. **The ghost home:** after a save loads (and after a live switch to off), if `npc_ghost` is not at `RT_spot` and
   not walking, fire `roll_action` on it (`Flow_FireEventOnWgoData`'s path); its graph's "no" branch teleports it
   home. Applies only while the gate is off.

### Open points (one probe run, batched)

1. All four pieces see the forced gate (inlining).
2. A live load shows the decorations where they belong, and a live unload leaves a clean Player.log.
3. Navigation after a live switch. The `Obstacle` colliders are physics colliders, so the keeper is blocked or freed
   immediately. Whether the Recast scan (`GlobalNavigationManager.InitRecastGraphAsync`, at scene load) also
   rasterizes them depends on the scene's A* layer settings, which are not in code. If it does, NPC paths stay as
   scanned until the next load (cosmetic: NPCs walking through new pumpkins or around removed ones).
4. Chunks: the part's 151 `ChunkableObjectComponent`s are not registered with `ChunkManager`. Every caller of
   `RegisterChunks`/`RegisterDynamicChunkableObject` was read: `GameScene` (its baked `chunkComponents`,
   constructor parts, baked data, terrain, WGO and WSO views), `LazyTerrain`, `Wgo`, `Wso`, `DropView`, fighting
   levels and stages; none takes a content part's components, and `KeepLoaded` is read only in `WorldData`. So
   releasing the instance leaves no dangling references. In game: the decorations stay visible (no culling) and
   nothing is logged on release.
5. The ghost: a save made during its walk home, loaded with Halloween off, and the fix of design point 5.

### "From script"

The request ("enable/disable seasonal things with script") is read as: **the mod's own setting decides** (config file
and the Mods menu, per event `Auto` / `On` / `Off`), applied at save load, with a live switch as stage 2. The user went
ahead with that (2026-11-11, "GK2 Event Decorations"); a console command, a key or an API for other mods would only
change stage 2.

## Game 1.012 (Steam 26624074, checked 2026-11-13)

- The event code is identical (`TemporaryEventDates`, both Halloween classes, the flow node, `ConditionalLoadContentPart`,
  `SceneWgoContentPart`, `WorldData`, `GameSceneConfig`, `Flow_GoTo`); `MovementComponent` changed (`StartPath`),
  the mod reads only `IsMoving`. The mod's manifest: 22 entries identical; CecilScan: Halloween still the only gate.
- Bundle names changed (the decorations are `fb04211b70682a76847719661160c285.bundle` now, the scene config
  `246733e8bf82936b8fa172c5120b23c7.bundle`); the ghost graph and the two config assets kept theirs.
- **New: six seasonal food items, with no source** (corrected 2026-11-13; first read as recipes). GameBalance
  `itemDefs` (sort order 144-149): `cook_halloween_cookie` (icon `i_halloween_pechenie`), `cook_halloween_pie`,
  `cook_christmas_cookie` (`i_christmas_pechenie`), `cook_christmas_pie`, `cook_easter_egg`, `cook_easter_rabbit`:
  food (groups `u_bag`, `food_bag`, stack 30, energy `25+3*PPar("food_eng_buff")`, price 0, no tech points). Each
  id occurs **once** in GameBalance, its own ItemDef (a real dish, `cook_golden_carp`, 9 times: recipe at
  `kitchen_oven`, survey, tech); `food_bag`/`u_bag` occur nowhere else; no vendor, drop, quest, script or code names
  them. Icons new in the `Atlases/Icons.spriteatlasv2` (`c95ef5e2…`) and `EasySpritesCollection` (`6c0e0e03…`);
  names in English, Russian translated ("Новогодний" = New Year's for Christmas), the other nine languages still
  English. Nothing gates them (no date, event, tech, hidden flag) because nothing gives them: groundwork for events
  to come, with no Christmas or Easter gate yet. (Subagent report, verified by the hit counts.)
- **Zombie pictures for the Halloween head are addressable now:** `drops_item_zombie_pose1_t1060` / `pose2_t1060`
  (`a928b433…`, `4e996cbd…`), picked by `DropViewAtomMesh` through `ResolveDropIconId` at `:214` and in the new pooled
  path `ActivatePooledZombie` `:494`. (In 1.011.1 the two existed only embedded in `BigItem.prefab`: GK2DonkeyAPI
  `docs/game-update-26404424.md`.) The mod's ZombieHead switch reaches both paths (it answers `Resolve`).
- Checked unchanged: the head table, the ghost graph, the condition asset (identical bundles); all six scene configs
  (only RuinedTemple index 29 is conditional); the GameBalance diff 1.011.1 → 1.012 has no other seasonal token; the
  1.012 save fixer names nothing of the events. New 1.012 types (BigDropViewPools, MapDayType with the sin days, the
  PR machine, the rest bench, …) are not event-related.
- **The decorations' layout** (`tools/game-bundles.py tree fb04211b70682a76847719661160c285.bundle 3 --names`), what
  the mod's areas, kinds, glow and walk-through switch:
  `RuinedTemple_ContentPart_6_HalloweenData` → `HalloweenDecorationsStatic` → 12 groups: `HalloweenVillage` (50
  items), `Port` (16), `PlayerZone` (22), `PlayerInterior` (3), `TavernInterior` (18), `RestaurantInterior` (9),
  `Barracks` (8), `BarracksInterior` (7), `AstrologerInterior` (1), `WarehouseInterior` (3), `Dungeons` (3), `FX` (14:
  3 `VFXBats` with `SPBats` + `BirdsTriggerZone`, 9 `glowing_eyes`, 2 `bats_circling_vfx`). Items by name:
  `common_hw_pumpkin_01..06` (69), `common_hw_flags` (30), `common_hw_01..06` (28), `common_hw_pie_01/02` (8),
  `common_hw_scarecrow` (2), `common_hw_plants_01/02` (3). Inside an item: the picture, its glow (`DecorLight` or
  `Decor Light (astrologers_candles_v2)`, 44 in all) and its blockers (`Obstacle`, 104 objects, 107 colliders with the
  three bat zones). Every collider has `m_IsTrigger` false, the bats' `BirdsTriggerZone` too, so walk-through goes by
  the `Obstacle` name. Scripts on the objects: RoundPos, ChunkableObjectComponent, Object3D(Mesh), Horizontal/Vertical/
  DayNightSprite, WorldFxColliderTriggerComponent, ChunkBoundsContributor: none calls SetActive or registers itself
  (no LightFaker), so the mod's SetActive stays.

## Evidence

| What | Where |
|---|---|
| Gate | `TemporaryEventDates` (consts 10/24 to 11/7, `IsMonthDayInInclusiveRange`) |
| Callers | `Flow_IsHalloweenEvent`, `LazyExpression.cs:368`, `HalloweenConditionalLoadContentPart.ShouldLoad`, `HalloweenHeadSkinOverride.Resolve` |
| Load path | `MainGame.StartGame` → `GameSave.PrepareForGame` → `WorldData.PrepareForGame` → `AddMissingConditionalContent` → `GameSceneConfig.TryLoadConditionalSceneDataContent` |
| Decorations bundle | `1f3ae3be25acf834e216442936db9f9d.bundle` (`SceneContents/WgoContentsData/RuinedTemple_ContentPart_6_HalloweenData.prefab`) |
| Condition asset | `d4788959c2e122842e5bc89f431d811e.bundle` (`Configurations/HalloweenConditionalLoad.asset`) |
| Scene config | `1e0df410f70e7642d960762107e0da3a.bundle` (`_GameSceneConfigs/RuinedTemple.asset`): 30 contents, index 29 guid `9567518dfed654149a3629e2612cabd8` the only conditional one |
| Head table | `0a67b27bd1b0643b072c707251d5f8be.bundle` (`Configurations/HalloweenHeadSkinOverride.asset`) |
| Ghost graph | `02b9106cc3e735ca715d7ae0de995003.bundle` (`VisualScripts/WGODataScripts/npc_ghost.asset`); prefab `8dc8830bc7ac19c4dc5ae4f94dad62e8.bundle` |
| Ghost triggers | `resources.assets`, `GameBalance` → `gameLogicsDefs` rows `halloween_npc_ghost_start_action`, `halloween_npc_ghost_go_home` |
| VFX | `WorldFxs/Halloween/`: `16a25be3…` (bats right), `5908684b…` (bats left), `5dc17795…` (bats circling), `dd48c926…` (glowing eyes) |

Reproduce with `tools/game-bundles.py` (UnityPy; reads the game folder from `Directory.Build.props`):

```
python tools/game-bundles.py words out.tsv alloween christmas xmas
python tools/game-bundles.py sceneconfig 1e0df410f70e7642d960762107e0da3a.bundle
python tools/game-bundles.py part 1f3ae3be25acf834e216442936db9f9d.bundle
python tools/game-bundles.py graph 02b9106cc3e735ca715d7ae0de995003.bundle
python tools/game-bundles.py loose resources.assets halloween       # GameBalance rows (the ghost's triggers)
python tools/game-bundles.py loose resources.assets IsHalloweenEvent
grep -a -c -i -E "halloween|TemporaryEvent|christmas|xmas" "<game>/GraveyardKeeper2_Data/Managed/"*.dll
grep -a -c -i -E "#now#|#today#|monthof|dayof\(|yearof|daysbetween" "<game>/GraveyardKeeper2_Data/resources.assets"
```

On a game update, re-run all of these. A new event shows up as a new `TemporaryEventDates` method, a new
`ConditionalLoadContentPart` subclass, a new `cond=` entry in a scene config, or a new GameBalance row that calls an
`Is*Event()` expression (the `words` scan alone misses GameBalance, which is a loose file, not a bundle).

## Game 1.013 (2026-12-02): the ghost's script rewritten by the game

Read with `tools/game-bundles.py graph` from both builds (docs/game-update-27081932.md). In 1.013 `go_home` is Stop
GoTo, then the GoTo to `village_brothers_jeffry_02` **with `fireEventOnFinish` "went_home"** (a saved next step), and a
new `went_home` event does Set WGO Position (`RT_spot`) and Set Direction; a new `StartEvent` waits 1 s and, when the
gate says it is not Halloween, does Stop GoTo and Set WGO Position (`RT_spot`). So on 1.013 a save made during the walk
home loads into a walk that ends at home, and a stray ghost is put home at every load while Halloween is off: the two
states this mod repairs no longer arise from the game's own script.

The mod's handling needs no change and stays, for saves made on earlier builds and as a guard:
- `GhostHome.BeforeSave` returns for a walk that carries a saved next step, so on 1.013 it leaves the walk home to the
  game (seen on the bench, 2026-12-02); a ghost standing at the village's edge on no walk (what a 1.012.9 save loaded
  into) is still put home before the next save.
- `GhostHome.Tick` (Halloween off, the ghost away from home and still) fires `roll_action`, which still ends in Set WGO
  Position (`RT_spot`); the game's `StartEvent` does the same a second after a load, whichever comes first.
- Both ask the same gate (`Flow_IsHalloweenEvent`), which the mod answers, so Halloween on Always keeps the ghost out.

## Game 1.014 (2026-12-18): Christmas, the game's own switch and live refresh

Read from the 1.014.3 decompile and bundles (Steam 27480838; `docs/game-update-27480838.md`). Not yet seen in game.
**Event Decorations 1.0.1 is disabled on 1.014** (its gate: `HalloweenHeadSkinOverride.Replace` and `Resolve` gone,
`IsHalloweenEvent()` changed) and does not build (its head patch names the gone `Resolve`).

### What the game has now

- **Two events.** `TemporaryEventDates`: Halloween 24 Oct to 7 Nov as before; **Christmas 17 Dec to 10 Jan**
  (`IsChristmasEvent()` / `IsChristmasEvent(DateTime)`, the same wrapping month-day rule). New `IsAnyEventDate()`.
- **The game's own on/off switch.** `GameSettings.temporaryEventsEnabled` (default on, in the game's settings file,
  not the save). Both no-date gates are now `AreEventsEnabled() && <date check>`. The game's Settings window shows the
  row (labelled "Event Decorations", `ui_temp_event_toggle`; values "ui_off"/"ui_on") **only while the real date is in an event** (`IsAnyEventDate`), one switch for both events.
- **The game's own live switch.** Changing that row calls `NotifyEventStateChanged` (`StateVersion++`, the event
  `OnEventStateChanged`), and `TemporaryEventContentRefresher.Refresh` then, in a running game: unloads every loaded
  conditional part whose `ShouldLoad` now says no (`GameSceneConfig.UnloadDisallowedConditionalContent`, new), loads
  the missing ones (`WorldData.AddMissingConditionalContent`), runs Christmas's snow rows for today
  (`RefreshDayEventLogic`), and with events switched off in Halloween's season runs the ghost's go-home row. Lying
  and carried zombies redraw their heads (`DropViewAtomMesh` listens to the event).
- **Christmas decorations:** `RuinedTemple_ContentPart_9_ChristmasData`, RuinedTemple content entry 31 (Halloween's is
  29), its condition `ChristmasConditionalLoad` (`ShouldLoad` = `IsChristmasEvent()`). Like Halloween's part it writes
  **nothing into the save** (no wgos, wsos, zones or unique ids; `keepLoaded` 1, not auto-loaded). 923 objects, 19
  colliders. Areas (the part's groups under `ChristmasDecorationsStatic`): indoors **InteriorPlayerHouse,
  InteriorPortClub, InteriorTavern, InteriorBarracks, InteriorWarehouse, InteriorStargazer**; outdoors **Crossroads,
  PlayerZone, Village, Port, Warehouse**. Kinds by object name: `common_xmas_wreath*`, `common_xmas_bells`,
  `common_xmas_candle*` (with `CandleVFX`, `Fire_1_fx`, light halos), `common_xmas_tree*`, `common_xmas_garland`,
  `common_outelements_xmas` / `common_outelements_04`, `DecorLight` / `Point Light` / `LightFakerCircle` (glow),
  `CapsuleObstacle` (blockers), `Fireflies`. Plus **`SantaShadow`** beside the static group: an animated picture with
  a trigger box and a sound object (`santa's_bells.ogg` is new), most likely the flying Santa's shadow; its class
  and what triggers it were not traced, and a separate `WorldFxs/SantaShadow.prefab` exists too (its spawner unread). Areas and kinds differ from Halloween's (no Dungeons, Restaurant or Astrologer; new Port club, Stargazer,
  Crossroads), so Halloween's area table cannot be reused as it is.
- **Heads.** `ChristmasHeadSkinOverride`: 1051 -> 1061 and 1050 -> 1062 (zombie heads: Santa hats; the lying and
  held pictures exist), 124 -> 127 and 660 -> 662 (two people's heads, the changelog's "santa hat or two"; whose: to
  see in game). Halloween's table is still only 1051 -> 1060. Both are read through one place,
  `TemporaryEventHeadSkinOverride.Resolve`: **Halloween first, then Christmas**, else the head itself. Its callers as
  in 1.012 (`SkinPresetGK2` 3x, `SkinChangerGK2`, `UIWorkerIcon`, `DropViewAtomMesh` 4x).
- **Snow, which does write into the save.** Two new daily `GameLogicDef` rows: `christmas_snow_start` on `day_wrath`
  with condition `IsChristmasEvent()`: `SetWeatherState("SnowCalm")`, `SetPPar("snow_calm",1)`; `christmas_snow_end`
  on `day_wrath` later that day with condition `PPar("snow_calm")`: `ResetWeatherState()`, `SetPPar("snow_calm",0)`.
  So one day a week snows, the weather state and the player parameter are saved, and the end row asks only the
  parameter: a snow day ends by itself whatever the date or a mod says. New global script `Weather_SnowCalm_OnExit`
  (adds `snow_calm` to the player). Snow is a new weather state (the weather study of 2026-11-20 has none).
- **Scripts:** `Flow_IsHalloweenEvent` now has an `events` input (Halloween or Christmas); `LazyExpression` has
  `IsChristmasEvent()`. The ghost's rows and graph are as in 1.013.

### What it means for the mod (to agree; nothing built)

1. **Fix for 1.014 alone:** the head patch onto `TemporaryEventHeadSkinOverride.Resolve`, which now answers both
   events: with our Halloween setting deciding Halloween's table and the game (or our Christmas setting) deciding
   Christmas's, in the game's order. The truth table (`HarmonyHarness-EventDecorations`) gets the Christmas columns.
2. **Our date-overload patch has new callers.** `IsHalloweenEvent(DateTime)` is asked by `IsAnyEventDate` (whether
   the game shows its Settings row) and by the refresher (whether to send the ghost home). Our prefix answers the
   ghost setting whatever date is asked; with Halloween on Always the game would show its events row on any date.
   Answer it only for today's date, or leave the date overload to the game now that the inlining guard has a cost.
   The no-date prefix also answers `TemporaryEventHeadSkinOverride.Resolve`'s first question (Halloween?), so with the
   ghost on Always Halloween's head table would win over Christmas's in Christmas: the head patch (point 1) must answer
   the head on its own, not through that gate. And the `AddMissingConditionalContent` postfix now runs mid-game too,
   from the refresher, not only while a save loads.
3. **The game's switch against ours:** our no-date gate prefix replaces `AreEventsEnabled() &&` too, so a player who
   set the game's events Off would still see what the mod forces on. Decided 2026-12-18 (the user): the mod's settings
   win. **Decided again 2026-12-19 (the user): the game's Off wins over everything of the mod's** (By date, Always,
   own dates), with a line and a button in the options window (section "Changed 2026-12-19" below).
4. **Live switching:** the mod's own unload/load can become the game's (`TemporaryEventDates.NotifyEventStateChanged()`
   after a setting changes): the same `ShouldLoad` and `AddMissingConditionalContent` we patch, plus the zombie
   heads redrawn and the snow rows run. To read first: whether `NotifyEventStateChanged` from our window is safe at
   every moment ours is (the refresher returns unless the game is in play).
5. **Christmas in the mod** (the user, 2026-12-18: **in the same release as the 1.014 fix**): a second event beside Halloween with the same
   modes and own dates; its parts: the decorations (with the eleven areas and the kinds above, glow, blockers, Santa's
   shadow), the Santa hats (zombies and the two people), and the snow. **Snow writes into the save** (weather state
   and `snow_calm`): forcing it on out of season leaves a snow day in a save, but the end row needs only the
   parameter, so it ends by itself; switching Christmas off mid-snow is handled by the game's own refresher (end row
   run when the start condition is false). A snow switch defaulting to "with Christmas" keeps the save the game's own.

### Built 2026-12-18 (not yet seen in game)

All five points above, as proposed, with the user's two answers (Christmas in the same release; the mod's settings win
over the game's events switch, while "By date" with the game's dates is the game's to decide, switch included):

- `EventHeads.cs`: one prefix on `TemporaryEventHeadSkinOverride.Resolve` for both events. Both head parts left to the
  game: the game's own Resolve runs, bypassed. Otherwise Halloween's table when its zombie-head part says so, then
  Christmas's for a head Halloween's didn't swap, when the Santa-hats part says so; never through the gates.
- `Christmas.cs`: Christmas's settings (mode, own dates; parts Decorations, SantaHats, Snow; the 11 areas; kinds Trees,
  Wreaths, Bells, Candles, Garlands, OtherDecorations, SantaShadow; CandleGlow, BlockTheWay) and its patches (both gate
  overloads answer the snow part; `ChristmasConditionalLoadContentPart.ShouldLoad` the decorations, bypassed when left
  to the game). Area names as the Halloween tab's where a group stands in the same place (by the items' mean positions:
  InteriorStargazer = Halloween's Astrologer area, InteriorPortClub = its Restaurant); the outdoor Warehouse beside
  "Warehouse inside".
- `Decorations.cs`: one `DecorationSet` per event. Christmas's groups have no prefix, Santa's shadow is an object
  beside the static root (a kind), the glow names add "Point Light" (the candles' real lights) and "Fireflies" (the
  trees' twinkling), the blockers are the trees' "CapsuleObstacle" colliders (Santa's box is no blocker).
- `Events.Changed`: after a setting changes in a game, `TemporaryEventDates.NotifyEventStateChanged()`: the game's
  refresher matches the content, runs the snow rows for today, and the zombie views redraw their heads.
- The date overload's prefix still answers the scripts' part for any date (point 2): the game's Settings row shows
  while the mod forces an event on. Left as it is: with the mod's settings winning, the row's switch changes only what
  is left to the game. (Changed 2026-12-19: the switch decides first; the dated answer is the mod's without the switch,
  below.)
- Proof so far: the offline truth table (both events, the mod on and off, the game's switch on and off: 36,049 checks
  over 2,880 combinations, all passing), `tests/CecilScan-EventDecorations` all passing, the in-game suite built (new
  Christmas tests: gate/condition/hats/snow row in every combination, the two head tables, the decorations in the
  world), not yet run.

### Changed 2026-12-19: the game's switch decides first

The user's decision: while the game's own events setting is off (`GameSettings.temporaryEventsEnabled` false,
`TemporaryEventDates.AreEventsEnabled()`), **every event of the mod is off**, every part of it (decorations, the ghost,
the zombie head, the Santa hats, the snow), whatever the mod's settings say: By date, Always or the player's own dates.
Until 1.1.0 By date followed the switch and Always and own dates won over it.

- `GameEvent.IsOn()`: the mod off, the game's own answer (its switch included, as before); else the switch first
  (`Events.GameSwitchOn`), then `InSeason()`: the mode and dates as before, the game's own dates read through its dated
  overload (`Events.GameSeason`). Every answer of the mod goes through it: the plain gates (the ghost's and the snow's
  scripts), both `ShouldLoad`s (the decorations, at a load and from the game's refresher), the head patch, "On today".
  What is left to the game (`Untouched`) is the game's own code, which asks the switch itself.
- **The dated overloads keep the mod's answer without the switch** (`ScriptsInSeason`), as the game's own dated
  overloads never ask it. Their other callers ask "would the event be on by its dates": `IsAnyEventDate` (the game's
  Settings row for the switch shows only then: it shows whenever the mod's ghost or snow would be on) and the
  refresher's `!AreEventsEnabled() && IsHalloweenEvent(DateTime.Now)` (the switch turned off at night: the ghost's
  go-home row runs when the mod's ghost would be out). Switch-gating them would hide the game's row and leave the
  ghost out. Inlined into a caller, the plain gate is still `AreEventsEnabled() && <dated answer>`.
- **The options window**: a line at the top of every tab while the switch is off ("The game's own events setting is
  off: no event decorations are shown.") with a button "Turn it back on" beside it, which does what the game's row does
  (`temporaryEventsEnabled = true; ApplyTemporaryEventsSettings()`: the game's settings file saved,
  `NotifyEventStateChanged`, the refresher brings the decorations back). The game shows its own row only on event
  dates (`UIGameSettingsWindow`, `IsAnyEventDate()`), so outside them this button is the only way back. One button row
  of the window library per tab (its kind `Button` with `visible:`; its label one word of the mod's for the three
  tabs, `SettingsPage.LastRowSays`); the window re-reads what shows twice a second, so the line comes and goes live
  with the switch, from the game's row or the button. **The line is the library's notice row, its button working outside a game**
  (the user's choice the same day; library `Button(..., notice: true, outsideGame: true)`): a warm band across the row,
  and in the main menu the button works as the game's own main-menu Settings row does (the call read safe there: `Events.SwitchGameOn`).
- "On today" with the switch off: every event "off", then "(the game's own events setting is off)", with the mod on
  or off. Status while the mod runs: "Active, but the game's own events setting is off: no event shows".
- Proof so far: the offline truth table with the new model (46,129 checks over 2,880 combinations, all passing:
  every mode, own dates, part and the mod on and off, with the switch on and off, the dated gate without the switch,
  the line shown exactly while the switch is off, Status), `tests/CecilScan-EventDecorations` (the switch's field, its
  apply saving through `SaveSystem.SaveGameSettings` and notifying, the game's row's own code); the in-game tests
  built and run 2026-12-19 on the final code: 326 passed, 0 failed, 0 warnings, 1 skipped
  (docs/event-decorations-tests.md).
