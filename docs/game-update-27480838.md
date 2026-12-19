# Game update 1.014 (Steam build 27480838): re-audit

On 2026-12-18 the game was updated on Steam from 27123206 (1.013.5) to 27480838 (1.014.3), a feature update with a new
engine (Unity 6000.3.9f1 -> 6000.3.30f1). The full audit is in the API repository's `docs/game-update-27480838.md`;
this is the QOL side. Studied from the files only; the game was not started on 1.014.

| Mod | Gate on 1.014 (`DepManifest verify`) | Build against 1.014 | State |
|---|---|---|---|
| Tech Tree Search 1.1.1 (public) | identical (150 entries), deployed and `dist/` | 0/0 | runs as it is |
| Event Decorations 1.0.1 (public) | **3 flagged**: `HalloweenHeadSkinOverride.Replace` and `Resolve` missing, `TemporaryEventDates.IsHalloweenEvent()` changed | **fails** (`Halloween.cs` 255) | **disabled at start**: a missing member disables whatever `StopOnChangedGameCode` says (`GameDependencies.Apply`) |
| Built Count | identical (35) | 0/0 | runs |
| Global Storage | identical (43) | 0/0 | runs |
| Owned Count | identical (61) | 0/0 | runs |
| QOL tests (`tools/GK2QOLMods.Tests`) | | fails: 25 lines in `EdAnswerTests.cs`, all the moved head methods | |
| Move Building (retired) | | fails: its `RemovePointer` targets are gone | retired 2026-10-30, nothing to do |

"Identical" covers the game's two assemblies. The engine's modules changed too; none of the members it removed is
used by any QOL source (checked by name). Whether BepInEx loads on the new engine is the first thing the next start
shows.

**Event Decorations:** the game added Christmas (17 Dec to 10 Jan: decorations in eleven areas, Santa hats, a weekly
snow day, Santa's shadow), its own events on/off setting and its own live refresh. Everything read and what it means
for the mod: `docs/seasonal-events.md`, section "Game 1.014". The fix for 1.014 alone is the head patch onto
`TemporaryEventHeadSkinOverride.Resolve`; Christmas support and the questions it raises are for the user to decide.
`tests/CecilScan-EventDecorations` on 1.014: every other target passes; FAIL `HalloweenHeadSkinOverride.Resolve` and
`Replace`; NOTE "new event Christmas". Its part is found by its own name (`Decorations.ContentName`), so the mod's
area switching never touches the Christmas decorations.

**Global Storage:** it patches the `UIMultiInventoryWindowData` constructor; the zombie equipment picker of the new
Zombie list is a new caller (with `addPlayerWorldZone` true). Unchanged code, a new way in: one look in the game.

**Fonts:** Japanese and Korean gained characters only; Chinese gained 5 and lost U+5188, which no text of ours uses.

**Tools:** `tools/game-bundles.py` now takes the Unity version from the game's `globalgamemanagers` instead of a
written-in 6000.3.9f1.

The pins and player notes say "game 1.013.4"; they move with the release that follows this update.
