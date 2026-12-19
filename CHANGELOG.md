# Changelog

Changes to the mods in this repository, per mod, newest first. Every change is added under **Unreleased** of its mod
when it is made; at a public release that heading becomes the version and date, and the entry is the Nexus changelog
text for that version. Released versions are never reused.

Versions when this changelog was started (2026-10-16): Global Storage 1.1.5, Built Count 1.0.6, Move Building 1.1.6,
Owned Count 1.0.4, Tech Search 1.0.0. Earlier changes are in git history and each mod's README.

## Global Storage

### Unreleased

- Audited against game 1.014 (Steam build 27480838, 2026-12-18; `docs/game-update-27480838.md`): nothing the mod uses
  changed. Its patched `UIMultiInventoryWindowData` gets a new caller, the Zombie list's equipment picker: a look in game.

- Built for game 1.013.4 (Steam build 27081932, 2026-12-02; `docs/game-update-27081932.md`): the game changed two
  members the mod patches (`WgoData.GetCraftableMultiInventory`, `ZombieEquipmentInventoryWidgetData.UnequipToPlayer`),
  so 1.1.6 runs on it with its storage switched off. Neither change asks anything of the patches; a build with the
  new manifest works as before.

- Audited against game 1.012.7 (Steam build 26624074, 2026-11-13; `docs/game-update-26624074.md`): nothing the mod uses
  changed.

