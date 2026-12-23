# Event Decorations: next page update

Noted 2026-12-21, to do after the game update check. Nothing built yet.

## "Both at once" as a feature

The plain game can never show Halloween and Christmas together: its Halloween ends on 7 November and its Christmas
starts on 17 December. With the mod both can be on Always, or on your own dates that overlap. The top picture on both
pages (the tavern, `christmas-halloween.png`) already shows it, but no sentence on the pages or in the README says it.

Already covered by tests: EdChristmasTests (zombie heads with both events on: Halloween's table first),
EdLayoutTests ("On today" with both on Always), EdPagePictures (the tavern with both events).

Proposed section, right after "Each event when you want it", in `media/GK2_EventDecorations_Nexus.txt`,
`media/GK2_EventDecorations_Workshop.txt` and `src/GK2EventDecorations/README.md`:

> **Both at once**
> The game never has Halloween and Christmas together: its dates don't meet. Set both to Always, or give them your
> own dates that overlap, and the pumpkins stand beside the Christmas wreaths.

Workshop description room: 6,994 of 8,000 bytes before this section.

## Its picture: the user's Yard screenshot

`Steam\userdata\<id>\760\remote\4358690\screenshots\20261221225648_1.jpg` (2560x1440, the Yard at night, both events
on). The house front shows jack-o'-lanterns and orange bunting beside Christmas wreaths and the ghost mask.

Full frame not usable as is: the HUD is in it, and Saddle Up's dragons and donkeys stand in the middle (players would
think they come with this mod). Crop to the building front (the top strip, from the left door to the ghost-mask
arches; no HUD, no mounts) with `tools/crop-shot.py`, saved as `media/event-decorations/both-at-once.png`, plus a
gallery JPG for the Workshop (`media/workshop/GK2EventDecorations/`) and a row in `media/README.md`.

## Steps when we do it

1. The user agrees the wording and the crop.
2. Crop + gallery JPG through the tools; texts in the three files; Workshop description still under 8,000 bytes.
3. The user commits, pastes the description on Nexus and the Workshop, adds the gallery picture. Mod files unchanged
   (no new version).

## Feature request: the events take turns (noted 2026-12-23)

A player's request (Nexus posts of the mod, then on Discord): an option where the game alternates between Halloween,
Christmas and no event. Their words: "after midnight (or after you wake up, whichever is easier to implement), the
decorations change (either randomly or sequentially) to Halloween / Christmas / no decorations. Or just 1 or 2. Like a
toggle feature."

Today every mode (By date, own dates, Always, Never) follows the real calendar (`GameEvent.InSeason`, `DateTime.Now`),
so nothing changes from one game day to the next. The live switch it would use exists and is tested: a setting change
in a game calls `Events.Changed()` -> `TemporaryEventDates.NotifyEventStateChanged()`, and the game's refresher puts the
decorations up or down, runs the snow rows and redraws the zombie heads.

Shape proposed to the user (not agreed yet, nothing built):
- One new setting, e.g. "Take turns: Off / In order / Random"; while on, the per-event By date / Always / Never rows step
  aside and say so. The parts' own Never still holds (no snow stays no snow). The game's own events switch still wins.
- The player picks the set it turns through: Halloween, Christmas, none, both at once (the request's "or just 1 or 2").
- The change on waking up, not at midnight (the screen is dark then; nothing pops in front of the player).
- Random from the game's day number, so a save loads with the same event and the mod saves nothing.
- A feature: a new version (1.2.0 if the user agrees).

Investigation: section below, started 2026-12-23.

### Investigation (2026-12-23, game 1.014.4, Steam 27578237)

Read from the decompile of `Assembly-CSharp` (scratch) and the bundles (`tools/game-bundles.py words` over all 23,708
bundles for `Flow_GoToSleep`, `Flow_StartResting`, `Flow_ChooseTimeSkip`, `Flow_SleepFade`, `OverrideNextDayNumber`).
Every line **read** unless marked **derived**. The clock facts of the time-and-weather study (2026-11-20, 1.012.9) were
checked again where this rests on them.

**The day count**
- `EnvironmentData.day` (saved, starts at 1 in a new game, `Day`); weekday `day % 6` (`CurrentDayNumber`). Known before
  the decorations load: `MainGame` sets its `gameSave` before `GameSave.PrepareForGame` -> `WorldData.PrepareForGame`
  -> `AddMissingConditionalContent` (both start paths). So the gate can be answered from the save's day at load.
- One place advances it: `EnvironmentEngine.CustomUpdate`, in the clock's tick, when the time passes 1.0:
  `SetTimeOfDay`, then `Data.HandleTimeOfDayChanged` (energy, **waking**), then `AddToDay()` and the events
  `OnNewDayStarted(day)` / `OnNewDayStartedWithDayNumber`. `AddToDay` can jump several days through
  `OverrideNextDayNumber`, but nothing calls it: no code, no script in any bundle.
- The day count never goes down (rows and drops compare against it).

**Ways to sleep or skip days**: one sleep (`EnergySystem.StartSleeping`, called only by the script node
`Flow_GoToSleep`, used by `bed_sleep`, `straw_bed_sleep` and the intro story event `Event_02_Intro-Scout`), one rest
(`EnergySystem.StartResting(days)`, called only by `Flow_StartResting`, used only by the rest bench, whose day choice is
`Flow_ChooseTimeSkip`), one save (`EnergySystem.StopSleeping` -> `SaveSystem.Save`).

**Sleeping**
- `StartSleeping`: the keeper's control taken, the screen fades to dark (`UISleepFade.FadeIn`,
  `IsInTransitionBetweenSleep`), then `IsSleeping` and the clock at x50.
