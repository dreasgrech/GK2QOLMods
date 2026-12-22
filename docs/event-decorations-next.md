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
