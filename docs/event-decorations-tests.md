# GK2 Event Decorations: what is tested, and where

Written 2026-11-18, when the in-game suite was built for the mod's first release (the user: "a solid test suite ...
which covers everything in it"). This page is the map from each part of the mod to what checks it, and the list of
what nothing checks, with the reason for each. Keep it current when the mod or its tests change.

**State: the suite passed whole on 1.0.1 (2026-11-20 10:09, game 1.012.9): 49 tests, 262 checks, 0 failed, 0
warnings ("Runs", at the end). Before that, on 1.0.0:** the suite passed whole (2026-11-18 18:54): 46 tests, 238 checks, 0
failed, 0 warnings, none skipped. That is the fourth run of the day; the mod changed twice between them (no
auto-detected events, "On today" and Status in the game's language; then a part of Halloween without Always) and a
test over time was added, and every run on every one of those builds passed whole.** The runs are at the end of this
page.

## The checks there are

| Check | Where | Runs |
|---|---|---|
| The in-game suite, 64 tests (5 of them the store pages' picture makers) | `tools/GK2QOLMods.Tests/EventDecorations/` | In the game, from GK2 Mod Test Bench's panel (F4): Run on the row "GK2 Event Decorations" |
| The truth table, 720 combinations of the settings in three seasons (2430 while a part had three choices) | `tests/HarmonyHarness-EventDecorations` | Offline (`tools/release-scans.sh`), .NET Framework, the built DLL's real patches on the game's real methods |
| The mod's game code: one event gate, the members it patches | `tests/CecilScan-EventDecorations`, the dependency manifest (`tools/DepManifest verify`) | Offline, `release-scans.sh` |
| No framework type outside `FrameworkLink`, every patch class listed | `tests/FrameworkScan` | Offline, `release-scans.sh` |
| No LINQ | `tests/NoLinqScan`, the build | Offline |
| The translation files, line by line | the window library's `tests/TranslationScan`, `l10n-sync.py --check` | Offline, `release-scans.sh` |

The in-game suite repeats the truth table on purpose: the offline one runs under another runtime than the game's
(the game's Mono may compile a tiny method into its caller, which is how a patch gets lost), and it can't reach the
game's head table, its expression function or the ghost's two balance rows.

## Running the suite

- The game closed: `dotnet build tools/GK2QOLMods.Tests -c Release -p:Deploy=true` (after the mods' own Release build
  and with GK2 Mod Test Bench deployed).
- In a loaded save: **F4, Run on "GK2 Event Decorations"**. A few minutes (the layout test in 11 languages and the
  pictures take the most; the pictures move the camera over the town). The decorations go up and down several
  times and the options window opens and closes by itself. Nothing has to be arranged first: every test makes the
  state it starts from (the settings, the season, the ghost at home, no window of ours open) and the run puts back
  what it found; the bench itself waits until the keeper walks freely.
- Read it in `BepInEx\GK2ModTestBench-runs\<date>-<time>.log` (or the `[test]` lines of `BepInEx\LogOutput.log`).
- One test, one group or the whole suite: every changing test starts from the same settings (`EdRun.Arrange`), and
  the two closing checks run in every run.

What a run holds and gives back, also when it is ended from outside (the suite's holds):

- **The player's settings**: every entry's value kept and put back; the cfg file is not written during the run.
- **The game's own dates**: a prefix of the tests' own on `TemporaryEventDates.IsMonthDayInInclusiveRange`, so both
  "the game says Halloween" and "it says not" are tested on any date. The first tests say whether it took.
- **The game's own events switch** (`GameSettings.temporaryEventsEnabled`, its Settings row "Event Decorations"): kept,
  on during the run, turned by a test as the game's row turns it (the value, then `NotifyEventStateChanged`; never
  saved), and put back first when the settings are given back, so the world is matched with the player's own switch.
- **The game's settings file** (2026-12-19): a prefix on `SaveSystem.SaveGameSettings` for the run, which skips and counts
  a save only while a test holds the file (the options window's button saves it as the game's row does; let go
  between tests). Skipping is cleaner than saving the player's value back through the same call: that would write the
  whole settings object as the run has it (the switch the run holds on, a language switched for a font), and only if
  the run lives to its end.
- **The mod's log**: a warning during the run is either one a test provoked on purpose (a date that isn't one,
  decorations changed behind the mod's back) or a failure of the last-but-one check.
- **The language of the mod's windows**, and **the options window closed**.
- **The game's language** (the layout test and the window's pictures switch it, unsaved, for each language's fonts) and
  **the game's camera** (the pictures move the world camera with its brain off and hide the HUD; with it the world
  held still for the comparison shots, `Time.timeScale` and the lights' flicker, and Santa's flyover put back).

Nothing is saved by the tests. Two things a run can leave until the game redraws them: a zombie picture drawn in a
frame where a test had the Halloween head on (the head swap is display only), and the ghost's own `current_point`
variable (as after any of its walks).

## The map: each part of the mod

`T` a test of the in-game suite (its group), `H` the offline truth table, `S` an offline scan, `hand` only seen by
playing, `none` not checked by anything.

### `Plugin.cs`

| Part | Checked by |
|---|---|
| The settings bound (every key, its default) | T The mod: "every setting is in the cfg ..." (its own list of all 30; a setting without a line there fails it) |
| The dependency check passing, the patches applied, the start line in the log | T The mod: "running", "every game method ... carries its patch", "nothing ... at warning level or above in this session's log"; S the manifest |
| `StatusShown` (the status as a word of the mod's, in the game's language) | T The options window: "On today and Status"; T Languages. The five sentences of a start that failed are read as words (each language has its line, the number kept) but never shown by a real failed start: **none in the game** |
| The window's frame step (`UiHost.LateUpdate`) | T through every window test |
| A start that fails: a game member gone or changed (`StopOnChangedGameCode`), patching throwing | **none in the game** (it would need a changed game); the shared check's own rules are `docs/dependency-check.md`'s |
| `OnDestroy`, `OnApplicationQuit` | **none** (BepInEx never destroys a plugin; quitting ends the run) |

### `Events.cs`

| Part | Checked by |
|---|---|
| `IsOn`, the player's dates: what is a date, both needed, inclusive ends, past the new year | T The player's own dates (4 tests); H |
| `UsesGameDates`, `CustomWindow`, `DatesDontCount` | T The player's own dates; T What the game is told (the table's "On today"); H |
| `GameDates` and `Bypass` (the game's own answer past the mod) | T As the player has it; T the table (closed again after every call); H |
| The game's own events switch first (`GameSwitchOn`, `InSeason`, `GameSeason`; 2026-12-19: off, nothing of any event, whatever the settings say) | T The decorations in the world: "the game's own events switch ... off: nothing of any event shows" (Christmas on By date with the game's dates, Always and own dates around today, Halloween on Always: switched off, both events' decorations down, head 1050 as itself, the snow's gate no, "On today" and Status say why, the dated gate still the mod's; on again, all back; the mod off and the switch off, nothing); T The options window: "On today and Status" (the switch off, the mod on and off); H (every combination with the switch on and off, the dated gate without the switch) |
| `SwitchGameOn` (the options window's button: the game's row's value and apply) | T The options window: "the game's events switch off: a notice line and a button ..." (pressed in the window: the switch on, one save of the game's settings file, held, the game told once, the decorations back, one log line); S CecilScan (the field, the apply saving and notifying, the game's own row doing the same); in the main menu: T the same test presses it with the library's rules as there (`OptionsWindow.TestOutsideGame`), the call itself read safe there in game 1.014.3 (the game's own main-menu Settings row makes it); a real press in the main menu **hand** |
| `OtherGates`: the events a class of gates has besides Halloween (asked of the game's class at start, for one line in the log) | T Other mods and later games: asked of the game's class (none today, and the start said nothing) and of a **made-up** class with two gates and seven things that only look like gates; and that naming is all the mod does: no patch on such a gate, no cfg section, no tab, no word in "On today" |
| The line in the log for an event the mod doesn't know (`Plugin.SayOtherEvents`) | **none in the game** while the game has no other event (the test reads the session's log and expects no such line); S CecilScan names a new event at a game update |

### `Halloween.cs`

| Part | Checked by |
|---|---|
| `PieceOn`, `EventOff`, `DecorationsOn`, `ScriptsOn`, `Untouched` | T the table (720 combinations where the season can be forced, 240 otherwise); T "no part's setting reaches another"; H |
| `DecorationsCanShow` | T The options window: "which rows are greyed when" |
| `Overrides` | T The options window: "On today and Status" (the start line's wording for one setting) |
| The two gate patches | T the table (called as the game calls them), T The ghost (its script and its two balance rows) |
| The `ShouldLoad` patch | T the table (the game's own condition asset), T The decorations: "at a load the game asks the mod" (through the game's own loader) |
| The `Resolve` patch | T the table and "the zombie head is swapped by the game's own table" (every row of the real table, `ResolveDropIconId`, `IsReplaced`) |
| The head table unreadable (`tableMissing`) | H only (outside the game the table can't be read, which is that path) |
| The `AddMissingConditionalContent` patch being on the method | T The mod: "carries its patch". What it calls: T "at a load ..." (`AfterGameAdded` called after the game's own step). **The patch firing in a real load: hand** (every load of a save does it; the first test of "As the player has it" reads its result) |

### `Decorations.cs`

| Part | Checked by |
|---|---|
| `Sync`: up and down at once by any setting that decides it | T The decorations: "put up and taken down at once", "what decides whether they are up", "up and down many times over" |
| `Apply`: areas, kinds, the bats, glow, blockers, the mod off | T The decorations: "each area's switch", "each kind's switch", "an area and a kind together", "the glow switch", "block the way", "with the mod switched off", "with every switch on the mod leaves them as the game made them" |
| `Apply`'s line in the log | T each switch test compares it with its own count |
| The game's layout the switches are written for (12 groups, 140 items, 44 glows, 104 blockers, 3 other colliders) | T "the game's decorations are laid out as the switches expect" (the audit's numbers; a game that changes them fails it) |
| `AfterGameAdded` | T "at a load the game asks the mod, and the areas are switched before the world is built" |
| `OnGameStarted` and the mismatch warning | T "after a load, decorations that don't match the settings are said and put right" (both directions, and nothing said when they match) |
| Nothing of the decorations in the save | T "put up and taken down ..." and "many times over" (the scene's saved lists counted before and after) |
| "could not be taken down", "could not be put up", a game with another layout (`root == null`), the two catch blocks | **none**: each needs the game to refuse or to be another version |
| Villagers' paths after a switch ("they follow at the next load") | **hand**, and cosmetic |
| How Christmas's decorations look, area by area, Santa's shadow, a Santa hat | T Pictures (2026-12-19): the world camera stepped over each area's group (its brain off, the rotation and lens kept, whole pixels of what it renders into), the views overlapping by 4 pixels a side and only their inside stitched (the screen's outermost line is drawn dark) into `BepInEx\GK2-ed-pictures\<time>\christmas-NN-<Area>.png`, at most 24 million pixels (Village whole at 1440p); checked: the 11 groups and Santa's shadow up, 112 items (another count is a warning), every area drawn, its whole box pictured, not blank, no seam line darker than the lines around it by more than 12 of 255, and, at the view holding most of the group, the group switched off changing more pixels inside its renderers' screen rects than twice the same view shot twice, the three shots taken with the world held still (`EdCamera.Freeze`: `Time.timeScale` 0, the lights' flicker and the clouds' wind scroll, which run on real time, held, NGSS's temporal shadow jitter cleared; the residual noise said per area, with the whole view's counts beside the mask's). Santa's shadow, its own test: its trigger's settings read from its `AnimationColliderTriggerComponent` (5% on entering the box, a 50-60 s wait after a flyover, trigger "fire" on Pivot's Animator; nothing on leaving), its picture (Pivot/GFX) off at rest, then the flyover fired here, pictured while it crosses (`christmas-santa-NN.png`, the camera following its bounds) and put back (trigger cleared, animator rebound, transforms and sprites as they were, the bells stopped; also by the camera's hold). A townsperson with head 124 or 660 in the Santa hat (127, 662: the lookup and the head's sprite), searched where the camera looks: the keeper's spot, then every view of each outdoor area, a second at each; skipped only when none was found (the heads seen per area said). The look itself **hand** (the pictures) |
| The store pages' Christmas pictures (not a check of the mod: picture makers) | T Page pictures (2026-12-19, `EdPagePictures`): the village square at dusk (one view on the Village group's `common_xmas_tree*` nearest its middle; dusk picked by a sweep 16:48-20:10, the time whose mean luminance is nearest 0.21, the sweep kept in `dusk-sweep\`), the tavern's front at dusk from one spot twice (the tavern door's GD point outside the tavern, `tp_point_tp_RT_tavern_enter`/`_exit`; framed on it and both events' items within 5 units; with Halloween's decorations forced, then Christmas only), the tavern inside (InteriorTavern, the indoor lighting), a worker zombie with head 1050 or 1051 in its Santa hat at noon (searched at the keeper's spot and the PlayerZone group's views; skipped with the heads seen when none), the options window's Christmas tab and its General tab with the game's events switch off (the notice line; the game's settings file held, no save asked). Written to `BepInEx\GK2-page-pictures\<time>\` with `pictures.tsv`; checked: each picture written and not blank, and the time of day and lighting put back (`EdTime`: the shown time, the save's time, the clock's pause and the lighting preset as found; also the suite's hold); the settings, camera, HUD, the game's switch and the window as the other picture tests. `tools/page-pictures.py` makes the media files (`media/README.md`). The look **hand** |

### `GhostHome.cs`

| Part | Checked by |
|---|---|
| A ghost standing in the village with Halloween off is sent home; left alone while its Halloween is on, with `SendGhostHome` false, with the mod off, and when it is at home | T The ghost: "a ghost left standing in the village ..." (the ghost is taken out by its own script's evening start, its walk stopped) |
| The ghost's script itself hearing the mod | T The ghost: "told to start its evening ..." |
| The check coming round by itself every ten seconds | **none** (the test calls the game-started entry, which runs the same check at once) |
| Two steps that didn't take it home (the warning), a save without a ghost or its home point, a second save loaded in one session | **none**: the first needs a changed ghost script, the others another save |
| The state the fix is for, made the real way: a save during the ghost's morning walk home, loaded with Halloween off | **hand** (never seen; the test makes the same state without a save) |

### `OptionsPage.cs`

| Part | Checked by |
|---|---|
| The rows, their order, tabs, choices, descriptions; a row for every setting | T The options window: "the page"; T The mod: "every setting ... has a row" |
| The greying rules | T "which rows are greyed when" (five settings of mode, part and mod switch, against the test's own rule) |
| The line at the top of every tab while the game's events switch is off, with its button (`GameSwitchRow`) | T "the game's events switch off: a notice line and a button ...": no tab has it with the switch on; switched off under the open window, the tab shows it within the window's own refresh; every tab then has it first, once, in the mod's words; drawn as the library's notice (`EdWindowTests.Notice`: the band behind the row in its colour, as tall as the row, round the label and the button, the label warm); as outside a game the button usable, not greyed, not "Only in a game", and the same row without its opt-in greyed (the control); pressed, it goes from every tab; T "the page" lists it at the top of each tab; T Languages: the layout test measures it in every language with the switch off (4, 30 and 30 rows), its notice band checked in every language and tab; H its visibility in every combination |
| `Today` | T the table (what it names), T "On today and Status" (its exact words in eight settings, and that it names the decorations exactly when they are up) |
| The window opened, drawn, a switch pressed, Defaults, closed | T "the window opens ...", "a switch pressed ...", "Defaults ..." |
| A tab for an event the mod doesn't know | there is none, by design (2026-11-18); T Other mods and later games checks the window has the two tabs only |
| Typing a date into the text rows | **hand** (a test can't type; the library writes a text row when the typing ends, so a half-typed date is never read) |

### `FrameworkLink.cs`

| Part | Checked by |
|---|---|
| With GK2 Mod Framework: registered, its Settings button pointed at the mod's window | T Other mods: "with GK2 Mod Framework ..." (the mod's prefix is on the framework's method; no warning about it) |
| The button pressed in the Mods menu really opening the window; the framework's "compatible" mark | **hand** |
| Without the framework (how every Workshop player has it) | the test is skipped with that reason. **One full run with `GK2.Framework.dll` set aside is owed**, to see the mod start and every other test pass without it |
| A framework version that changed its API (the two warnings) | **none** |

### The words (`Languages/`)

| Part | Checked by |
|---|---|
| Each shipped file found beside the DLL and read without a complaint, a current line for every word | T Languages: "every shipped language ..." (in the game, from the deployed folder); S TranslationScan, l10n-sync |
| A text for every row in every language, the sentences that take a value still taking it | T Languages: "in every language each row has its text ..." |
| Every character having a glyph | T Languages: "in every language of the game, in its own font ..." (2026-12-19): the game's language switched to each of its 11 as its Settings window does (unsaved), the window opened in it, every text of all three tabs (Christmas's too), every description, every choice's word, the Defaults question and the two lines' longest values asked of the font each is drawn in; T Languages: "in the game's own language ..." the same for the language the game is in |
| Every text fitting its box in every language | T Languages: "in every language of the game, in its own font ..." (`EdLayoutTests`, the window library's `dev/TextRoom.cs`): per language and tab, each text's room (a one-line text at its smallest size, a wrapped one its height), where it is drawn against its box, the descriptions at 75%, every choice's word on its dropdown's face and in its open list at 80%, "On today" and Status in their longest cases, each shown in its own row (the row's value read from the case for the while, put back after and by the window's hold): the drawn value inside its box (220 wide, the row as tall as the value needs since the library's change of 2026-12-19), the box inside its row, every row of the tab under the one before, and the row's own height back after; a start that went wrong (the long Status sentences) is a check like the rest since that change (a warning before). Every measure in `BepInEx\GK2-ed-text-room.tsv` |
| "On today" and Status in the game's language, and the line about the game's events switch (the mod's own 23 words, `EdWords`) | T Languages: "in every language each row has its text ...": per language the two lines as they read, the event named as its tab, "Always" as the part's own choice, the switch by its label, no sentence left English, a number still in its place; T the table and "On today and Status" read them in English (pinned by `EdRun.Arrange`); S TranslationScan, l10n-sync |
| How it reads and looks | **hand** |
| How the Christmas tab looks in English, German and Japanese | T Pictures: "the options window's Christmas tab ..." writes the pictures (`BepInEx\GK2-ed-pictures\<time>\window-christmas-<id>[-end].png`), checked for their size and not blank; the look itself **hand** (the pictures) |

## What only playing shows

1. A real load of a save with decorations up and with them down (the patch at the load; villagers walking round them).
2. How the decorations, the glow off and the walk-through look and feel.
3. The zombie head on a zombie, and its lying picture.
4. The ghost at night with Halloween on, and its morning walk; a save made during that walk, loaded with Halloween off.
5. The Mods menu's Settings button (with the framework), and one full run of the suite without the framework.
6. A date typed into the window.
7. The game's own Mods window line for the mod (as a Workshop item).
8. Another language set in the game: the window's look (since 2026-12-19 the layout test opens the window in every language's font, and the pictures show the Christmas tab in three).
9. The line about the game's events switch in the options window opened from the main menu: how the notice looks, its button pressed there (the setting on; whether the game's Settings row then shows On: the game sets that switch up in its window's Init, not at each Open, so it may show the old value until the next start, as after a press in a game; a save loaded with the decorations up; the log clean), and the game's own Settings row turned off and on while the options window is open.

## Runs

**2026-11-18 16:03, the user, game 1.012.9 (Steam 26734308), English, GK2 Mod Framework 0.1.25 installed, the keeper
in RuinedTemple, the player's settings: Halloween by date, the decorations on Always (up), the rest default.** Run on
the suite's row: **45 of 45 tests, 226 passed, 0 failed, 0 warnings, 0 skipped**, in under a minute (the bench's
panel: 5.2 microseconds a frame). Read from `BepInEx\GK2ModTestBench-runs\20261118-160302.log` (a copy, with the
session's log, in `C:\ClaudeCodeTemp\GK2-event-decorations-tests-2026-11-18`).

- The game's own date check could be turned both ways, so every rule ran in season and out of it.
- The table: 2430 combinations, each answer as the rules say: the gate (with and without a date), the decorations'
  condition at a load, the zombie head (the game's table has one swap, 1051 shown as 1060), the lying zombie's
  picture, the ghost's two balance rows, "On today"; the way past the mod's patches closed after each of 7290 calls.
- The world: as the game makes them, 12 groups, 140 items, 44 glows, 104 blocking colliders and 3 others, nothing
  switched off by the game itself; the mod with every switch on leaves them so. Every area, every kind, the bats,
  the glow and the blockers switched and back. Putting them up cost 20 to 25 ms (one frame, with the game paused
  when it is done from the options window), taking them down 0.1 ms, an area's switch 0.36 ms.
- The ghost: told to start its evening with the mod saying Halloween, it went out (284 units from its home point)
  and walked; its next step without took it home. Left standing in the village with Halloween off, the mod sent
  it home, once, and not while its Halloween was on, with `SendGhostHome` false or with the mod off. **The first
  time the send-home fix was seen working.**
- The window: both tabs drawn inside their column (General 110 of 445 px, Halloween 1006 of 445: it scrolls), a
  switch pressed in it changing the world under it, Defaults after asking.
- The languages: 10 files found, 97 of 97 lines current in each, none unreadable; every character of the English
  window has a glyph.
- The mod's log during the run: 16 warnings, all 16 the ones the tests provoked (14 for dates that aren't dates, 2
  for decorations changed behind the mod's back); none before the run in the session. Player.log: no exception.
- At the end: every setting as the player had it, the cfg file not written, the decorations up as found, the ghost
  at home, no window open.

Not in this run: the suite without GK2 Mod Framework (owed), and another language set in the game.

**After the second run, the same day, a third change (the user's pick after reading "Halloween: decorations (set to
Always)" beside "Halloween: By date" as a bug): a part of Halloween is "With Halloween" or "Never", with no Always
of its own.** In the tests: where every changing test starts is now Halloween on Always with all three parts on
Never (nothing shows), and a test switches on the part it is about; the table has 720 combinations (two choices a
part) and no "(set to Always)"; the leak test asks each part on Never while the other two show, with Halloween on
Always and by date in season; the offline truth table follows. Still 45 tests. **That build is deployed and has not
run in the game yet.**

**After the first run, 2026-11-18 (the user's two decisions): the mod and the tests changed.** The mod no longer finds events by itself, and "On today" and Status are in the game's language (18 words
of the mod's own, ten languages). In the tests: "an event a later game adds (a made-up one) is answered by its own
mode and dates" became "an event a later game adds is left to the game: named, not switched"; the language test
"in every language each row has its text ..." now also reads the two lines in each language; every test that reads
the lines' English pins English first (`EdRun.Arrange`), the glyph test goes back to the game's own language. Still
45 tests. Offline: the truth table passes with the changed mod; the translation scan passes with a fix to the window
library's reader (below), which the mods get when the library's pointer moves.

A finding of that work, in the window library: the scan's "a text's opening quote deleted" failed on five of the new
lines (German, Polish, Turkish, Brazilian Portuguese: `status.off`, German `today.set_to`). They are the first
shipped texts that quote a name with straight quotes and have no comma: with the CSV's opening quote deleted by a
translator, the reader took the rest as a plain text and would have shown it with its doubled quotes and the
closing one. Fixed in the library's own checkout (`TranslationFiles.ParseCsv`: a doubled quote in a text that isn't
in quotes marks the row's quoting broken, and the row is left out with the warning). The library's scan with the
fix, over this repository: 231 of 231 catalogue cases, 14,513 edited rows, 0 failing; over GK2 Donkey API's: 231 of
231, 43,475 edited rows, 0 failing.

**2026-11-18 16:59, the user, the changed build (the same game, save and settings as the first run).** Run on the
suite's row: **45 of 45 tests, 233 passed, 0 failed, 0 warnings, 0 skipped.** Read from
`BepInEx\GK2ModTestBench-runs\20261118-165945.log` (a copy beside the first run's).

- Everything of the first run again, with the same numbers (the table 2430 of 2430 on every answer; the world 12,
  140, 44, 104 and 3; a put-up 20 to 26 ms; the ghost out, walking, home, and sent home once; 16 warnings, all 16
  provoked).
- An event a later game adds: the game has none besides Halloween and the mod's start said nothing of one; asked of
  the made-up class, the mod named its two events (BenchDated, BenchTest), each once, and none of the seven things
  that only look like a gate; no patch on such a gate; the cfg's sections General, Halloween, Safety, the window's
  tabs General, Halloween.
- The two lines in the ten languages, each read from the deployed file (115 lines each), e.g. German "Halloween:
  Dekorationen (auf "Immer" gestellt)" and "Aus: "Mod aktiviert" ist nicht angehakt"; French "Halloween :
  décorations (réglage : Toujours)"; Japanese "ハロウィン：装飾（「常に」に設定）"; no sentence left English in any.
- The mod's log outside the provoked warnings: clean. Player.log has one exception in that session, the game's own:
  `InvalidKeyException ... No Location found for Key=45a023dc...` in the main menu, long before the run; the key
  is named in the game's own `UICodeModsWindow` (its Mods window asks for an asset this build doesn't have).

**2026-11-18 17:56, the user, the build of the third change (a part has no Always).** Run on the suite's row: **45 of
45 tests, 234 passed, 0 failed, 0 warnings, 0 skipped**, in 267 frames at 120 fps (a little over two seconds). Read
from `BepInEx\GK2ModTestBench-runs\20261118-175659.log`. In those frames the mod put the decorations up 38 times and
took them down 39 times, said what shows 82 times, answered the table's 720 combinations on eight questions each,
opened its options window 4 times and read its ten languages twice; its log held 16 warnings, the 16 provoked.

The user's question after it: the whole suite lasts two seconds, are we testing everything? It is that short because
nothing in the mod waits: a setting acts within its frame, and the tests look in that frame or two frames on. What
such a run can't see is something of the game's undoing a switch a moment later. Added for that (2026-11-18): "what
was switched stays so while the game runs on (seven seconds)", which switches an area, a kind, the bats, the glow and
the blocking off, leaves the game running for 3 s and looks again, then everything on for 2 s, then taken down for
2 s. 46 tests with it.

**2026-11-18 18:54, the user, the same build of the mod with the test over time.** Run on the suite's row: **46 of 46
tests, 238 passed, 0 failed, 0 warnings, 0 skipped.** Read from `BepInEx\GK2ModTestBench-runs\20261118-185407.log`.
The new test's four checks: 73 things switched off (the village, the pumpkins, the bats, the glow, the blocking) were
exactly the same 73 after 3 s of the game running (356 frames), the same set of decorations standing, the bats' 3
zones still working; everything on again and nothing off after 2 s (239 frames); taken down and still down after 2 s
(240 frames), nothing of them in the world, no warning of the mod's meanwhile. So nothing of the game's undoes a
switch within seconds.

**2026-11-18 20:32, the user, the same mod built on the window library with its fonts and sizes put right (the pointer
at `eb42f77`).** Run on the suite's row: **46 of 46 tests, 238 passed, 0 failed, 0 warnings, 0 skipped**
(`20261118-203222.log`); the mod's log held 16 warnings, the 16 provoked. Tech Tree Search's row a minute before: 7
tests, 15 passed, 0 failed (`20261118-203148.log`). The user opened the options window by hand after it.

**2026-11-19, the release rehearsal of 1.0.0, the user playing the release zip** (two starts; the checklist's
section 7 has them). Of "What only playing shows", seen by hand:

- 1, in part: a real load with the decorations up (start 2: the game's own "Added conditional scene content" at the
  load, 140 of 140 items). A load with them down is every load out of season on By date (start 1).
- 2, in part: the decorations up and down at once, the pumpkins off, the glow off (start 1). The walk-through was
  not switched: no line of the run has fewer than 104 blocking colliders.
- 4, in part: the ghost out at night on Always, met in the village (start 2, the page's picture).
- 5, in part: the Framework's Settings button opened the options window (start 2).
- 6: a date typed into the window, a mistyped one too (start 1: "11-1A" gave the mod's warning and the game's
  dates, then 11-01 to 11-20 put the decorations up).
- 8, in part: the window in Japanese, every text drawn (start 1); beside GK2 Saddle Up 0.17.3 the mod's row shows
  its word in Japanese (start 2).

Still open: the suite without GK2 Mod Framework (the mod itself ran without it in start 1) and the glyph test with
another language set in the game; the walk-through by hand; the zombie head on a zombie (not seen: whether a zombie
of the user's has head 1051 was not checked); the ghost's morning walk and a save made during it, loaded with
Halloween off; the game's own Mods window line for the mod as a Workshop item (at the upload).

**2026-11-19 and 20, version 1.0.1** (dates as day-month with 1.0.0's turned round, the date boxes' check, the ghost
put home before a save). Three tests new, 49 in all:

- "a settings file of 1.0.0 keeps its days" (`EdDateTests.Upgrade`): the mod's own start steps for the dates on
  scratch settings files, nine files as 1.0.0 wrote them, each started three times, a first start and a later file;
  and, read only, that the player's own file has the `DateForm` line.
- "the date boxes take digits and the dash, and refuse what is no day of the year" (`EdWindowTests.DateBoxes`): the
  open window's own two boxes: the filter key by key, twelve texts at the end of typing, a stored `11-1A` shown
  whole and left alone. A test can't press keys: it calls the boxes' own handlers. A text the box is given from code
  is not filtered (read from the game's text field), so real typing and pasting are a hand check.
- "before a save is written, a ghost on its walk home or standing at that walk's end is put home; on its night walk
  or anywhere else it is left" (`EdGhostTests.BeforeSave`): the ghost told its own events, the mod's handler of the
  game's "a save is about to be written" called, that the mod is among those the game tells. No test writes a save.

Every date in the other tests was turned round, with dates valid one way only (`24-10` taken, `10-24` and `11-30`
refused); the offline truth table has the same nine files and ten typed texts (9,205 checks, in the release scans).

Runs: 2026-11-19 22:22, every suite on the window library's own checkout before its push (253 tests in 4 suites):
2,488 passed, 1 failed. The one was the new date-box test's own mistake: it put a value into the settings and read
the box two frames later, and the window reads its rows' settings again on a timer of its own, not every frame; the
test asks for that now (`OptionsWindow.TestRefresh`). GK2 Donkey API's 190 tests and Tech Tree Search's 7 passed on
the changed library. 22:38, this suite alone on the committed library (`ef1762d`): 48 of 48 tests, 251 passed, 0
failed. **2026-11-20 10:09, with the ghost's fix and its test: 49 of 49 tests, 262 passed, 0 failed, 0 warnings**
(`20261120-100936.log`): the ghost left on a night leg 281 from home, put home from its walk home and from the
village's edge, left 3 from the edge, still at home three seconds on.

By hand, the user (2026-11-19): dates typed into the boxes of the dev build (`1-11` stored as `01-11`, `30-11`), the
decorations up by them. Still open by hand: a real save with the fix listening (the keeper sleeping until morning)
and a load of a save written during the ghost's walk home; the mod's start on a real settings file of 1.0.0 (the
release rehearsal).

**2026-12-19, four tests new, written and built, not yet run.** "In every language of the game, in its
own font, every text of the window fits its box ..." (`EdLayoutTests`, measuring with the window library's
`dev/TextRoom.cs`, the measurer GK2 Donkey API wrote for its own windows, now the library's) closes the glyph test with
another language set in the game, still open since 2026-11-19: the test sets the game to each language itself. The
group "Pictures" (`EdPictureTests`): Christmas's decorations area by area and Santa's shadow, a Santa hat, the Christmas
tab in three languages. The suite holds the game's language and the game's camera for them. Likely at the first run:
"On today" too long for its value box already in English (a value of two lines in a box one row high): a finding.

**2026-12-19 01:16, the first run of the four** (the pictures in `BepInEx\GK2-ed-pictures\20261219-011604\`): the
layout test failed "On today" (both events on Always, both by date, out of season, the mod off: a value of two lines
in a box one row high, running into the row under it) and warned on Status after a start that went wrong, for the same
reason; the rest passed. The pictures: "Santa's shadow has an enabled renderer" failed, by design (its picture,
Pivot/GFX, is off until a flyover); "each area's group switched off changes its picture" failed outdoors (two shots of
the same view differed nearly as much as on against off: Village 378,436 against 445,135 pixels; the water, the
clouds, the lights and the townsfolk move; the interiors separated clearly, the Tavern 2,499 against 83,804); Village
capped at 2x2 of the 2x3 views it needs; dark lines at the stitched pictures' seams (the screen's outermost pixel line
is drawn dark on every side: measured in the pictures, one pixel, about 15-25 of 255 against about 45 beside it); and
no townsperson with head 124 or 660 at the keeper (inside the house; heads seen: 9001).

**Changed after it (2026-12-19, built, not yet run).** The window library's info rows grow to their value (the user's
decision: "the library: an info row grows to its value"), and the layout test shows each case in the row itself, so
Status after a failed start is a check now. The pictures: the views overlap by 4 pixels a side, a seam check; Village
whole (24 million pixels at most); the comparison at the view holding most of the group, the world held still for its
three shots and counted inside the group's renderers' screen rects (what the game's code moves on real time, read in
the decompiled 1.014.3: the cloud shadows' wind scroll, `CloudsController`, and the lights' flicker, `LightFlicker`;
the rest on scaled time); Santa's flyover its own test (its trigger read: in the game's code the 50-60 s is a wait
after a flyover, not before one); the Santa hat searched at every outdoor area's views. To read at the next run: the
residual noise per area with the world held (an INFO line), the probe line's camera effects (NGSS's temporal jitter,
post-processing's grain and antialiasing: what time can't hold), the seams' largest drop per picture, the flyover's
state length and how long its picture showed, and the heads seen per area.

**2026-12-19, the final code of 1.1.1** (before the version was raised; the game's events switch first, its notice line
and button; the window library at `ab8ace7`): **326 passed, 0 failed, 0 warnings, 1 skipped** (the Santa-hat
townsperson: none loaded). The mod's two warning lines in that session's log come from "after a load, decorations
that don't match are put right", provoked by design. Not run again on the 1.1.1 build (the version alone changed).
Still by hand: item 9 of the list above (the button in the main menu), in the release rehearsal.

**2026-12-19, the group "Page pictures" (five scenarios) written and built, not yet run.** The store pages' Christmas
pictures (`EdPagePictures`, above) and `tools/page-pictures.py`, tried on a made-up run folder cut from the pictures of
20261219-162217. To read at the first run: the dusk sweep's luminance per time and the time taken, the tavern door's
two points (which is outside), the items framed at the tavern's front, the trees of the Village group, the heads seen
at the keeper's grounds, and the time put back (its check). What it can't put back: the game's clock stands still
from a scenario's first shot to its end (those seconds are not added to the day, as under the game's own pause), and the town's
ambient sounds cross-fade to the shown time and back. While a time is shown, what reads the engine's time sees it (the
scripts' Get Time Of Day and Is Time In Between, fishing's day and night fish, a weather change's god rays); nothing of
that is saved. Had the clock run under a shown time (the game unpauses it only to sleep, rest or load), the save's
time is set back and the put-back check fails.