- Waking is **not at an hour**: when energy is full and at least the sleep's 1.5 s (real) have passed. A nap in the day
  can end the same day; a night's sleep usually crosses midnight.
- `StopSleeping`: `IsSleeping` false, the fade back starts, and **in the same call the game is saved** (unless the
  script asked for a sleep without saving: the intro event). It is called from inside the clock's tick, before that
  tick's `AddToDay`: when waking and midnight fall in one tick, the save is written with the old day.

**The rest bench**: no fade, the keeper stands in view while the clock runs x50 until the last day's 0.25; no save. It
can pass several days at once (the bench offers a choice of days).

**The live switch the mod already uses** (`Events.Changed` -> `NotifyEventStateChanged` ->
`TemporaryEventContentRefresher.Refresh`): synchronous, all in one frame. Decorations not allowed any more are unloaded,
missing ones loaded (`InstantiateAsync(...).WaitForCompletion()`; a Halloween put-up measured 20 to 26 ms on the bench,
2026-11-18). Then the snow rows for today (below), the ghost's go-home row only when the game's own switch is off. Zombie
pictures (`DropViewAtomMesh`), worker icons (`UIWorkerIcon`) and people's heads (`SkinChangerGK2`) redraw from
`StateVersion`. The scheduler's lists are fixed (`UpdateManager`, `ScheduledUpdate`); the game itself does heavy work
inside the tick (the save), so a refresh there is the same kind of work. **Derived**: safe to call from a new-day handler;
to be measured.

**Snow**: `christmas_snow_start` and `christmas_snow_end` are weekly rows on `day_wrath` (start early in the day, end at
0.99). A weekly row's `lastExecDay` is set when its time is reached whatever its condition says. The refresher starts
the snow when Christmas is on now, the start row's time has passed today and the end's has not; it ends a snow day when
Christmas is off now. So the game itself puts snow right after any change, at any hour. A snow day is saved (weather
state, `snow_calm`) and ends by itself (the end row asks only the parameter), as with Always today.

**The ghost**: the night rows at 0.9 (out) and 0.15 (home) ask the gate. Halloween turned on in the morning: the ghost
comes out at the next 0.9. Turned off while it is out: the mod's `GhostHome.Tick` and the game's own script (each walk's
end asks the gate) put it home, as with a setting change today.

**What this means for the design (derived)**
1. **"On waking" is really "while the screen is dark".** Apply the new turn in the `OnNewDayStarted` handler while
   `IsSleeping` (inside the dark sleep, before the new day's rows, so the snow row at the start of the day already
   sees the new event), and when a sleep begins after the player stayed up past midnight (`IsSleeping` true while the
   turn shown is an older day's). Awake at midnight: nothing changes until the next sleep.
2. **Saves stay consistent without the mod saving anything.** The turn shown is the turn of the day of the last sleep
   or load, and the game saves only at waking, right after such a sleep. A save loaded shows the turn of its own day,
   which is what was showing when it was written, also in the case where waking and midnight share a tick (the old
   day saved; the new-day handler then sees the keeper awake and holds).
3. **Order and random come from the day count**: turn k = (day - 1) / days per turn; in order: the k-th of the chosen
   set; random: a fixed scramble of k, optionally never the same twice in a row (worked out by counting up from the
   first turn: cheap, a few thousand days at most). A setting changed in a game applies at once, as every setting does.
4. **The rest bench** skips days in view. Choices: change at the end of the rest (one visible change as the keeper
   stands up), at each midnight of the rest (visible, more than once), or not at all until the next sleep. "In order"
   counts days, so after a rest of several days the order goes on from the day count, not from the turn shown last.
5. Nothing new is written into saves. Snow is the game's own rows, as with Always.
6. **One held turn answers everything.** The decorations (both `ShouldLoad`s), the heads, and the scripts' gates (ghost
   rows, snow rows) all read the same held turn, never the live day count. Otherwise the snow and ghost rows would
   flip at midnight while the decorations hold. It is set:
   - at load, in a prefix on `GameSave.PrepareForGame`, from that save's own day. That covers a second save loaded in
     the same session, and the game's leftover network start (`LobbyHelper.Host_Init` -> `PrepareGameForNetwork`,
     which prepares a save before it is `MainGame`'s);
   - by the two sleep rules of point 1 (and the rest rule the user picks).
   In the main menu there is no held turn. There, the dated overload's other caller (`IsAnyEventDate`: the game's
   Settings window shows its events row) gets "is the event in the chosen set", so the player can still reach the
   game's switch.
