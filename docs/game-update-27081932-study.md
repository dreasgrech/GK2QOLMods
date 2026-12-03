> Raw study by a reading agent (2026-12-02), kept as the detail behind `game-update-27081932.md`. Not proofread line by line; where it says "inferred" it was not read in the code.

# Game update 27081932 (1.013.x): what it means for the five QOL mods and the UI library

Read-only study, 2026-12-02. Sources: the unified diffs in `audit_27081932\diff-<Class>.txt`, the new and old decompiles
(`decomp_26734308`, `decomp_27081932`), the LazyBearTechnology decompiles (`lbt_*`), the mods' sources in
`GK2QOLMods\src` and the library in `GK2DreasUI\src` (HEAD ef1762d). Paths below: `new:` = `decomp_27081932\`,
`old:` = `decomp_26734308\`, `lib:` = `GK2DreasUI\src\`, `qol:` = `GK2QOLMods\src\`.

Not redone (given): the dependency-manifest results, the 0-error compiles, the safety policies.

**What could not be read:** prefabs and assets (the bundles). Where a verdict depends on where a prefab puts a
component (the new pin buttons, the Settings window's row order, the Halloween decoration layout, font assets), it is
marked *inferred* and turned into an in-game check.

## The update in one paragraph

The big new feature is **pinned recipes** (new: `PinnedRecipesSystem.cs` and the `Pinned*` classes, `UIPinToggleButton.cs`,
`UIItemCellPinRow.cs`): a pin button on craft, building, town-building and alchemy windows; pinned recipes on the
Character window's main page; a "pinned items" panel and a "take pinned items" button in chest windows; an icon over
visible chests that hold a missing ingredient. Also: an **alchemy recipes window** (new: `UIAlchemyRecipesWindow.cs`),
alchemy boosts whose ingredients are now part of the mix, an **8-slot hotbar** (new: `PlayerData.cs` `pinnedItems = new string[8]`),
zombie **fishing stations**, conveyor link repair, a **VSync frame divider** behind the FPS-lock setting, Steam Deck
forced gamepad, and eleven new GameKeys (LBT `GameKey.cs`: AlchemyRecipes 259 … AlchemyRemove 265, UseHotBarItem5-8 205-208).
A new WGO id `chest_fishing` (new:LazyConsts.cs:589) where zombie fishers put their catch (new:ZombieWgoData.cs:7714-7745).

Docs read for this: `docs/seasonal-events.md` ("Save safety"), `docs/event-decorations-tests.md`, the library README's
Settings-row contract (GK2DreasUI\README.md:100-118), the model report `docs/game-update-26734308.md`.
`storage-and-stacking.md` / `FINDINGS.md` were only grepped for class names, not read.

## 1. Per mod

### Built Count (qol:GK2BuiltCount\Plugin.cs)

Touches: Harmony postfix on `UIBuildingWidget.Redraw` (Plugin.cs:128), reflection on `LazyWidget<>.data` and
`UIBuildingWidget.nameLabel` (Plugin.cs:131-135), `BuildManager.WorldZone`, `WorldZoneData.wgoDataList`,
`WorldData.GetWgoData`, `WGODef.replaceToWgoOnDie`, `GameBalance.GetDataOrNull`.

- `UIBuildingWidget.Redraw` (diff-UIBuildingWidget.txt): the name is still set once (new:UIBuildingWidget.cs:116, plus
  the limits string), then `RedrawPinButton()` (new:152) and `Fold()`. Nothing after our postfix rewrites `nameLabel`.
  The pin is created from `BuildData`/`nameKey = def.id` (new:PinnedRecipesSystem.cs:435-455), never from the label, so
  our " (n)" never leaks into a pin. **Logic: no effect.**
- **The new pin button** (`[SerializeField] UIPinToggleButton pinButton`, new:UIBuildingWidget.cs:53;
  `pinButton.transform.SetAsLastSibling()` + `SetVisible(CanPin)`, new:170-180). Its place in the prefab is not in the
  code. `SetAsLastSibling` says it sits in a layout container; whether that container is the name label's row is
  *inferred unknown*. The label is a TMP text in a `VerticalLayoutGroup` (name over description, new:UIBuildingWidget.cs:44-51);
  a longer name could run under a button anchored at the row's right edge. **Needs an in-game check** (B2).
  *Inferred, leaning harmless*: `Redraw` first parents the ingredient cells into `ingredientsContainer`
  (new:UIBuildingWidget.cs:105-114) and then sends the pin button to last sibling, which fits a button at the end of
  the ingredients row (pooled cells added before it each draw), not the name row. `UITownBuildingWidget` does the same.
- `UIBuildingWindow` (diff-UIBuildingWindow.txt): Fold key renamed to `GameKey.BuildingDetails`, a `PinRecipe` key, pin
  tips. Not used by us. **No effect.**
- `UIBuildingWindowData` (diff): at a fight builder, builds the player can't pay for are left out of the tabs. Fewer
  rows, each still drawn by `Redraw`. **No effect.**
- `BuildManager` (diff-BuildManager.txt): `SetControlTakenType(ByBuilding)` calls removed; `PinnedRecipesSystem.OnBuildingPlaced`
  added. `WorldZone` unchanged. **No effect.**
- `BuildingHUD` (diff, 20 lines): a rotation-key hint label. **No effect** (not used).
- `WorldData.ChangeWgoData` (diff-WorldData.txt): `isChangingId` flag + conveyor filter snapshot; the object is removed
  and re-added in the same call, as before. The per-frame count rebuild (Plugin.cs:95) is unaffected. **No effect.**
- `GameBalance` (diff): fishing defs, alchemy mix sources. **No effect.**

### Global Storage (qol:GK2GlobalStorage\Plugin.cs)

Touches: postfix `WgoData.GetCraftableMultiInventory` (Plugin.cs:299), postfix `MultiInventory(PlayerData,bool)` ctor
(Plugin.cs:324), prefix `MultiInventory.Sort` (351), `UIMultiInventoryWindowData` ctor (414), `ZombieEquipmentInventoryWidgetData.UnequipToPlayer`
suppression (437-453), `PlayerOrderExecutor` ctor suppression (458). Eligibility by `WGODef.OpenInMultiInventory`,
`inventorySize`, `conveyorType`, fuel and take-only properties (186-219).

- `GetCraftableMultiInventory` (diff-WgoData.txt, new:WgoData.cs:1516): the player's pocket is no longer added when the
  bench's worker is a zombie. Our postfix only acts when `__instance.Worker is PlayerController` (Plugin.cs:306).
  `ZombieWgoData` and `ConveyorWgoData` still override the method without calling base (new:ZombieWgoData.cs:2114,
  new:ConveyorWgoData.cs:48). **Logic: no effect.** The public 1.1.6 nevertheless switches storage off on this game
  (`ChangedGameCode`, Plugin.cs:84, 306, 331): **a rebuilt release is needed** for players to get the feature back (the rebuild line in the ranked list).
- `UnequipToPlayer` (diff-ZombieEquipmentInventoryWidgetData.txt, new:84-93): `new MultiInventory(PlayerData)` now made
  first, `CanAddItem` checked, then `AddItem` on the same object. Both happen inside our Prefix/Finalizer
  (`SuppressDepth`), so the ctor postfix still adds nothing: unequipping goes to pocket/local zone, and the new
  "inventory full" check is judged on pocket/local zone too. **No effect** (consistent).
- **Every `new MultiInventory(` site, old vs new** (all 36 old and 39 new lines compared, line numbers stripped):
  three new sites, none with `PlayerData`: new:HomeChimneySmokeView.cs:186-187 (oven craft inventory + zone),
  new:LiftCraneDeliverSMB.cs:39 (`MultiInventory(WorldZoneData)`). The ctor we patch is not reached. The only
  changed `PlayerData` site is the zombie unequip above. **No new path gets storage it should not, none loses it.**
- **`WorkerMultiInventory`** (= `new MultiInventory(playerData)`, new:PlayerController.cs:212, so our ctor postfix
  applies with `IncludeBuildAndAlchemy`): four new uses, all in `UIAlchemyWindow`:
  boost fuel colour (`UpdateBoostFuel`), `CanSelectBoost` (new:971), `CanCraftRecipe` for the new recipes window
  (new:783-797), `ApplyRecipe` ingredient counts (new:809-). The flask check uses
  `GetCraftableMultiInventory(excludeWorkerInventory: true)` (new:785, as the existing one at new:451), which we never
  extend. **Consistent with the mix's removal**: `StartMix` removes everything, boost ingredients now included
  (new:931), through `WorkerMultiInventory.RemoveItems` (new:913).
  - One behaviour change (*read*, except that the player is the bench's worker at that moment, which is *inferred*
    from `wasPlayerSetAsWorker`/`ClearPlayerWorker` in the same window): the old code started the boost as its own craft
    (old: `CraftComponent.TryStartCraft(boostCraftElement)` + `TryFinishCurCraft`), whose ingredients came out of
    `GetCraftableMultiInventory()` (old:CraftElementBase.cs:561), i.e. through our WgoData postfix, which ignores
    `IncludeBuildAndAlchemy`. Now boost ingredients follow `IncludeBuildAndAlchemy` like the mix's. With the default
    (true) the player sees no difference; with it false, boost ingredients no longer come from other zones (and the
    old mismatch, check on local vs removal from global, is gone). **Noted** (C).
- **Pinned recipes count the pocket only**: `GetPlayerItemCount` = `playerData.inventory.Data.GetTotalCountInInventory`
  (new:PinnedRecipesSystem.cs:360-363), used by `CalcAllocation`/`GetMissingItems` (191-246), the pinned-items panel
  (new:PinnedItemsPanelWidget.cs:104) and the chest icons (new:PinnedChestWorldIconPresenter.cs:150-160). No
  `MultiInventory` anywhere in the `Pinned*` classes. So the pin feature **neither uses nor bypasses** a path we patch;
  with Global Storage a pin shows ingredients "missing" that the bench would take from storage. Design mismatch,
  not a fault. **Noted** (C).
- "Take pinned items" in chest windows (new:UIBaseChestWindow.cs:109-125, `PinnedRecipesSystem.TakeMissingItems(data.Chest.Inventory)`)
  moves from that one chest into the pocket. **No effect.**
- `UIBaseChestWindow` (209 lines), `InventoryHeaderWidget` (180: the take-pinned button), `InventoryWidget` (16:
  `SetInteractable` on disabled cells), `PlayerInventoryUIItemOpHandler` (`UseClickedItem`), `UIBaseCraftSelectionWindow`,
  `UICraftSelectionWindow`, `UISingleCraftWindow`, `UICraftPreviewItemCell` (pin buttons, pin status icons,
  `OnPressOverride`), `UICraftHintWidget` (condition restructured), `UIVendorWindow` (gamepad navigation),
  `UIFuelCraftWindow`, `UITownBuildingWindow/Widget` (pin buttons): no change to how any of them gets an inventory
  (grep of +/- lines for Inventory/HasItem/GetTotalCount/RemoveItem/NeedItem). **No effect.**
- `CraftComponent` (322 lines): queue repair, `FindCraftWaitingForResult`, `NotifyCraftFinishedByPlayer` (pins
  decrement); no ingredient path changed. `CraftDef` (67): boost rune text. **No effect.**
- Conveyor classes (link repair, `SnapshotSlotItemFiltersBeforeRebuild`, `HasEmptySlot`): eligibility still by
  `conveyorType` (Plugin.cs:197). **No effect.**
- `WGODef.InteractionType.FishingStation = 49` (diff-WGODef.txt) + new:FishingStationInteractionHandler.cs: whether a
  fishing station has `OpenInMultiInventory` is data (*not readable here*); if it has, we include it exactly as the
  game's own zone multi-inventory does. The same holds for the new `chest_fishing`: if its definition opens in the
  multi-inventory, Global Storage (and Owned Count) count it as storage, and crafting results could land in it as in
  any chest; a full fishing chest makes the fisher drop the catch on the ground (new:ZombieWgoData.cs:7700-7710).
  Data, *not readable here*. **No action** (C).
- `GameSceneData` (diff, 129 lines): queued drops (`OnDropQueued`, `PlaceQueuedDrop`, `RequeueDrop`, `FindDrop`);
  `worldZones`/`wgoDataList`, which Global Storage, Owned Count and Built Count walk, are not touched. **No effect.**
- `UIMultiInventoryWindowData`, `PlayerOrderExecutor`, `MultiInventory`: not in the changed list. **No effect.**

### Owned Count (qol:GK2OwnedCount)

Touches: postfix `UITooltip.AddItemWidgets` (Patches.cs:12), reflection `UITooltip.instance` and
`smallDescriptionTextStyle` (Counter.cs:14-18), `UITooltipSeparatorWidgetData`, `UITooltipTextWidgetData`, storage
walk as Global Storage's (Counter.cs:126-197).

- `UITooltip` (diff-UITooltip.txt, 133 lines): `AddItemWidgets` itself unchanged in this update (its signature at
  new:UITooltip.cs:1446). Changes: new `ShowItemAt` (new:521-532) and `ShowCraftOutput(craftId, target, priority)`
  split out of `ShowCraftOutputCell`, both ending in `AddItemWidgets(..., addHeader: true, ...)`; the alchemy-mix
  tooltip header only shows the talent lock when > 0. No widget-data type, style field or layout changed. **No effect.**
- New callers reach our line: `PinnedRecipeResultHover.Show` (new:PinnedRecipeResultHover.cs:56-62: hovering a pinned
  recipe's result) and the item cells of pin rows/panels (`UIItemCellPinRow.Draw`, `PinnedItemsPanelEntry.Draw`, plain
  `UIItemCell`s). Owned Count's lines appear there with `addHeader: true` (own-tooltip setting satisfied); for the
  result hover this is *read*, for the pin rows' item cells it is *inferred* (they are ordinary `UIItemCell`s drawn with
  `Draw(item, isNeedItem: true, have)`, whose tooltip path was not traced). **Needs a look** (B5): a new place, near
  the screen edge on the Character window.
- `UIItemCell` (diff): an optional `pinStatus` image part. `UIItemCellPinRow`/`UIPinToggleButton`: new classes. Owned
  Count draws nothing into cells. **No effect.**
- The storage walk: `WorldZoneData`, `WgoData`, `WGODef` changes above do not touch `IsContainer`, `IsActive`,
  `OpenInMultiInventory`, `IsHidden`, `IsInteractable`. **No effect.**

### Tech Tree Search (qol:GK2TechTreeSearch)

Touches: postfixes on `TechTreePageWidget.Init/Redraw/Hide` (Patches.cs), reflection `TechTreePageWidget.scrollRect`,
`redSpheresLabel`, `tabButtonPrefab`, `TechTreeElementBaseWidget.selection`, `UIBugReportWindow.titleInput`
(TechIndex.cs:14-31), `GameBalance.techDefs`, `TechDef.linkedEntityWidgetDatas/TechState/tab/TreePos`,
`KnowledgeSystem.IsTechTabLocked`, `CharacterWindow.IsShownAndTop/LastOpenedPage`, `LazyInput.SetInputActivity`,
`TextStyleComponent.CurrentTextStyle`, `LazyAudio`, library options window.

- `TechTreePageWidget`, `TechTreeElementBaseWidget`, `TechTreeTabButton`, `KnowledgeSystem`, `UIBugReportWindow`: **not
  changed.**
- `TechDef` (diff): `InitTechDefs` now clears every def's child/parent/linked lists first, then inits all; adds
  `isConveyorTech`. `linkedEntityWidgetDatas` is still filled; our unlock search reads it at search time. **No effect.**
- `TechTreeElementWidget` (diff): `PlateSprites[] plates`, a conveyor-tech plate sprite. Our highlight uses the base
  class's `selection` image (unchanged). **No effect**; a conveyor tech card simply looks different.
- `TechPointDrop`, `TechPointsSpawner`, `UITechRevealedNotification`, `UITechRepUnlockedNotification`: physics and a
  `DescriptionLabel` override. Not used. **No effect.**
- `CharacterWindow` (diff): an `Update` override and gamepad keys `PinCountLess/PinCountMore`, only on the Main page with a
  gamepad (`LastOpenedPage != Main` returns early). The box is hidden while a gamepad is active (SearchBox.cs:370).
  **No effect.**
- `SmoothMouseWheelScroll` (LBT diff, used by `TechTreePageWidget`, new:TechTreePageWidget.cs:116): wheel deltas on an
  axis the scroll rect doesn't scroll are now dropped. We scroll through the game's own calls. **No effect.**
- `TextStyleComponent` (LBT diff): only a new `SetCustomLineSpacing` method; `staticFont`, `CurrentTextStyle` untouched.
  **No effect.**
- Steam Deck: `GUIElements` now forces gamepad mode and turns off mouse input on Steam Deck (new:GUIElements.cs:133-138).
  The search box is never shown there (SearchBox.cs:370). **Noted** (C).
- `PlayerController.SetControlTakenType` (library, via the options window): see the library section. **No effect**;
  the public 1.1.0 runs with its warning line until a rebuild.

### Event Decorations (qol:GK2EventDecorations)

What it really touches (read from source): patches on `TemporaryEventDates.IsHalloweenEvent()`/`(DateTime)`,
`HalloweenConditionalLoadContentPart.ShouldLoad`, `HalloweenHeadSkinOverride.Resolve(int)`,
`WorldData.AddMissingConditionalContent` (Plugin.cs:32-37, Halloween.cs:183-277); `GameSceneConfig.TryGetLoadedContent /
TryUnloadSceneDataContent / TryLoadSceneDataContentByName` and the decoration prefab's object names (`HalloweenDecorationsStatic`,
`Halloween<Area>`, `HalloweenFX`, `DecorLight*`/`Decor Light*`, `Obstacle*` colliders) (Decorations.cs:19-23, 95-230);
the ghost: `WgoData` `npc_ghost`, `GDPointData` `RT_spot`/`village_brothers_jeffry_02`, `MovementComponent` private
`endPos`/`status`, `IsMoving`, `OnPathCompleteEvent`, `ForceStop`, `WgoData.FireEvent("roll_action")`,
`SaveSystem.OnSaveWriteStarted` (GhostHome.cs). It touches **no** light, decal, WGO-part, chimney or variation class.

- `TemporaryEventDates`, `HalloweenConditionalLoadContentPart`, `HalloweenHeadSkinOverride`, `SaveSystem`,
  `TemporaryEventDates`-gated flow nodes: **not changed**. No new `Is*Event` method (Events.OtherGates scan unaffected);
  no +/- line in any diff mentions Halloween or an event gate. The head-override consumers (`SkinChangerGK2`,
  `SkinPresetGK2`, `UIWorkerIcon`, `DropViewAtomMesh`) call the same `Resolve`/`ResolveDropIconId`. **No effect.**
- `WorldData.AddMissingConditionalContent`: unchanged (only `ChangeWgoData` changed). **No effect.**
- `GameSceneConfig.TryLoadSceneWgoContentData` (diff, new:GameSceneConfig.cs:353-361): a destroyed cached instance is
  now dropped and the content instantiated again instead of returning a dead object. That is the path our "put up
  again" uses after a take-down. A fix in our favour. **No effect / noted** (C).
- `MovementComponent` (diff): `endPos`, `status`, `Status`, `IsMoving`, `OnPathCompleteEvent`, `ForceStop` all present
  (new:MovementComponent.cs:11, 104, 119, 244, 248, 439). New `teleportIfUnreachable` (default true) and
  `OnMovementStarted` lost its float argument (we don't subscribe). **No effect.**
- `Flow_GoTo` (diff, new:GK2.FlowCanvasNodes\Flow_GoTo.cs:94, 97): scripted walks now pass `teleportIfUnreachable: false`;
  a walk whose end can't be reached now fails instead of teleporting. The ghost's walks are `Flow_GoTo` walks
  (docs/seasonal-events.md:66-85). The failure path, *read* (new:MovementComponent.cs:1123-1140,
  `OnDestinationReachFailed`): status `None`, completion `Fail`, `onFinishPath` **still invoked**, then a Player.log
  error `MC: [<id>] cannot reach destination ...`, then `OnPathComplete`; `WgoData.OnPathComplete` fires the saved
  event only on `Success` (new:WgoData.cs:1044-1049). So:
  - the walk home (`go_home`, no saved event, its last step is `onFinishPath`): on a failure the callback still runs
    and teleports the ghost home. **No effect.**
  - a night leg (saved event `roll_action`): on a failure the event is not fired, so the ghost stands where the walk
    gave up, with no walk and no next step. Halloween on: `Tick` leaves it (GhostHome.cs:59), as the plain game does;
    `BeforeSave` leaves it too, unless it happens to stand within 1.5 of the edge point (GhostHome.cs:221). Halloween off:
    `Tick` fires `roll_action` and its graph sends it home, as before. Before this update the same leg teleported over
    the gap and went on. Whether any leg of the ghost's graph is unreachable is data (the walks' points against the
    navigation graph), *not readable here*. The mod's code needs no change; the in-game check is B3.
- `Flow_SetWGOPosition` (diff): a warning when its point is missing. **No effect.**
- Lights (`DayNightLight`, `LightFaker`, `LightRTManager`, `FireSourceLight`, `SwitchLightPolicy`,
  `LightEnvironmentPreset`): new `forceAlwaysFake` / `ignoreLocalShadowPolicy` per light. A faker still registers in
  `OnEnable` and unregisters in `OnDisable` (new:LightFaker.cs:107-130, new:LightRTManager.cs:365-386), so our
  `SetActive` on `DecorLight*` still turns a glow on and off. Whether the decorations' glows use the new flags is
  asset data. **No code effect**; covered by B1.
- `GroundDecal`/`SortedDecals`/`GroundDecalsCollection`: the death/blood decals (`customDeathEffectId`); not ours.
  `Wgo`/`WgoPart`/`WGODef`, `SetWgoVariationAction` (new: a conditional-drawer action calling `ApplyWgoPartState`),
  `HomeChimneySmokeView` (new: chimney smoke from an oven's craft state): none is reached by our code (the mod's source names none of these classes; their diffs were not read line by line). **No effect.**
- The decoration prefab (`RuinedTemple_ContentPart_6_Halloween`): an asset, *not readable here*. The in-game suite
  has a test for exactly this layout (12 groups, 140 items, 44 glows, 104 blockers, 3 other colliders;
  docs/event-decorations-tests.md:100) and for every switch including glow (:98). **Covered by the bench run** (B1).
- **Release state** (*read*): `dist\GK2EventDecorations.dll` is version 1.0.1 (FileVersion 1.0.1.0), dated
  2026-11-20 09:15, and its embedded manifest line for `PlayerController::SetControlTakenType` carries hash
  `BD2FE4F11CEDA188775EB0717889B567D0E844AE`. The date is before this game update, so that hash is the 1.012.9 one
  (*inferred* from the date; the new hash was not computed here). With `Safety.StopOnChangedGameCode` on by default,
  that 1.0.1 would disable itself on 1.013 as the public 1.0.0 does. That it is still waiting for upload comes from the
  memory notes of 2026-11-20, not from anything read today. **Rebuild before any upload** (see the rebuild line below).

## 2. The library (lib:)

Touches in the game: `UIGameSettingsWindow` (found through `LazyWindowsStackController.OnWindowOpened`,
SettingsRows.cs:157-165), `UISwitchButton` fields `increaseButton`, `decreaseButton`, `amountLabel`, `headerLabel`,
`gamepadNavigationItem` (SettingsRows.cs:84-88), `TextStyleComponent.staticFont` (89), `UISlider`, `LocalizedLabel`,
`LazyButton`, `GamepadNavigationItem`, `PlayerController.IsControlEnabledByType/SetControlTakenType(ByUI)`
(GameWindowAside.cs:160-190), MainGame pause, `InWorldSfxFilterController.ShouldEnable` patch (GameWindowAside.cs:294),
`GameKey` Up/Down/Left/Right/Dpad*/Select/Back/InGameMenu (RowControls.cs:684-709, SettingsButtons.cs:104/171,
KeyCapture.cs:97), `LLBase`, `LazyAudio`.

- `UIGameSettingsWindow` (diff, 114 lines): only the FPS-lock row's meaning changed: with VSync on it now offers
  monitor-rate fractions (e.g. 120 / 60 at 120 Hz) stored in the new `GameSettings.vsyncFrameDivider`
  (new:UIGameSettingsWindow.cs `IsFpsLockVSyncDivider`, `GetFpsLockLabels`, `RefreshFpsLockSwitch` also on `Open`).
  **No new `[SerializeField]` row, no new setting row in code**; the only new stored setting is `vsyncFrameDivider`
  (diff-GameSettings.txt). The row list and order live in the prefab (*not readable*). Our template is chosen at run
  time (the first `UISwitchButton` that isn't Language, isn't ours and whose value follows the language font,
  SettingsRows.cs:271-287) and its switch is destroyed on the copy before it wakes (446), so a row whose labels
  change at run time (FPS lock) would not hurt a copy. **No code effect**; B4 confirms which row is copied.
- `UISwitchButton` (diff): `ReinitLabels` clamps the index. Fields we read are unchanged. **No effect.**
- `GameSettings` (160 lines): frame pacing, legacy-divider migration (`MigrateVSyncFrameDividerIfNeeded`). Not used.
  **No effect.**
- `GUIElements` (diff): Steam Deck forces gamepad and disables mouse/touch input in the standalone input module. Our
  windows' gamepad paths (RowControls.cs:684-709, SettingsRows.cs:476) are what a Deck player gets. **Noted** (C).
- `PlayerController.SetControlTakenType` (diff-PlayerController.txt): a new `ByTeleport` case (physics non-kinematic
  flag); `ByUI` (ours) unchanged. **No effect**; this is the member the manifest flags for Tech Tree Search and Event
  Decorations, re-blessed by a rebuild.
- `PlayerInputHandler` (diff): hotbar keys 1-8 through `UIHotBarWidget.SlotKeys`. While our window is open the player's
  controls are taken (ByUI), so the handler doesn't run under it, as before. **No effect.**
- LBT `GameKey`: 11 new keys (UseHotBarItem5-8, AlchemyRecipes, PinRecipe, BuildingDetails, TakePinnedItems,
  PinCountLess, PinCountMore, AlchemyRemove); none removed (`Fold` still at id 111, now used by fewer windows). The keys
  we use are unchanged. Their default bindings are data (*not readable*); Tech Tree Search's Ctrl+F (Plugin.cs:154)
  is a raw `KeyboardShortcut`, not a GameKey. **No effect.**
- LBT `GameKeyIconType` (`Pressed = 2`), `LazyGameKeyTip` (`PinRecipe()` tip), `LLBase` (alias de-dup by HashSet: speed
  only), `TextStyleComponent` (new method only), `SmoothMouseWheelScroll` (axis filter), `UIButtonCollider` (click only
  while over, mask-aware hover; used by no game class in the decompile and not by us). **No effect.**
- `UINotificator` + notification classes: three-line notifications get tighter line spacing via
  `TextStyleComponent.SetCustomLineSpacing`. We raise no notifications. **No effect.**
- `MapVirtualCursor` (`FocusOn`/`CancelFocus`): not used. **No effect.**
- `HUD` (diff): keyboard hotbar placement in fights at ≤1280x720. Our windows have their own canvas
  (UiKit.cs:363-369). The only new high sorting order is the pin button's flying "+n" (701, new:UIPinToggleButton.cs:200),
  shown only on a press in a game window. **No effect.**
- Fonts: code shows nothing about the font assets. *Not checked*: whether `small_font`/`small_font_bold` changed again.
  The library's `l10n-fonts.py` against the new files is the check (B6).
- UI sounds: `LazyAudio` unchanged; `UIPinToggleButton.TryPress` uses "gui_click" (game side). **No effect.**

## 3. Overlap with the game's new features (facts only)

- Pinned recipes vs **Global Storage**: pins count and "take" ingredients from the pocket and one opened chest only
  (PinnedRecipesSystem.cs:270-318, 360); crafting from storage everywhere is still only ours.
- Pinned items panel / pin rows vs **Owned Count**: they show "have" = pocket count for pinned ingredients only
  (PinnedItemsPanelWidget.cs:104); totals across storage, per area and grades are still only ours.
- Chest icons vs **Owned Count**'s "in N chests": an icon over each visible chest holding a missing pinned ingredient
  (PinnedChestWorldIconPresenter.cs:143-188); no counts, visible chests only.
- Alchemy recipes window: a list of known mixes to put on the bench, with a craftable mark; none of our mods did this.
- Tech tree: no search added (`TechTreePageWidget` unchanged); conveyor techs get their own plate.
- Build menu: no built-count added; only the existing "(x/max)" for limited buildings (UIBuildingWidget.cs:117-121).

## Ranked list

**(A) Must change in code: none.** No source line in the five mods or the library needs changing for 1.013.

Rebuilds (a release step under the policies already set, not a code change): Event Decorations before any upload
(the 1.0.1 in `dist\`, 2026-11-20, carries the 1.012.9 `SetControlTakenType` hash and stops by default); Global
Storage 1.1.6 (storage off on 1.013 through `ChangedGameCode`; both changed members are harmless to it); Tech Tree
Search, Built Count, Owned Count only re-bless their manifests (they run with a warning now).

**(B) Must be checked in the game (after the rebuild and deploy)**
1. The bench: F4, Run all (Tech Tree Search's and Event Decorations' suites; the latter holds the decoration-layout
   test, 12 groups / 140 items / 44 glows / 104 blockers, and every switch incl. glow). All green, 0 warnings.
2. Built Count + the new pin button: a build desk tab with a building already built ("Name (n)") whose recipe has
   non-fuel ingredients (the pin shows). Look: does "(n)" run under or into the pin button; also a long name and
   German/Russian. Press the pin: the pinned entry's name has no "(n)". (*Inferred* harmless: the button seems to sit
   at the end of the ingredients row.)
3. The ghost on a Halloween night (Halloween "Always", stay up one night, sleep to morning): Player.log must not hold
   `MC: [npc_ghost...] cannot reach destination`; if it does, note where the ghost stands after it, and whether
   it gets home next morning (new: scripted walks no longer teleport when unreachable).
4. Library Settings rows: open Settings; our rows in their strip; the log's `the rows are copies of the game's "<row>"
   row` names the same row as on 1.012.9 (not Screen Size); with VSync on, step the FPS lock row, reopen Settings:
   our rows unchanged.
5. Owned Count: pin a recipe; on the Character window hover the pinned result and an ingredient cell, and the
   pinned-items panel's cells in a chest window: the Owned lines appear and the tooltip isn't cut off.
6. Fonts (a tool run, not the game): the library's `l10n-fonts.py` on the new font files, compared with 2026-11-17.
7. Global Storage (rebuilt): an alchemy mix whose ingredients and boost ingredients lie only in a chest of another
   zone, **the flask in the bench's own zone** (the flask check never uses storage, new:UIAlchemyWindow.cs:785):
   the recipes window marks it craftable, "apply" shows the counts, starting takes the items from that chest.

**(C) Noted, no action**
- Pins count the pocket only; with Global Storage a pin shows items "missing" that the bench would take from storage.
- Alchemy boost ingredients now follow `IncludeBuildAndAlchemy` (before: always global through the craft path).
- `GameSceneConfig` now re-instantiates a destroyed content instance (helps Event Decorations' put-up).
- `chest_fishing` (new) and fishing stations: counted as storage only if their data opens them in the multi-inventory.
- Steam Deck: forced gamepad, no mouse; Tech Tree Search's box never shows there; our windows use their gamepad paths.
- Eleven new GameKeys and the 8-slot hotbar: default bindings are data, not readable here.
- Conveyor techs have their own plate; FPS lock row reinterpreted (VSync divider); tighter 3-line notifications.
