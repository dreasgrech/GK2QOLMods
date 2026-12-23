# Game update 1.014.4 (Steam build 27578237): re-audit

On 2026-12-21 the game was updated on Steam from 27480838 (1.014.3) to 27578237 (1.014.4), a small hotfix with no
patch notes. The full audit is in the API repository's `docs/game-update-27578237.md`; this is the QOL side. Audited
2026-12-22 from the files.

**What changed in the game:** one class of code, `Flow_ChooseTimeSkip` (Skip Days at the rest bench can no longer open
its day choice twice), the rest bench's visual script (the keeper's controls taken while the choice shows), six
paddings in the developers' debug overlay, four scene meshes renamed with the same geometry, and the version.
`LazyBearTechnology` is not rebuilt; the engine is the same.

| Mod (public version) | Gate on 1.014.4 (`DepManifest verify`, the `dist/` DLL) | State |
|---|---|---|
| Event Decorations 1.1.1 | identical | runs as it is |
| Tech Tree Search 1.1.1 | identical | runs as it is |
| Built Count 1.0.6 | 1 changed (`UIBuildingWidget.Redraw`) | as on 1.014.3: runs with the warning |
| Global Storage 1.1.6 | 2 changed (`WgoData.GetCraftableMultiInventory`, `ZombieEquipmentInventoryWidgetData.UnequipToPlayer`) | as on 1.014.3: runs with its storage off |
| Owned Count 1.0.4 | 1 changed (`UITooltip.AddItemWidgets`) | as on 1.014.3: runs with the warning |

The three "changed" lines are the same against 1.014.3 (checked against the previous `Managed` folder): the members
changed in 1.012 and 1.013 (`docs/game-update-27081932.md`), not in this update; their public DLLs are older builds.
Global Storage still needs a rebuilt release to extend storage on 1.013 and later (open since the 1.013 audit).

**Compile check** (the API's `tools/build-all-nodeploy.sh`): every QOL project 0 errors, 0 warnings; Move Building
(retired) fails as before. Nothing of the mods' code touches the rest bench or the time skip.

**Nothing to change, no new versions.** Confirmed in the game 2026-12-22: the full bench run on 1.014.4, 2,701 passed, 0 failed, 0 warnings, 4 skips (none of them a fault).