7. The new-day handler runs inside the game's clock tick: wrapped in try/catch (a throw would skip the game's second
   new-day event for that tick), and its refresh time logged by the tests.

**The mod's own readers of an event's mode** (`src/GK2EventDecorations`; each needs an answer with turns on):
- `GameEvent.IsOn` / `InSeason`: the held turn instead of mode and dates.
- `UsesGameDates` -> `Halloween.Untouched` / `Christmas.Untouched`: must be false with turns on, or the game's own date
  check runs and the real calendar leaks through (in December the leak would be hidden by the season: the tests force
  both seasons, as the truth table does).
- `ScriptsInSeason` (both dated-overload prefixes: `IsAnyEventDate` and the refresher's ghost go-home, which then sends
  the ghost home when the game's switch is turned off on a Halloween turn): the held turn, as in point 6.
- `EventOff` (both events), `DatesDontCount`, `Describe` (the log's start line), the options page's date rows (shown
  for By date only) and its "On today" and Status lines: say "taking turns" and today's turn.
- The mod switched off (`Plugin.Enabled` false): the game's own answer, turns ignored, as every setting is now.
- The truth-table harness (`tests/HarmonyHarness-EventDecorations`) gains the turns dimension (off, in order, random;
  each held turn).

**Tests (all automated)**:
- Offline: the turn for every day, set, order and days per turn (order kept, randomness fixed, no repeat when asked).
  The hold rules (asleep, awake or resting at midnight; staying up, then sleeping) on a fake clock. The truth table
  with turns.
- In game: the mod's day handler called directly, with the keeper's sleeping state faked and put back, against the
  real refresher. Decorations, heads, the snow row and the ghost checked as the Christmas tests do; settings put back.
  Refresh time logged.
- **No real sleep in a test**: starting a sleep gathers the world's resource drops to the keeper, it needs full energy
  off (or `sleepWithMaxEnergy`), waking fires the game's `AfterSleep` story trigger and resets the time without sleep,
  and reaching midnight means moving the clock late into the day. None of that can be put back cleanly. That the game
  raises its new-day event while the keeper sleeps is read from the code above.
- The rest rule, if the user picks one that changes during a rest: the game's real rest, as the API's `DaySkipTests`
  already does (days pass in memory only, nothing saved, the test says so and checks the save folder).

### The decisions, looked into (2026-12-23, second round)

The user: "we need more investigation regarding the decisions". The facts behind each, read from the game's code and
balance (`GK2-time-weather-2026-11-20/scripts/tw_gamelogic_list.py` over 1.014.4's GameBalance; the rest bench's node
in `audit_27578237/new-ChooseTimeSkip.cs`) and worked out by `tools/ed-turns-week.py`.

**The rows that matter, as the game has them**
| Row | When | Condition |
|---|---|---|
| `christmas_snow_start` | weekly, **wrath day at 0.50 (noon)** | `IsChristmasEvent()` |
| `christmas_snow_end` | weekly, wrath day at 0.99 | `PPar("snow_calm")` |
| `halloween_npc_ghost_start_action` | daily at 0.90 (21:36) | `IsHalloweenEvent()` |
| `halloween_npc_ghost_go_home` | daily at 0.15 (03:36) | `IsHalloweenEvent()` |

The week has 6 days (`LazyConsts.AllDays`: pride, lust, gluttony, envy, wrath, sloth; weekday = day % 6). So **snow is
one day in six, noon to midnight, and only when that wrath day is a Christmas turn**.

**Sleep, as the player meets it**
- Energy restores at 400 per game day asleep (x50 clock); the keeper's maximum is 100 (the user's save, read from the
  last bench run). A sleep lasts at least its 1.5 real seconds, which is 4 game hours at x50, and at most about 6 game
  hours from empty. A sleep begun after about 20:00 crosses midnight. A nap in the day doesn't, and changes nothing.
- The keeper can't sleep at full energy (the game says "not required") unless the lack-of-sleep debuff is on. Nothing
  forces a sleep: a player may skip nights, and after 2 game days without sleep the debuff comes (energy losses then
  add insanity). Each skipped midnight is a turn the player doesn't see change until their next sleep.
- One game day is 7.5 real minutes.

**Decision: days per turn, and in order against random**
In order, the turns and the 6-day week run in a fixed pattern. Share of the snow days that land in a Christmas turn
(the range over every place Christmas can have in the set and every weekday the count starts on):

| Set size | 1 day a turn | 2 | 3 | 4 | 5 | 6 | 7 |
|---|---|---|---|---|---|---|---|
| 2 (e.g. Christmas, none) | **0% or 100%** | 50% | **0% or 100%** | 50% | 40-60% | 50% | 43-57% |
| 3 (Halloween, Christmas, none) | **0% or 100%** | **0% or 100%** | 33% | **0-50%** | 20-40% | 33% | 29-43% |
| 4 (+ both at once) | **0-50%** | 25% | **0-50%** | 25% | 20-30% | 25% | 21-29% |

Bold cells: in some setups Christmas **never** snows (or snows every single Christmas turn). The request's own example
(three entries, a change every day, in order) is one of them: for two of every three games, never any snow. Ways out,
each the user's call:
1. **Random**: no fixed pattern, so snow falls on about one wrath day in every n. Random **without repeats** and a set
   of two is the same as in order (it can only alternate), so it locks the same way.
2. **Turn lengths that don't lock** (6 days a turn, a game week, is always fine).
3. **The mod brings the snow to the Christmas turn** (runs the game's snow start on a Christmas turn's first day and
   ends it itself). That moves a game feature off its weekday and writes the same weather state and `snow_calm`, so
   the end must be the mod's too (the game's end row waits for the next wrath day). More code, more save state.
