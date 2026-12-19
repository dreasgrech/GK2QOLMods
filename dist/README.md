# Built plugins

Release builds (`-p:ForDist=true`: no debug directory), one per mod, checked with `python tools/check-dist.py`. The
steps are in [`docs/release-checklist.md`](../docs/release-checklist.md). Copy the ones you want into
`Graveyard Keeper 2\BepInEx\plugins\`.

| File | Version | Game build |
|---|---|---|
| `GK2GlobalStorage.dll` | 1.1.6 | 26297960 (1.011), built 2026-10-30 |
| `GK2BuiltCount.dll` | 1.0.6 | 25910882 (1.010), built 2026-10-13 |
| `GK2OwnedCount.dll` | 1.0.4 | 25910882 (1.010), built 2026-10-13 |
| `GK2TechTreeSearch.dll` | 1.1.1 | 27081932 (1.013.4), built 2026-12-03; its `Languages\` folder is in the zip (`release/`), not here |
| `GK2EventDecorations.dll` | 1.1.1 (public 2026-12-19: Nexus and the Workshop, item 3842586770 updated 18:00 UTC, 679,867 bytes = the staged files, checked through Steam's API; 1.1.0 was never released) | 27480838 (1.014.3), built 2026-12-19; its `Languages\` folder is in the zip (`release/`), not here |

- **The donkey mods** (formerly GK2 Mounts and the showcase) are in [GK2DonkeyAPI](https://github.com/dreasgrech/GK2DonkeyAPI).
- **Game updates:** each plugin compares the game members it uses with the installed game at startup: identical, it runs; changed, it runs with a warning in the log (Global Storage without extending storage) until a re-audited build; gone, it stops.

**The Mods menu:** Global Storage, Built Count, Owned Count, Tech Tree Search and Event Decorations also show in the game's
Mods menu when [GK2 Mod Framework](https://www.nexusmods.com/graveyardkeeper2/mods/42) is installed. The framework
is optional, and it isn't included here.
