# Game update 1.013.5 (Steam build 27123206): re-audit

On 2026-12-04 the game was updated on Steam from 27081932 (1.013.4) to 27123206 (1.013.5), a hotfix. The full audit
is in the API repository's `docs/game-update-27123206.md`; this is the QOL side.

**No effect on these mods. Nothing to rebuild or re-release.**

- `Assembly-CSharp` recompiled with every member identical. The code change is in `LazyBearTechnology` only: the
  music playlist (a track that ends by itself is noticed, pause state cleared on a new track), the DLC check
  without Steam, and the controller icons following the current input. No QOL mod uses any of them.
- Art and data: the version string and 4 renamed ProBuilder meshes; `GameBalance` unchanged, no font changed.
- **`DepManifest verify`** on this build, the deployed builds: Built Count 35, Event Decorations 140, Global Storage
  43, Owned Count 61, Tech Tree Search 150 entries, all identical. The released builds in `dist/`: Event Decorations
  1.0.1 and Tech Tree Search 1.1.1 identical. Built Count, Global Storage and Owned Count in `dist/` are still their
  1.012 builds (their changes are the 1.013.4 ones, `game-update-27081932.md`), not this update's.
- The pins and player notes say "game 1.013.4"; they move with the next release.