- Audited against game 1.011.1 (Steam build 26404424, 2026-11-03; `docs/game-update-26404424.md`): nothing the mod uses
  changed. With `IncludeZombieOrderDelivery` on, `[F] Put` at an assistant-worked autocrafter now takes from
  storage only what the station still lacks (the game's change: a delivery puts in only the missing count).

### 1.1.6 (2026-10-30)

- Audited against game 1.011 (Steam build 26297960, 2026-10-30; `docs/game-update-26297960.md`): the one game member
  that changed, `WgoData.GetCraftableMultiInventory` (the zombie assistants' autocrafts), leaves the extension as it
  was; the mod warned and ran without the extension on 1.011 until this rebuild.
- No LINQ (it allocates garbage in a Unity game, 2026-10-25): the storages' order (fuel first, then the ones added,
  then by size) is sorted with a plain comparison, the same order as before; the dependency check at start (shared with every mod here) sorts and looks up without LINQ; the manifest it embeds is unchanged.

## Built Count

### Unreleased

- Audited against game 1.014 (Steam build 27480838, 2026-12-18): nothing the mod uses changed.

- Built for game 1.013.4 (Steam build 27081932, 2026-12-02; `docs/game-update-27081932.md`): the one member the mod
  patches, `UIBuildingWidget.Redraw`, gained a line for the game's new pin button. The postfix still fits; earlier
  builds run with a warning line at start.

- Audited against game 1.012.7 (Steam build 26624074, 2026-11-13; `docs/game-update-26624074.md`): nothing the mod uses
  changed.

- Audited against game 1.011.1 (Steam build 26404424, 2026-11-03; `docs/game-update-26404424.md`): nothing the mod uses
  changed.
- Audited against game 1.011 (Steam build 26297960, 2026-10-30; `docs/game-update-26297960.md`): nothing the mod uses
  changed; the build desk gained a Move row in every tab.
- No LINQ (it allocates garbage in a Unity game, 2026-10-25): the dependency check at start (shared with every mod here) sorts and looks up without LINQ; the manifest it embeds is unchanged.

## Move Building

### Retired, 2026-10-30

- **Retired** (the user, 2026-10-30): game 1.011 (Steam build 26297960) rewrote the remove pointer (five members the
  mod patched or read are gone) and has a Move row of its own in every build desk tab that relocates the same object,
  contents and references kept, as this mod did (`docs/game-update-26297960.md`). The last build, 1.1.6, stops itself
  on 1.011 with the members named; its DLL is out of `dist/` and the mod out of the build and scan lists; the source
  stays in `src/GK2MoveBuilding/` for history. Players on 1.011: delete `BepInEx\plugins\GK2MoveBuilding.dll` and use
  the game's Move row.
- No LINQ (it allocates garbage in a Unity game, 2026-10-25): the occupied-dock check and the walk through the
  scene's zones by priority are plain loops, the same results; the dependency check at start (shared with every mod here) sorts and looks up without LINQ; the manifest it embeds is unchanged.

## Owned Count

### Unreleased

- Audited against game 1.014 (Steam build 27480838, 2026-12-18): nothing the mod uses changed.

- Audited against game 1.013.4 (Steam build 27081932, 2026-12-02; `docs/game-update-27081932.md`): nothing the mod
  uses changed since 1.012.9. The Owned lines now also show on the game's new pinned recipes.

- Audited against game 1.012.7 (Steam build 26624074, 2026-11-13; `docs/game-update-26624074.md`): the one game member
  the mod patches, `UITooltip.AddItemWidgets`, has new code (the sermon branch's early return became an `if`, and a line
  for the PR machine's items is added at the end). The postfix still fits; the mod runs on it with a warning line at
  start until a build with the new manifest.

- Audited against game 1.011.1 (Steam build 26404424, 2026-11-03; `docs/game-update-26404424.md`): nothing the mod uses
  changed.
- Audited against game 1.011 (Steam build 26297960, 2026-10-30; `docs/game-update-26297960.md`): nothing the mod uses
  changed.
- No LINQ (it allocates garbage in a Unity game, 2026-10-25): the dependency check at start (shared with every mod here) sorts and looks up without LINQ; the manifest it embeds is unchanged.

## Tech Tree Search

### Unreleased

- Audited against game 1.014 (Steam build 27480838, 2026-12-18): nothing the mod uses changed; 1.1.1 runs on it as it is.

Development (2026-12-19): with the window library's submodule moved past `8197295`, the options window's Status row
grows to its value (the library's info rows, Event Decorations' fix): only a long Status, after a start that went
wrong, takes two lines; "Active" stays one row.

### 1.1.1 (2026-12-03)

Uploaded 2026-12-03 (`3969fdd`; the suite 18 passed, 0 failed; rehearsed from the zip over the user's settings with
Saddle Up 0.17.4 beside it, log clean): Nexus mods/421 (the user's word) and the Workshop item 3839100125, updated
13:22, checked through Steam's public API: 348,379 bytes, exactly the staged `workshop/GK2TechTreeSearch` files.

- Built for game 1.013.4 (Steam build 27081932, 2026-12-02; `docs/game-update-27081932.md`): the game changed one
  member the options window uses (`PlayerController.SetControlTakenType`, a new case for teleports); 1.1.0 runs on
  it with a warning line at start.
- **Fixed: on game 1.013 the game stuttered at every letter typed in the search box** (the user, 2026-12-03, in the
  1.1.1 rehearsal: "the frame rate is dropping when i type a letter"). Measured with a dev-only timing line (since
  removed): 98 to 185 ms inside `TechIndex.Find` a letter, 84 ms of it over 216 tech names and 97 ms over 436 unlock
  names, nothing thrown, the rows under 5 ms. The cause is the game's: `LLBase.L` and `HasL` walk the language's
  alias list (`aliases1.IndexOf`) at every call, the code the same in both builds, and on 1.013 a text costs 0.2 ms
  (the bench of 2026-11-17 on 1.012.9: 23.8 ms a whole search; 1.013 reworked how the alchemy mixes fill that list,
  the list itself not counted). The search asked the game for every name and every unlock at each letter. Now a
  tech's texts are read once and kept (`TechIndex.TextsOf`; dropped when the game's language or its tech list is
  another, a tech read again when its unlock list has another length), read ahead while the page is shown
  (`TechIndex.Warm` from the box's `LateUpdate`, at most 1.5 ms a frame; a search before its end reads the rest
  itself), and a tab's name is kept the same way. Measured after: 0.3 ms a letter, every frame at 8.3 ms. What the
  game hides is still asked of the game at every search. New bench scenario "the techs' texts are read once and
  kept: a search after that is quick" (every tech kept, reading ahead comes to its end, a full search under 4 ms).
  Still there, not from the search: one long frame (about 70 ms) right after the first click into the box.

### 1.1.0 (2026-11-19)

Built for game 1.012.9 (Steam build 26734308), on Nexus Mods and the Steam Workshop (the same DLL; both now carry a
`Languages\` folder beside it). For players: an options window opened from a row in the game's Settings window, the
mod in the game's 10 other languages, and two fixes for Japanese, Chinese and Korean (the result list's font, whole
names found). Settings carry over: the cfg keeps its sections and keys (`General`, `Layout`, `Safety`, the same
binds as 1.0.2). Uploaded 2026-11-19 (`e4f5724`): the Workshop item 3839100125 updated 00:41, checked through
Steam's public file details (346,843 bytes, the staged folder to the byte; the description the staged one).

- A settings window: the game's Settings window has a "GK2 Tech Tree Search" row under the game's own (a button above
  its OK button until 2026-11-18, never released; under Development below), its "Open" opening an options window in the
  game's look, with the Status line, the search box switch, searching what techs unlock, the number of results, the
  key and the stop-on-changed-game-code switch (descriptions, Defaults, gamepad). The cfg keeps its sections and keys;
  the Layout values stay the cfg's. (2026-11-15; the window code is the same as GK2 Donkey API's, `lib/GK2DreasUI`.)
- Development (2026-11-15): the window code comes from the GK2DreasUI submodule (`lib/GK2DreasUI`, compiled in through
  its `.targets`; `Plugin` fills `UiOwner`, declares the `SettingsPage` over its own binds with `numberSections: false`,
  runs `UiHost` each frame and lists the muffle patch). The DLL grew from about 60 KB to about 258 KB. The embedded
  dependency manifest now holds every game member the window code uses as well (the game's Settings window, LazyUI,
  the sound filter, MainGame): under this mod's one policy a game update that changes any of them is a warning at
  start, or a stop with `Safety.StopOnChangedGameCode`.
- With GK2 Mod Framework installed, the Mods menu's Settings button for this mod opens the mod's own options window
  (2026-11-17, the user's choice; GK2 Saddle Up and Event Decorations do the same). The Mods menu no longer lists the
  mod's settings as rows of its own: they were English only and a second place for the same values. Development:
  `FrameworkLink` registers one button setting ("Options") and points the framework's Settings button at the window
  with a prefix on its private `ModsMenuWindow.OpenSettingsPage(RegisteredMod)`, found by exact signature; without
  the prefix the framework's page shows the one button.
- The window's key row no longer says Ctrl + F "Clashes with GK2 Donkey API: DescendKey (Left Ctrl)" (seen at the
  first open, 2026-11-15): the library takes another mod's key on a modifier as held, and the plugin says it reads
  its key with BepInEx's exact test (`UiOwner.KeysExact`), so only an identical combination elsewhere is a clash.
- The result list uses the game's font for the game's language (2026-11-16). Its rows wore the font of the page's
  point counters, which the game keeps the same in every language (`tiny_font`: no Japanese, Chinese or Korean
  letters), so with the game in one of those three languages the techs' names in the list could not be drawn. Read
  from the game's files (2026-11-15: the counter's text style is marked "always the same font"; every font of the
  page swaps to the game's Japanese, Chinese or Korean font for a label that isn't). Seen in the game 2026-11-17 (the
  user, Japanese, the language switched in the running game with the page alive): eight results for 鍛冶 drawn whole,
  the box's own text too; the log: "the rows wear japanese (has every letter); the page's counter label wears
  tiny_font (LACKS 鍛冶場)". German the same day: `tiny_font`, as before. The
  rows now ask that style's font data for the language's font, again when the language changes; any failure keeps
  the old font. The dot between a result's tab and its unlock is a hyphen where the language's font has no such dot
  (the game's own Japanese and Korean text never uses one). With the developers' marker file, one log line a language
  names both fonts and the letters of the first result's name each can't draw (the font test of GK2 Donkey API's
  self-tests).
- The search finds whole names in Japanese and Simplified Chinese (2026-11-17). In those two languages the game puts
  an invisible break mark (a zero-width space, U+200B) into its texts where a line may break: between the words of a
  name in Japanese, between single characters in Chinese (7,355 and 8,438 of its 9,474 lines; 26 and 32 of the 51
  tech lines; no other language has one, measured in the game's word tables). The search compares letter for letter,
  so a query that spanned a mark found nothing: a whole name typed in Japanese, nearly any two characters in Chinese.
  The marks are dropped from the names, tab names and unlock names the search reads and shows, and from what is
  typed or pasted. To see in the game: 鉄の鍛冶 pasted in Japanese finds its tech.
- The settings window's own words (its buttons, the hints under the rows, the key box, the row in the game's
  Settings window) in the game's 10 other languages (2026-11-16): `Languages\<id>.csv` beside the DLL, the window
  library's own translations (the ones GK2 Saddle Up's window has). `Languages\en.csv` is the template a translator
  copies: every text of the mod, 39 lines.
- The whole mod in the game's 10 other languages (2026-11-17): German, Spanish, French, Brazilian Portuguese,
  Russian, Polish, Turkish, Japanese, Simplified Chinese, Korean. The settings window's own texts (13 lines: two
  tabs, five rows and their descriptions, the title), its Status row, and the search box's own three texts ("Search...", "No visible tech matches", "+3 more:
  type more letters"), which were fixed English before and now follow the game's language, also when it is switched
  in the running game. Each language written by one translator and read by a second (both Claude Opus), against the
  game's own words for the same things (the Tech Tree, techs, tabs, perks, the names in the "beer" example) and the
  window's shipped words; every language uses only characters the game's font for its text holds (below, under
  Development). The statuses' own sentences stay English (they change with the mod's state; decided 2026-11-16).
  Not yet seen in the game.
- Development (2026-11-17): the DLL grants the mods' in-game test plugin its internals by name (`TestAccess.cs`,
  `InternalsVisibleTo("GK2QOLMods.Tests")`; under Development below). Nothing changes for players.
- Development (2026-11-17): the search box's texts are `Word`s of the window library (`SearchWords.cs`:
  `search.placeholder`, `search.no_match`, `search.more`), handed to it with `UiOwner.OwnWords`, so they are in
  `en.csv` and every language file; `tools/l10n.json` gives them the box's room (14, 34 and 34 characters).
- Development (2026-11-16): `src/GK2TechTreeSearch/Languages/` is written by the window library's tools
  (`lib/GK2DreasUI/tools/l10n-sync.py`, `tools/l10n.json`): `en.csv` from the built DLL without the game
  (`tools/EnglishDump`), the window's 21 words in each language from the library's `Languages/`. It deploys beside
  the DLL and ships in the zip and the Workshop folder.

### 1.0.2 (2026-11-13)

Built for game 1.012.7, on Nexus Mods and, for the first time, the Steam Workshop (the same DLL on both: the Workshop
item adds `modinfo.json` for the game's Mods window). For players: the measurement line is gone; nothing else changes.

- Release tooling for the Workshop (2026-11-13): `tools/make-release-zip.py` also stages `workshop/<Mod>/` (not in git)
  for the game's Shift+F11 creator (`modinfo.json`, the plugin folder, `Thumbnail.jpg` from `media/workshop/<Mod>/`,
  `_description.bbcode` from `media/GK2_<Mod>_Workshop.txt`, `_changenote.txt` from `docs/nexus/`); `--no-zip` and
  `--no-workshop`. `tools/workshop-thumbnail.py` and `tools/workshop-gallery.py` cut the item's pictures from a
  screenshot. `tools/check-dist.py` and `tools/release-scans.sh` take a mod list, so one mod releases while another's
  dist waits for its re-audit (Owned Count 1.0.4 against 1.012); `make-release-zip.py` passes its mods on.
- Audited against game 1.012.7 (Steam build 26624074, 2026-11-13; `docs/game-update-26624074.md`): nothing the mod uses
  changed.

- Audited against game 1.011.1 (Steam build 26404424, 2026-11-03; `docs/game-update-26404424.md`): nothing the mod uses
  changed.
- **No more measurement line in the log** (2026-10-30): the first open of the search box in a session wrote a
  `[measure]` line with the page's and the box's rectangles to `BepInEx\LogOutput.log`, a developer measurement from
  2026-10-04 that 1.0.1 shipped ungated. Removed; the box's layout has used fixed defaults since then.
- Audited against game 1.011 (Steam build 26297960, 2026-10-30; `docs/game-update-26297960.md`): nothing the mod uses
  changed.

### 1.0.1 (2026-10-29)

The first version on Nexus Mods (the zip extracts into the game folder: `BepInEx\plugins\GK2TechTreeSearch\`).
Nothing changes for players.

- Renamed from GK2 Tech Search to GK2 Tech Tree Search: the file is `GK2TechTreeSearch.dll`, the ID `dreas.gk2.techtreesearch`.
  Your settings are copied from the old `dreas.gk2.techsearch.cfg` on the first start. If the old `GK2TechSearch.dll` is
  still in `BepInEx\plugins`, this one stays off and the log says so: delete the old file.

- No LINQ (it allocates garbage in a Unity game, 2026-10-25): the dependency check at start (shared with every mod here) sorts and looks up without LINQ; the manifest it embeds is unchanged.

### 1.0.0 (2026-10-04)

- First release, on GitHub (`dist/`): the search box, searching what techs unlock, the jump, the Mods-menu rows with GK2 Mod Framework.

## Event Decorations

### Unreleased

Development (2026-12-19): the store pages' Christmas pictures made by the in-game suite and one script. A new group
"Page pictures" (`EdPagePictures.cs`, five scenarios, each hiding the bench): the village square at dusk round the
Village group's middle Christmas tree (the dusk picked by a luminance sweep, kept in `dusk-sweep\`), the Golden
Horse's front at dusk from one spot twice (Christmas only, and with Halloween's decorations forced; found by the
tavern door's GD points), the tavern inside in the indoor lighting, a worker zombie in a Santa hat when one is loaded at
the keeper's grounds, and the options window (the Christmas tab; the General tab with the game's events switch off and
its notice line). Written at the screen's own resolution to `BepInEx\GK2-page-pictures\<time>\` with a `pictures.tsv`
(time, lighting, camera, the subject's box, luminance). The time of day and the lighting preset are shown for a shot
and put back (`EdTime`: `EnvironmentEngine.SetTimeOfDayFake` and the engine's own preset swapped, then
`ResumeTimeOfDayFromData`; a suite hold too); the settings, the camera, the HUD, the game's events switch and the
window as the other picture tests put them back; the game's settings file held. `tools/page-pictures.py <folder>` cuts
the media files with fixed boxes round each subject (`media/README.md`, "Christmas (1.1.1)"): the 560-wide pictures,
a 1300x372 Nexus header, a square Workshop thumbnail and the gallery JPGs, under new names; it never replaces an
existing file without `--overwrite`. `EdPictureTests`' picture helpers are internal now for it, and its window cut is
one method (`WindowOnScreen`).

### 1.1.1 (2026-12-19)

1.1.0 was prepared (committed and tagged) but never released: 1.1.1 carries all of it (the section below) and the
game's events switch first, here. Players come from 1.0.1; the player notes say everything since:
`docs/nexus/event-decorations-1.1.1-changelog.md` and `event-decorations-1.1.1-workshop-changenote.txt`. Settings carry
over from 1.0.1 as in 1.1.0. Built for game 1.014.3 (Steam 27480838); the in-game suite on the final code (window
library `ab8ace7`, before the version was raised) 2026-12-19: 326 passed, 0 failed, 0 warnings, 1 skipped (the
Santa-hat townsperson, none loaded).

- **The game's own events switch now decides first** (the user, 2026-12-19): while the game's "Event Decorations"
  setting (its Settings window) is off, nothing of any event shows (decorations, ghost, zombie head, Santa hats, snow),
  whatever the mod's settings say: By date, Always or your own dates. In 1.1.0 "By date" followed it and "Always" and
  your own dates won over it. Switched on, everything shows as the mod's settings say.
- While that setting is off, every tab of the options window says so at its top: "The game's own events setting is
  off: no event decorations are shown.", with a button "Turn it back on" that switches it on as the game's own row
  does (the game shows that row only while an event is on by its dates; the button works any day). The line goes
  away as soon as the setting is on again, from the button or the game's Settings. The line stands out from the rows
  round it (a warm band across the window, the words in the warm colour), and the button works in the main menu too
  (the user, 2026-12-19), as the game's own Settings row does there.
- "On today" and Status say when the game's events setting is off.
- The new texts in the game's 10 other languages, translated and proofread per language.

Development: `GameEvent.IsOn()` asks `TemporaryEventDates.AreEventsEnabled()` first (`Events.GameSwitchOn`), then the
mode and dates (`InSeason()`, the game's dates through its dated overload, `Events.GameSeason`); the plain gates, both
`ShouldLoad`s, the head patch and "On today" all go through it. The dated gate overloads answer the mod's settings
without the switch (`Halloween/Christmas.ScriptsInSeason`), as the game's own dated overloads do: `IsAnyEventDate`
(whether the game shows its row) and the refresher's ghost go-home row ask them so. The line is a window-library button
row per tab (`OptionsPage.GameSwitchRow`, `visible:` while the switch is off, its label one word for the three tabs:
`EdWords.GameSwitchOff` via `LastRowSays`; the rows' own label a fixed short name, `OptionsPage.GameSwitchRowName`, so their description and button keys, `button.game_events_setting.*`, survive a rewording of the line); its button calls `Events.SwitchGameOn` (`temporaryEventsEnabled = true;
ApplyTemporaryEventsSettings()`). New words: `game_events_off.line`, `today.game_events_off`,
`status.active_game_events_off`; `tools/l10n.json` gives the line a room of 110. Offline truth table rewritten to the
new rule (46,129 checks over 2,880 combinations, all passing; also the line's visibility and Status);
`CecilScan-EventDecorations` checks the switch's field, `ApplyTemporaryEventsSettings` (saves, notifies) and the game's
own row. In-game tests: `EdChristmasTests.GameSwitch` rewritten (switch off: nothing of either event for By date,
Always and own dates; the dated gate still the mod's), new `EdWindowTests.GameSwitchLine` (the line on every tab only
while off, live; the button pressed in the window: switch on, the game's settings file saved once but held by a new
suite hold that skips `SaveSystem.SaveGameSettings`, decorations back), `Lines` and `EdLayoutTests` with the switch off
(4, 30 and 30 rows); `EdRun.GiveSettingsBack` puts the game's switch back before the world is matched. Run in
game 2026-12-19 with the change below (the suite green, above).
Development, the rehearsal of 2026-12-19: the game sets its Settings window's events row once, when the window is
made (`UIGameSettingsWindow.Init`), and never reads the setting again, so after "Turn it back on" the row still read
"Off" (the user, in rehearsal 1). `Events.ShowGameRow` sets it from the setting (`UISwitchButton.UpdateField`, callback
not fired) at the press when the game's window exists, and a postfix on `UIGameSettingsWindow.Open` does it at every
opening (`UIGameSettingsWindow_Open_Patch`); `EdWindowTests.GameSwitchLine` checks the row reads On after the press,
the start test checks the patch.


Development (2026-12-19, the same day): the line is the window library's new notice row and its button works outside a
game (the library after `024c41c`: `page.Button(..., notice: true, outsideGame: true)`; a band behind the row in the library's
warning colour, RGB 0.95 0.62 0.35, at 12% with a one-pixel frame of it at 50%, the label in it at full strength, the
row 8 px taller than its label needs; every other button still greyed outside a game). The main-menu call was read in
game 1.014.3 before: the game's own Settings window opens from its main menu and its row makes the same call there;
`SaveSystem.SaveGameSettings` writes the settings alone; `TemporaryEventContentRefresher.Refresh` returns unless
`MainGame` is in a game with a save, and the other two listeners (a zombie drop view, a worker icon) redraw only what
they show; a save loaded after reads the setting (`WorldData.PrepareForGame`, the conditional content's `ShouldLoad`).
Tests: `EdWindowTests.GameSwitchLine` checks the notice on every tab (`EdWindowTests.Notice`: the band behind the row
in its colour, as tall as the row, round the label and the button, the label's colour) and, through the library's
`OptionsWindow.TestOutsideGame` (the rows' rules as in the main menu, the window open), that the button is usable,
not greyed and not "Only in a game", with a control (the same row without its opt-in greyed and saying it), then
presses it there; `EdLayoutTests` checks the notice in every language and tab, and no longer lists a greyed
description for the line (it is never greyed). Built against the library change; the suite green in game
2026-12-19 (above).

### 1.1.0 (2026-12-19)

Built for game 1.014 (Steam 27480838, game 1.014.3, Unity 6000.3.30f1; `docs/game-update-27480838.md`), which stopped
1.0.1 at start (the Halloween head table's methods it patched were gone). Christmas added in the same release (the
user, 2026-12-18). Player notes: `docs/nexus/event-decorations-1.1.0-changelog.md` and
`event-decorations-1.1.0-workshop-changenote.txt`. Settings carry over: 1.0.1's cfg keeps its sections and keys, and
a `[Christmas]` section is added with its defaults.

- **Christmas** (the game's new event, 17 December to 10 January): its own tab, built as Halloween's. Its mode (by the
  game's dates or yours, always, never); its parts, each with Christmas or never: the decorations, the Santa hats (two
  zombie heads and two of the townsfolk), the snow on the day of Wrath; the decorations by area (village, port,
  crossroads, your grounds, warehouse; your house, tavern, restaurant, barracks, warehouse and astrologer inside) and by
  kind (Christmas trees, wreaths, bells, candles, garlands, other decorations, Santa's shadow); candle flames and lights;
  Christmas trees blocking the way. "On today" names both events. Read from the game: `docs/seasonal-events.md`,
  "Game 1.014".
- **The game's own events switch** (its Settings window, while an event is on): an event left on "By date" with the
  game's dates follows it; the mod's "Always", "Never" and your own dates are the mod's word and win over it (the user,
  2026-12-18).
- A change in the mod's options now also tells the game its events changed, as its own switch does: zombies on the
  ground or carried redraw their heads, and a snow day starts or ends by the game's own rows.
- Halloween's zombie head through the game's new shared head lookup (`TemporaryEventHeadSkinOverride.Resolve`), with
  Christmas's table after Halloween's as the game orders them; each table follows its own part only (with the ghost on
  "Always", Halloween's table no longer comes through the gate into Christmas).
- The options window: "On today" (and Status, after a start that went wrong) no longer runs into the row under it when
  it takes two lines; its row grows to fit.
- The new texts (the Christmas tab, its rows and descriptions: 68 lines) in the game's 10 other languages, translated
  and proofread per language (2026-12-18); `TranslationScan` and the sync check green.

Development: the decorations code serves both events (`DecorationSet`: part, groups, kinds, glow and blocker names per
event); `EventParts.cs` (the shared area and kind), `Christmas.cs`, `EventHeads.cs`. The in-game suite: Christmas's gate,
condition, hats and snow row in every combination; the two head tables together; its decorations in the world (every
area, kind, Santa's shadow, glow, blocking); the run holds the game's events switch and puts Christmas on Never for the
Halloween tests; the game's own events switch against the mod in the running game (By date follows it, Always and Never
win). The offline truth table (`tests/HarmonyHarness-EventDecorations`) has Christmas's table and the game's
switch on and off: 36,049 checks over 2,880 combinations, all passing; it reads which head table a decision went for
from the game's own `lookupFailed` flags. `tests/CecilScan-EventDecorations` checks both events' gates, conditions and
the new head classes. `tools/game-bundles.py`: the Unity version read from the game; a `mono` subcommand; an `odin` subcommand (a MonoBehaviour stored in Odin's binary format, decoded as a tree of named values:
the baked dock points of the power sources were read with it).

Development (2026-12-19): four in-game tests new. "In every language of the game, in its own font, every text of the
window fits its box" (`EdLayoutTests`): the game's language switched to each of its 11 as its Settings window does
(unsaved; the suite holds it, "the game's language"), the window opened in it, every tab measured with the window
library's text-room measurer (`lib/GK2DreasUI/dev/TextRoom.cs`, linked alone into the test project): one-line texts at
their smallest size, wrapped ones by height, the drawn text against its box, every description at 75%, every choice's
word on its face and in its open list at 80%, the Defaults question, "On today" and Status in their longest cases made
by the mod's own code (the long Status sentences of a start that went wrong a warning), and every character's glyph in
its font (the glyph check in another language than the game's, open since 2026-11-19); the measures in
`BepInEx\GK2-ed-text-room.tsv`. A group "Pictures" (`EdPictureTests`, the bench's panel hidden): Christmas's decorations
area by area and Santa's shadow, the world camera itself stepped over each area (its CinemachineBrain off, whole pixels
of what it renders into; the suite holds it, "the game's camera") and the views stitched, each area's group switched off
against the same view shot twice; a townsperson in a Santa hat (head 124 or 660), skipped when none is loaded; the
Christmas tab in English, German and Japanese cut from the screen; written to `BepInEx\GK2-ed-pictures\<time>\` with a
`pictures.tsv`. The test project references `UnityEngine.ImageConversionModule` (PNG). It builds once the window
library's submodule is moved to the commit that adds `dev/TextRoom.cs`.

Development (2026-12-19, after the first run of those tests): the window library's info rows grow to their value (the
library's commit after `8197295`; the submodule moves to it): the row as tall as its label or its value needs, the rows
placed again when a refresh changes the value's lines. `EdLayoutTests` shows each case of "On today" and Status in its
row (the row's value read from the case for the while, put back after and by the window's hold) and checks the drawn
value inside its box, the box inside its row and every row of the tab under the one before, and the row's height back
after; Status after a start that went wrong is a check now, no longer a warning (the warning was for the overflow known
then). `EdPictureTests`: the views overlap by 4 pixels a side and only their inside is stitched (the screen's outermost
line is drawn dark: dark seams in the first pictures), with a check that no seam line is darker than the lines around
it; the limit of a stitched picture raised to 24 million pixels (Village pictured whole, 2x3 views at 1440p); each
area's comparison at the view holding most of its group, three shots with the world held still (`EdCamera.Freeze`:
`Time.timeScale` 0, the lights' flicker and the cloud shadows' wind scroll held, both on real time in the game's code,
NGSS's temporal shadow jitter cleared; put back after and by the camera's hold) and counted only inside the group's own
renderers' screen rects, the residual
noise said per area; a new test "Santa's shadow" replaces the old "has an enabled renderer" check (nothing of it is
drawn at rest, by design): its trigger's settings read and checked (5%, 50 to 60 s, "fire"), the flyover fired on
Pivot's Animator, pictured while it crosses with the camera following it, then put back (the trigger cleared, the
animator rebound, every transform and sprite as it was, the bells' sound stopped); the Santa hat test searches the
townsfolk where the camera looks (the keeper's spot, then every view of each outdoor area) and pictures the first with
head 124 or 660 it finds, skipping only when no area had one (the heads seen per area said). The test project also
references `UnityEngine.AnimationModule`, `UnityEngine.ParticleSystemModule` and `Unity.Postprocessing.Runtime`.

### 1.0.1 (2026-12-03)

Uploaded 2026-12-03 (`551ba3a`; the suite 261 passed, 0 failed; rehearsed from the zip as an update over 1.0.0's
settings, log clean): Nexus (the user's word) and the Workshop item 3842586770, updated 13:47, checked through Steam's
public API: 496,104 bytes, exactly the staged `workshop/GK2EventDecorations` files. The first upload since 1.0.0.

- Built for game 1.013.4 (Steam build 27081932, 2026-12-02; `docs/game-update-27081932.md`): the game changed one
  member the options window uses (`PlayerController.SetControlTakenType`), and this mod stops on changed game code
  by default, so 1.0.0 is disabled on 1.013 until this build.

- Game 1.013 rewrote the ghost's script: its walk home has a saved next step now and the game puts a stray ghost
  home at each load while Halloween is off (`docs/seasonal-events.md`). The mod's handling needs no change: it leaves a
  walk with a saved next step to the game and still repairs a save made on an earlier build. The bench scenario
  "before a save is written" tells the two by what the walk carries (`EdGhostTests.BeforeSave`).

Built for game 1.012.9, a day after 1.0.0, for two things the user found in its date boxes and one in its ghost ("i typed 11-1A to test it
out and the mod let me do that, which seemed weird"; then: "change it from month-day to day-month and migrate any
settings ... so we keep existing inputs").

- **Your own dates are written day-month**: `24-10` is 24 October (1.0.0: month-day, `10-24`). The two rows are
  "Your own dates: from (day-month)" and "to (day-month)"; their descriptions, the "On today" remark and the log say
  day-month, in English and the ten languages (five lines each, the language's own words for month-day swapped and
  the example dates turned round by one rule, written through the translation writer, read by a second reader:
  50 of 50 as they should be).
- **Dates set in 1.0.0 are converted, once, so the same days stay set**: `11-01` to `11-20` becomes `01-11` to
  `20-11`. A settings file 1.0.0 wrote is known by what it lacks: the line `[General] DateForm`, which every later
  version writes (cfg only). Only a file that was there before the start without that line is converted; the line's
  value decides nothing, so nothing that puts a default back can turn the dates round a second time. The dates and
  the line are written in one save. What 1.0.0 itself did not take as a date (`11-1A`, or `24-10`, typed the other
  way round already) is left as it is; one line in the log says what was done with each date.
- **Fixed: the date boxes took any text.** A box takes digits and the dash, five characters at most; when the typing
  ends (Enter, a click elsewhere), a text that is no day of the year is refused and the box says again what it held
  (`13-40`, `31-4`, `24-`), a day is kept and tidied (`1-11` becomes `01-11`), an emptied box means no own date. A
  value already in the settings that the box could not have typed (a leftover of 1.0.0, the cfg by hand) is shown
  whole and left alone until it is changed; for it the warning in the log and the "On today" remark stay.
- **Fixed: a save made while the ghost walked home in the morning could leave it standing in the village**, for
  the day while Halloween was on and, once the mod was removed, until the next Halloween (the user, reading the
  page's own advice to set Halloween to Never before removing the mod: "it seems like a bug"). Read from the game's
  code: the game saves when the keeper wakes up (`EnergySystem.StopSleeping`, the only caller of `SaveSystem.Save`),
  which is the hour of the ghost's walk home; that walk's last step, the jump to its home point, is the walk node's
  own callback and is not saved, and the walk carries no saved event for its end. A leg of the night walk is saved
  with its event (`roll_action`), and at its end the game's own script sends the ghost home when Halloween is off, so
  that one mends itself. The plain game has the fault on its own Halloween days; with Halloween on Always there is
  such a morning every day of the year. Now, before a save is written (the game's own
  `SaveSystem.OnSaveWriteStarted`, listened to, no patch), a ghost the game could not finish by itself is put home,
  as the walk's last step would: one on its walk home, and one standing on no walk where that walk ends (what
  such a save loaded into). Only that walk and its end are touched, told by where they lead (the point at the
  village's edge): a ghost on a leg of its night walk is left, and so is one walking or standing anywhere else, so
  that nothing a later game may have the ghost do is cut short. No save made with the mod running holds the state any more, so the mod can be
  removed at any time; the advice is gone from the pages. `SendGhostHome = false` (cfg) switches this off too, and
  with "Mod enabled" off the game is left as it is. The embedded manifest grew from 133 to 140 entries. New in the
  suite: "before a save is written, a ghost on its walk home or standing at that walk's end is put home; on its
  night walk or anywhere else it is left" (the ghost told its own events, the mod's handler called; no save is written by a test).
- Development: the window library's text row takes three optional things for this (`allowed`, `limit`, `accept`;
  a text row without them is the free text box it was). `Events.cs`: `ParseDayMonth`, `TypedDate` (the box's check)
  and `OldDates` (the conversion; `ParseMonthDay` reads a date as 1.0.0 did, for it alone). Tests: every date in the
  in-game suite and in the offline truth table turned round, with dates that are valid one way only (`24-10` taken,
  `10-24` and `11-30` refused); new in the suite "the date boxes take digits and the dash, and refuse what is no day
  of the year" (the open window's own boxes: the filter key by key, twelve texts at the end of typing, a stored
  `11-1A` shown and left alone) and "a settings file of 1.0.0 keeps its days" (nine 1.0.0 files, a first start, a
  later file, each started three times, on scratch files); the same nine files and ten typed texts in
  `tests/HarmonyHarness-EventDecorations`, which runs in the release scans without the game.

### 1.0.0 (2026-11-19)

The first release. Built for game 1.012.9 (Steam build 26734308), for Nexus Mods and the Steam Workshop (the same
DLL, with a `Languages\` folder beside it). Uploaded 2026-11-19 (`3441f6a`): a new Nexus page (the user's) and a
new Workshop item, 3842586770, created 20:45 and checked through Steam's public file details (489,052 bytes, the
staged folder to the byte; the description the staged one; public). What it is:

- Halloween when the player chooses: By date (the game's dates, 24 October to 7 November, or their own first and
  last day), Always or Never. The default is By date, so out of season nothing changes until they pick Always.
- Its three parts each With Halloween or Never: the decorations, the ghost walking at night, the Halloween zombie
  head.
- The decorations by area (11) and by kind (7), the candle and lantern glow, and whether they block the way.
- A change applies at once: the decorations go up or come down without a reload.
- An options window opened from a "GK2 Event Decorations" row in the game's Settings window (General with "Mod
  enabled", Status and "On today"; the Halloween tab), in the game's 11 languages. With GK2 Mod Framework, its
  Settings button opens the same window.
- While Halloween is off, a ghost the game left standing in the village is sent home.
- The mod adds nothing to a save. `Safety.StopOnChangedGameCode` is on by default: after a game update that changed
  game code the mod uses, it stays off until an updated version.
- A later game's event is named once in the log and left to the game.

**How it got there, 2026-11-11 to 2026-11-18.** None of the states below was released. The entries stand as they
were written, the later ones overruling the earlier: the modes were first called Auto / On / Off (the cfg's values
still), the row in the Settings window was a button until 2026-11-18, a part had an "Always" until the same day,
and the mod found and switched other events itself until then.

- New mod: choose when the game's temporary events show. Halloween gets a mode: Auto (the game's dates, 24 October
  to 7 November), On (every day) or Off (never). It covers the decorations, the ghost's night walks and the
  Halloween zombie head. The decorations change from the next save load.
- The options window's own words (its buttons, the hints under the rows, the button in the game's Settings window)
  in the game's 10 other languages (2026-11-16): `Languages\<id>.csv` beside the DLL, the window library's own
  translations. `Languages\en.csv` is the template a translator copies (97 lines). Written by the window library's
  tools, as Tech Tree Search's.
- The whole options window in the game's 10 other languages (2026-11-17): German, Spanish, French, Brazilian
  Portuguese, Russian, Polish, Turkish, Japanese, Simplified Chinese, Korean: every row, choice, heading and
  description (75 lines) and the Status row. Written and proofread as Tech Tree Search's (one translator and one
  second reader a language, the game's own words for its places and things, only characters the language's font
  holds). The "On today" line's value and the statuses stayed English then (decided 2026-11-16; translated
  2026-11-18, below). Not yet seen in the game.
- The Astrologer area's description says "Inside the astrologer's tower." (it said "house"; the game's own name of
  the place is the Astrologer's Tower; found by the translators, 2026-11-17).
- Development (2026-11-17): the DLL grants the mods' in-game test plugin its internals by name (`TestAccess.cs`,
  `InternalsVisibleTo("GK2QOLMods.Tests")`; under Development below), and the decorations' content name is internal
  for it (`Decorations.ContentName`). Nothing changes for players.
- With Halloween off, a ghost the game left standing in the village is sent home.
- An event a later game update adds is left to the game (2026-11-18, the user: "we can't have the mod auto detect
  new events because this is something that we should do"). Until then the mod looked for every other event check
  of the game's at its start and gave each a cfg section, a tab "(new event)" with By date / Always / Never and own
  dates, and a patch on the check: switches for game content nobody had read, which could place or start things
  that end up in a save, and code that had never met a second event (the game has only Halloween). Now the mod
  switches Halloween alone; another event shows on the game's own dates, as without the mod, and is named once in
  the log ("The game has N event(s) this version of the mod doesn't know (...)"). `tests/CecilScan-EventDecorations`
  names a new event at every game update; its options come with a version written for it.
- "On today" and Status in the game's language (2026-11-18, the user's yes; they were English in every language,
  being built in code and not a row's label or description). 18 words of the mod's own, 17 since a part lost its
  Always the same day (`EdWords`, through the
  window library's `UiOwner.OwnWords`): the pieces of the "On today" line (the event with what shows, the list's
  items and how they are joined, "set to Always", the remark about dates that don't count, "the game's own dates")
  and the statuses (Active, Off with the switch's name, not started, and the five sentences of a start that
  failed, each with its number). The names inside the lines are the window's own, so a line names a thing as its
  row does: the event as its tab, "Always" as the part's choice, "Mod enabled" as the switch's label. The remark
  about dates was reworded so it needs no brackets inside the line's own: "your own dates don't count: both are
  needed, as month-day like 10-24, so the game's dates apply". `Languages\en.csv` has 115 lines; the ten languages
  written and proofread as before (one translator and one second reader a language). `Plugin.Status` stays English
  for the log and for the framework's build confirmation.
- Optional GK2 Mod Framework integration: the mod in the game's Mods menu, its Settings button opening the mod's own
  options window (below).
- Own dates for Auto (Start / End, month-day, may wrap the new year), for every event.
- Halloween's decorations, ghost and zombie head can each be switched off on their own: a part is "With Halloween"
  or "Never"; Halloween set to Never turns all three off (greyed in the options window), and the areas and kinds are
  greyed while the decorations can't show.
- A part has no "Always" (taken out 2026-11-18, the user's pick). Until then each part had With Halloween / Always /
  Never, and a part on Always showed while Halloween itself was off: "Halloween: By date" beside decorations up all
  year, and an "On today" line reading "decorations (set to Always)", was taken for a bug twice by the mod's own
  user (2026-11-15 and 2026-11-18). Now Halloween's row alone says when, and a part only whether it takes part.
  Decorations all year without the ghost: Halloween on Always, the ghost on Never. What is no longer possible:
  decorations all year with the ghost keeping to the Halloween dates. The cfg values are `Event` and `Off` (`On` is
  gone; the mod was never released with it). The descriptions of the Halloween row and of the three parts lost
  their sentences about it, in English and in the ten languages (seven lines each, the proofread texts changed as
  little as possible, read by a second reader a language); the "On today" line lost "(set to ...)" and its word.
- Decorations per area (village, port, your grounds, your house, tavern, restaurant, barracks, astrologer, warehouse,
  dungeons) and per kind (pumpkins, garlands, scarecrows, pies, plants, other props, bats and glowing eyes), candle
  glow on/off, and walk-through decorations.
- The decorations go up or down at once when a setting changes.
- An "On today" line says what of each event shows today.
- The window's choices say what they do: an event's mode is By date / Always / Never, a part's With Halloween / Always /
  Never (the cfg keeps Auto / On / Off and Event / On / Off).
- A settings window: the game's Settings window has a "GK2 Event Decorations" button opening an options window in the
  game's look: General ("Mod enabled", Status, "On today") and one tab per event, Halloween (mode, own dates, then the
  headings Parts of the event, Areas, Kinds of decorations); descriptions, Defaults, gamepad. The own dates are greyed
  unless the mode is Auto, every row but "Mod enabled" while it is off. The GK2 Mod
  Framework's Settings button opens this window: its Mods menu keeps no rows of its own. (2026-11-15)
- Settings gone through (2026-11-15): "SwitchWithoutReload" is gone (the decorations always go up or down at once);
  "SendGhostHome" stays in the cfg only, not in the window (a fix for the game's lost walk home, on by default); the
  areas' and kinds' keys moved from [Halloween Areas] / [Halloween Decorations] into [Halloween] (unreleased: nothing
  carried over). Each area and kind checked against the game's decoration data: every group and every item of 1.012
  is under one of them. The log says what is on after each change (groups, items, glows, blocking colliders).
- Fixed: a part following Halloween's dates could take the Ghost setting's answer instead. The game's own code for the
  decorations and the zombie head asks the same gate the ghost's scripts ask, which the mod answers with the Ghost
  setting: with the ghost set to Always, the decorations (at load) and the zombie head showed out of season too, and with
  it set to Never they stayed away in season. Those two now get the game's real date check (2026-11-15).
- The "On today" line says when a part shows only because it is set to Always ("decorations (set to Always)"), and when
  your own dates don't count (only one of the two, or not month-day like 10-24: the game's dates apply).
- After a save loads, the mod checks that the decorations are up or down as the settings say; if not, a warning in the
  log and it puts that right.
- Safety.StopOnChangedGameCode is on by default in this mod and only in the cfg: after a game update that changed game
  code the mod uses, it stays off until an updated version (2026-11-15).
- With "Mod enabled" off, the decorations' areas, kinds, glow and walk-through are as the game made them too
  (they still applied before; 2026-11-15).
- Development (2026-11-15): `tests/HarmonyHarness-EventDecorations`, the truth table of what the game gets over 2430
  combinations of the settings, with the game's own date check as today and forced both ways (in the release scans);
  it fails 45 checks without the gate-bypass fix, in both seasons. The start line
  in the log names the parts that don't follow the event ("Halloween (Auto; decorations On)").
- Development (2026-11-15): the window code comes from the GK2DreasUI submodule (`lib/GK2DreasUI`, compiled in through
  its `.targets`, as Tech Tree Search's); `Plugin` fills `UiOwner`, makes the `SettingsPage` (`numberSections: false`)
  whose rows `OptionsPage` declares over the mod's own binds, runs `UiHost` each frame and lists the muffle patch. The
  embedded manifest grew from 34 to 124 entries (the window's game members). `FrameworkLink` registers one button
  setting and points the framework's Settings button at the window with a prefix on its private
  `ModsMenuWindow.OpenSettingsPage(RegisteredMod)`, found by exact signature (GK2 Donkey API's way); without the prefix
  the framework's page shows the one button.

## Development

- **Event Decorations 1.0.1: the release prep** (2026-11-19 and 20). Three things the user raised in a day and a
  half after 1.0.0 went out, each studied before it was built: a date box that kept `11-1A` (the box was a free
  text box; now the window library's text row can be given its characters, a length and a check); the dates' order
  (day-month, with a settings file of 1.0.0 turned round once, known by the `DateForm` line it lacks); and the
  page's own advice before removing the mod, which read as a bug and was one (the game saves when the keeper wakes
  up, the hour of the ghost's walk home, whose last step is not saved: `docs/seasonal-events.md`, "Save safety";
  the ghost is now put home before a save is written, and only on that walk or at its end, so that nothing a later
  game has the ghost do is cut short). What was learned on the way: the game's text field filters and limits typed
  and pasted characters only, a text set from code is taken whole (read from its `Unity.TextMeshPro.dll`: the first
  draft of the library change worked around a filter that isn't there); the options window reads its rows' settings
  again on a timer, not every frame (the first run of the new date-box test failed on that, by its own doing); and
  `string.TrimStart()` without arguments is missing on .NET Framework, where the offline harness runs. The
  translations' five lines in ten languages were swapped by one rule and a script (the language's words for
  month-day, the example dates), written through the translation writer with its font checks, and read by one
  second reader for all ten: 50 of 50 as they should be. New: `tests/fixtures/GK2EventDecorations/`, a settings
  file of 1.0.0 for the update rehearsal. The numbers are in the checklist's section 7; the mod's 49 tests in
  `docs/event-decorations-tests.md`.
- **Event Decorations 1.0.0: the release prep** (2026-11-19, the user: "let's prepare the seasonal mod for release
  ... so we get it done and out"). The texts brought in line with the mod as it is: the mod's README still gave a
  part three values and said other events get a mode by reflection (both taken out 2026-11-18), the main README
  spoke of "each event" and "one tab per event", and the mod's Unreleased was the build's history, contradicting
  itself; it is now the 1.0.0 entry with what the mod is first and the history under it, marked as such. Said in the
  READMEs and on the pages for the first time: out of season nothing changes until Halloween is set to Always (the
  default is By date), and what to do before removing the mod (the ghost's place is saved; without the mod nothing
  sends a ghost standing in the village home). No label or description of the window changed: the eleven language
  files are as committed. New: the page texts (`media/GK2_EventDecorations_Nexus.txt`, `_Workshop.txt`, the Workshop
  one 5,533 bytes, without the Framework) and the two notes (`docs/nexus/event-decorations-1.0.0-*`).
  `build-dist.sh GK2EventDecorations` 0 warnings (the DLL 291,328 bytes, its manifest 133 entries, identical with
  game 1.012.9), `release-scans.sh GK2EventDecorations` 19 of 19 green, `make-release-zip.py GK2EventDecorations`:
  `release/GK2-Event-Decorations-1.0.0.zip` 180,545 bytes (the DLL and 11 language files) and the Workshop folder
  staged (no preview picture yet); `rehearsal-test.sh GK2EventDecorations <the Saddle Up 0.17.3 zip>` passed. The
  mod's 46 tests were last run in the full bench run of 2026-11-18 23:49 (251 tests in 4 suites, 2470 passed, 0
  failed), on the window library as it is at `777d2b2`. The rehearsal the same evening, the user playing (the
  checklist's section 7 has both starts): alone on no cfg without GK2 Mod Framework, then on Always beside the
  Framework, Tech Tree Search 1.1.0 and GK2 Saddle Up 0.17.3 with a save loading while the decorations are up and
  the ghost met at night; no warning or error but one provoked by a mistyped date, the saves identical. The page
  pictures are from it (`media/event-decorations/`, seven and the header; the Workshop preview and seven gallery
  cuts in `media/workshop/GK2EventDecorations/`).
- **Tech Tree Search 1.1.0: the release prep, and a rehearsal script** (2026-11-18). The versions raised (`Plugin.cs`,
  the csproj, the READMEs, `dist/README.md`), the mod's Unreleased closed, the two notes (`docs/nexus/`), the two page
  texts (the Settings section now tells of the row and the options window, with two pictures to come from the
  rehearsal: `media/tech-tree-search/settings-row.png` and `options-window.png`; a part on the languages; the Mods-menu
  picture out of the text, its file kept). `build-dist.sh GK2TechTreeSearch` 0 warnings (the DLL 282,112 bytes, its
  manifest 150 entries, identical with game 1.012.9), `release-scans.sh GK2TechTreeSearch` 19 of 19 green,
  `make-release-zip.py GK2TechTreeSearch`: `release/GK2-Tech-Tree-Search-1.1.0.zip` 145,122 bytes (rebuilt 2026-11-19 on the library with the row fix below, the first one never uploaded; the DLL and 11
  language files) and the Workshop folder staged (its description 4,705 bytes).
  New: `tools/rehearsal.sh` (`stage <Mod> [--cfg <file>] [--no-framework] [--with <zip>]`, `restore`: the game folder
  as a player has it with the mod's release zip, section 5 of the checklist; every build and cfg of ours aside, a
  zip refused unless it holds `BepInEx/plugins/<folder>/` only, nothing restored over a folder that is there) and
  `tools/rehearsal-test.sh`, which proves it on a scratch folder (staged twice and restored, the folder as it was
  byte for byte: passed). The rehearsal (2026-11-18 23:10 to 2026-11-19 00:31, the user playing; the checklist's
  section 7 has it start by start): alone on no cfg, on a cfg shaped as 1.0.2's beside GK2 Saddle Up 0.17.3 and the
  Framework, and beside GK2 Saddle Up 0.17.2 (a button-era copy of the window library next to a rows one): no warning
  or error in any start, the saves identical. The page pictures are from its first start.
- **GK2 Event Decorations: the in-game test suite for its first release** (2026-11-18, the user's ask: "a solid test
  suite ... which covers everything in it"). The five read-only tests of 2026-11-17 became 45, in
  `tools/GK2QOLMods.Tests/EventDecorations/` (a file a group; `EdRun` what a run holds, `EdWorld` how the world is
  read, by the audit's own names and counts, not the mod's lists): the mod's start, patches and settings; the
  player's own settings as found; the player's own dates (what is a date, inclusive ends, past the new year); what
  the game is told for every combination of the settings (the offline truth table again, in the game, with the real
  head table, the game's expression function and the ghost's two balance rows); the decorations put up and taken
  down live, every area, kind, the bats, the glow and the blockers switched and read from the game's objects, the
  two moments of a load; the ghost's script told its events, and the mod's send-home fix; the options window
  (rows, greying, opened, a switch pressed, Defaults, its two lines); the ten languages as the deployed mod reads
  them, and glyphs in the game's own language; the Mods-menu link; a made-up later event through the mod's own
  code for found events. A run keeps the player's settings and puts them back, never writes the cfg file, turns
  the game's own date check both ways with a prefix of its own (so both seasons are tested on any date), and
  listens to the mod's log (a warning no test provoked fails the run). `docs/event-decorations-tests.md` maps each
  part of the mod to what checks it and lists what nothing reaches (the finding of a new event at the mod's start,
  a start that fails, a real save load, how things look). The test project names GK2 Event Decorations under an
  alias (`EDasm`): both mods carry the window code and grant their internals, so a window type without one would
  be two types. A test makes the state it starts from and asks nothing of the person running it (the user,
  2026-11-18: the ghost tests take a ghost that is out home themselves, the window tests wait for a free screen).
  **First run in the game (the user, 2026-11-18 16:03, game 1.012.9): 45 of 45 tests, 226 checks passed, 0 failed, 0
  warnings, none skipped**; the mod's send-home fix for the ghost seen working for the first time. Nothing changes
  for players.
  - The same evening, with the mod's two changes (Event Decorations, Unreleased): the made-up-event test became "an
    event a later game adds is left to the game: named, not switched" (the mod's list of a gates class's other
    events, asked of the game's class and of a made-up one; no patch, no cfg section, no tab for such an event); the
    language test also reads "On today" and Status in each of the ten languages (the event named as its tab,
    "Always" as the part's own choice, the switch by its label, no sentence left English); every test that reads the
    two lines' English pins English first. **Second run in the game (the user, 2026-11-18 16:59): 45 of 45 tests,
    233 checks passed, 0 failed, 0 warnings, none skipped.**
  - **Third run (17:56), on the build where a part has no "Always": 45 of 45 tests, 234 checks passed, 0 failed, 0
    warnings.** The whole suite takes about two seconds, because a setting acts within its frame and the tests look
    in that frame. What that can't see is the game undoing a switch a moment later, so a 46th test leaves the game
    running: an area, a kind, the bats, the glow and the blocking off for 3 s, everything on for 2 s, the decorations
    down for 2 s, looked at again each time. **Fourth run (18:54), with it: 46 of 46 tests, 238 checks passed, 0
    failed, 0 warnings, none skipped**; the 73 things switched off were the same 73 after 356 frames.
- **A row in the game's Settings window, where a button above its OK button was** (2026-11-18, not committed in the
  window library yet): Tech Tree Search's and Event Decorations' options open from a row each under the game's own
  rows, the mod's name and a box saying "Open" with the game's arrow, in one strip with every other mod's that uses
  the window library, in the order of their names; past eight rows the strip scrolls. The investigation and what was
  built: GK2 Donkey API's `docs/options-window.md`, section 15. `Directory.Build.props` has `GK2DreasUIDir` (the
  submodule by default) to build against the library's own checkout for a try in the game; the builds deployed for
  the first look were made so. Seen in the game (the user, 2026-11-18: both mods' rows in the main menu's Settings
  window, with Saddle Up's between them) and run: every suite in one run, 251 tests, 2475 checks passed, 0 failed, 0
  warnings, Tech Tree Search's 7 and Event Decorations' 46 tests among them.
- **Japanese, Chinese and Korean: the word in a mod's row of the game's Settings window was an empty box** (the user,
  2026-11-18, at the first rehearsal start of Tech Tree Search 1.1.0: "the three asian languages dont show the word
  Open"). The row was a copy of the game's Screen Size row, whose value the game keeps in its Latin font in every
  language (`staticFont` 1 on `ResolutionSwitchBtn/Back/Value`, read from the game's files; 0 on every other row's
  value), and that font has none of those letters. Fixed in the window library (a row whose value follows the
  language's font is copied, and the mark is taken off our copy); the mods get it with the library's pointer. The
  rows were never released from this repository; GK2 Saddle Up 0.17.3 has the fault.
- **The window library with its fonts and sizes put right** (2026-11-18, with the pointer's move): the options
  windows of Tech Tree Search and Event Decorations take their title and bold fonts from the game's own styles (in a
  session where the game's Settings window had not been shown yet, a title was drawn in a small stand-in font and
  the headings and buttons in a widened regular one), every text is at the size the game's pixel font is made for,
  and the bottom band holds four lines of a description. Found in GK2 Saddle Up 0.17.2, whose changelog and
  `docs/ui-library.md` (section 12) have the measurements; neither window of this repository has been released.
  The translation writer's room for a description is 600 characters (700); the longest shipped here is 377.
  - Found by the offline translation scan on the new lines, and fixed in the window library's own checkout (the
    mods get it when the library's pointer moves): a shipped text that quotes a name with straight quotes and has
    no comma (`status.off`, "Off: "Mod enabled" is unchecked", in four languages) was shown with its doubled quotes
    and the closing one when a translator had deleted the CSV's opening quote; such a row is now left out, with the
    warning. The library's scan with the fix passes over this repository's files and over GK2 Donkey API's (231 of
    231 catalogue cases, no failing edit). Until the pointer moves, `release-scans.sh` fails on that one scan here.
- **Game update 1.012.9 (Steam build 26734308), re-audited 2026-11-18** (`docs/game-update-26734308.md`): nothing
  the mods here use changed (Built Count, Global Storage, Tech Tree Search and Event Decorations identical on every
  member; Owned Count with its one changed member as since 1.012). Everything compiles and was rebuilt and deployed
  for the new build; scans 22 of 23, the one failure `check-dist` for Event Decorations' missing `dist/` DLL (never
  released). New in the game: its Mods window marks a Workshop code mod "Failed to start" when the plugin wrote an
  Error line or threw before the main menu, so an Error line at start is kept for a start that failed. Nothing
  changes for players; the pins move with the next release.
- In-game tests for the mods here (2026-11-17, the user's ask: only GK2 Saddle Up had automated tests in the game).
  `tools/GK2QOLMods.Tests` is a developer's plugin, never shipped (no zip, no dist, no release scan; a plain build
  doesn't deploy it), that adds a suite for each mod to GK2 Mod Test Bench, the shared test runner with its own
  repository and panel (F4). First suites, read-only but for one setting switched and put back:
  - GK2 Tech Tree Search, 7 tests: the mod running; every visible tech found by its whole name; a name pasted with
    the game's break marks found, and no result carrying a mark or a tag; hidden techs and locked tabs never found;
    the results best first; an empty query; "search what techs unlock" off.
  - GK2 Event Decorations, 5 tests: the mod running; the game's answer to "is it Halloween" as the settings say; the
    game's own dates asked past the mod; the decorations up or down in the world as the settings say; every area
    and kind with its setting.
  A mod that isn't installed has its tests skipped with that reason. The two mods grant the test plugin their
  internals by name (`TestAccess.cs` in each: `InternalsVisibleTo("GK2QOLMods.Tests")`), which is in their shipped
  DLLs from the next release on and does nothing without that plugin. `Directory.Build.props` names the bench's
  deployed DLL (`TestBenchDll`). The first run in the game (the user, 2026-11-17 20:32, English, a save with 202
  visible techs): all 12 tests passed (24 checks), with the bench's own 5: 34 passed, 0 failed, 0 warnings. 202 of 202
  visible techs found by their whole name, 0 of 25 hidden or locked ones found; the game told it isn't Halloween by
  its own dates, the decorations up as set (On).
  - What the run turned up: while the whole-name test ran (25 searches a frame), GK2 Donkey API's frame log said
    frames of about 550 ms, so a search costs somewhere near 22 ms, and the search box runs one a keystroke. The
    test now times the searches themselves and says the number in an INFO line; nothing is changed in the mod until
    that number is read.
  - The number (the second run, 2026-11-17 20:57): **202 searches took 4,810 ms, 23.8 ms a search** (a search by a
    whole name, unlocks searched, English, 202 visible techs). A frame at the game's 120 fps is 8.3 ms, so every
    keystroke in the search box costs about three frames. The unlocks test now also says how long a search takes
    over the names alone and with every unlock's header read (a query nothing matches), to tell which part it is.
    Nothing is changed in the mod yet.
- Translations, written (2026-11-17; GK2DonkeyAPI's `docs/ui-library.md` section 11.11). Both mods' texts in the
  game's 10 other languages, 93 lines a language (the window library's Status row 2, Tech Tree Search 16, Event
  Decorations 75), through the library's new `tools/l10n-write.py` (a translator's JSON checked, then written into
  the `Languages` folders; `--todo` lists what a language lacks) and `tools/l10n-terms.py` (the game's own words).
  What the round found and fixed:
  - The game's fonts decide what a translation may use, and they were read from the game's files
    (`tools/l10n-fonts.py`, into the folder of the game's word tables, never a repository). Japanese, Chinese and
    Korean: the fonts hold more than the game's own text uses (4,075 / 3,966 / 1,552 characters), so the ordinary
    words for a bat and a scarecrow are fine in Chinese. Every other language: the Latin fonts lack more than one
    expects. None of the four has the low opening quote (U+201E): the Polish example's quotes would have drawn a
    box and are straight ones now (the game's own Polish opens its quotes with a straight one for the same reason). The bold font (tabs, headings, buttons) and the
    tiny one (the search box's rows) have no curly quotes or en dash. The writer checks each text against the font
    that draws it; `tools/l10n.json` names the search box's three texts as the tiny font's (`"font"`), beside
    their room (`"room"`: 14, 34 and 34 characters).
  - The writer looked a text's room up under the wrong name, so a tab's, a title's and the search box's own limits
    were not enforced (the translators kept to the limits their work list gave them; all ten languages pass now
    that they are).
  - `tools/release-scans.sh` runs the library's new `tests/l10n-write-test.py` (the writer's checks on a scratch mod
    with made-up fonts, 13 cases); 19 of 20 green, the one failure the known one (no dist DLL for Event Decorations,
    which has no release yet).
- Translations, the pipeline (2026-11-16; the study is GK2DonkeyAPI's `docs/ui-library.md` section 11). The reader
  was in every mod that carries the window code already; what this repository lacked is now here:
  - `tools/l10n.json` names the mods with a settings page (Tech Tree Search, Event Decorations) and says their
    English comes from the build. `python -I lib/GK2DreasUI/tools/l10n-sync.py` writes each one's
    `src/<Mod>/Languages/en.csv` (the window library's `tools/EnglishDump` builds the mod's page from its DLL, no
    game start) and the window's own 21 words into its `Languages/<id>.csv`, as the library has them; `--check`
    fails when either would change. A window word is reworded in the library, never here.
  - `DeployToGame.targets` deploys a mod into a folder of its own, `BepInEx\plugins\<Mod>\` (the zips' layout), with
    its `Languages\` beside it, and removes the loose copy of the old layout. Loose in `plugins\`, every mod would
    read one shared `Languages` folder (measured: a warning for the other mod's keys, and the two mods' files have
    the same names). A mod moves at its next build; the three without a page are loose until then.
  - `tools/make-release-zip.py` puts `Languages/*.csv` into the zip and the Workshop folder, refuses uncommitted
    ones, and has `--dry-run` (every check, then what would be written; nothing written).
  - `tools/release-scans.sh` runs the sync check and the library's `tests/TranslationScan` (the translator mistake
    catalogue and every shipped file read as the game reads it) after the dist check.
- The shared dependency check (`src/Shared`, `tools/DepManifest`, byte-identical with GK2DonkeyAPI's) knows a third
  scope since game 1.011.1, the A* pathfinding, and reads `module-mvid` lines for scopes other than the two named
  ones (2026-11-03). These mods use none of it: their manifests are unchanged. `tests/GameDiff` compares every game
  assembly whose bytes changed; the Owned Count and Tech Tree Search CecilScans resolve pathfinding references too.
- No LINQ in any mod here from now on: `Directory.Build.targets` adds the banned-API analyzer to every netstandard2.1
  project (`BannedSymbols.txt`: `System.Linq.Enumerable`, `Queryable`, `ParallelEnumerable`), error RS0030 at the
  line; `tests/NoLinqScan` checks every built DLL and runs with the release scans. The .NET test tools may use it.
- `tools/game-bundles.py` (2026-11-11): read-only UnityPy reader for the game's addressable bundles and loose data
  files (container index, word search, visual-script graphs, scene content parts and configs, script classes,
  GameBalance text, and `tree`: a prefab's GameObject hierarchy with component kinds and name groups, 2026-11-13).
  Written for the seasonal-events investigation, `docs/seasonal-events.md`, behind GK2 Event Decorations.