4. **Leave it**: the decorations and Santa hats turn as chosen, and snow is the game's, when it falls.

**Decision: random repeats.** With repeats, the same turn comes again with chance 1 in n each time (a set of 3: a third
of the time, and three in a row 1 time in 9). Without repeats it is never the same twice running, and with a set of 2
it is plain alternation (see the snow table).

**Decision: the rest bench.** The bench offers "skip to <weekday>" for 1 to 5 days, costing 3 faith per day
(`Flow_ChooseTimeSkip`). The keeper stands in view while the clock runs x50, about **9 real seconds per game day**, and
the rest ends at 06:00 of the chosen weekday. Players use it to reach a weekday (sermon, battle). Choices:
- **A. At the end of the rest**: one change, in view, as the keeper stands up.
- **B. At each midnight of the rest**: 1 to 5 changes during the fast-forward. Looks like time passing; each one is a
  refresh in view.
- **C. Not until the next sleep**: nothing changes in view; the turn shown lags until bedtime.
After the next sleep all three show the same turn (the turn comes from the day count either way). **Unmeasured**: a
Christmas put-up's cost (only Halloween's was measured, 20 to 26 ms in one frame). It matters for A and B only, where
the change is seen; one bench measurement can settle it before choosing.

**Decision: turns by days, or turns by sleeps.** By the day count (proposed) needs nothing stored: a load shows its
own day's turn. "The next one at every sleep" (the player's "after you wake up", taken literally) needs a count kept
somewhere. Either it goes into the save (a player parameter like the game's own `snow_calm`: harmless to the game,
but the mod would write into saves, which it doesn't today), or into a file of the mod's beside each save slot (an
older save loaded later would meet a newer count). The two differ only when the player stays up past midnight or
rests. By days, the order goes on from the day count. By sleeps, it goes on from the last turn shown.

**Decision: how turns sit beside the modes.** Three shapes:
- **Replace**: one switch on the General tab; while on, both events' By date / Always / Never step aside. Simple. Loses
  "real Christmas in December, turns the rest of the year".
- **Only outside the real seasons**: turns stop while either event's own dates (the game's or the player's) are on.
  Two clocks decide at once (the real date and the day count); harder to explain.
- **A fourth mode per event, "Takes turns"** beside By date / Always / Never, on each event's own tab. The events set
  to it share the turns (plus "none" and "both" if chosen on the General tab). Christmas can stay By date (real
  December) while Halloween takes turns with "none". Fits the window as it is, and the set picks itself from the modes.

**For the user to decide**
1. Shape: replace, outside the seasons, or a "Takes turns" mode per event.
2. By days or by sleeps.
3. In order or random (or both offered), repeats or not, days per turn, knowing the snow table.
4. Snow: leave it to the game's weekday, or the mod brings it to Christmas turns (way 3).
5. The rest bench: A, B or C (a measuring run first if A or B).
