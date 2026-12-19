"""The store-page pictures of GK2 Event Decorations' Christmas release, cut from one run of the in-game page pictures.

    python -P tools/page-pictures.py <run folder> [--out <root>] [--dry-run] [--overwrite] [--shift <name>=<dx>,<dy> ...]

<run folder> is BepInEx/GK2-page-pictures/<yyyyMMdd-HHmmss>/ as the in-game suite's group "Page pictures" writes it
(tools/GK2QOLMods.Tests/EventDecorations/EdPagePictures.cs): the pictures at the screen's own resolution and their
pictures.tsv, whose "subject box" column says where each picture's subject is (left,top-right,bottom from the top left).
Each output is a fixed-size box centred on that subject (RECIPES below; the sizes are for a 1440-high picture and
scale with the picture's height), cut and written as media/README.md describes:

  media/event-decorations/<name>.png             560 wide, Lanczos (as tools/crop-shot.py)
  media/event-decorations/nexus-header-christmas.png   1300x372 (the Nexus page header), at the picture's own pixels
  media/workshop/GK2EventDecorations/Thumbnail-christmas.jpg   square, 1024 (never upscaled over 2x), JPEG under 1 MB
                                                 (as tools/workshop-thumbnail.py)
  media/workshop/GK2EventDecorations/gallery/<name>.jpg   the box at its own pixels, JPEG under 1 MB
                                                 (as tools/workshop-gallery.py)

No existing file is replaced: one that exists is left and said, unless --overwrite (a file may be on a page already).
The Christmas files have names of their own; which of them would take an existing file's place on a page (the
Workshop preview Thumbnail.jpg, the Nexus header nexus-header.png) is printed at the end, for the user to decide.
--shift moves one output's box from its subject's middle by dx,dy pixels of a 1440-high picture (right and down;
repeatable; e.g. --shift nexus-header-christmas=0,-120 to lift the header's strip off the road), for a re-cut by eye.
--out writes under another root instead of the repository (a trial run); --dry-run prints the boxes and writes
nothing. Pillow only.
"""
import argparse
import csv
import os
import re
import sys

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MOD = "GK2EventDecorations"
LIMIT = 1_000_000
BASE_H = 1440  # the box sizes below are for a picture this high

# source picture -> its outputs: (kind, name, box width, box height at 1440) or for the window ("window", name, margin
# x, margin y): the window's own rect from the tsv with that margin round it (options-halloween.png's: 14 and 13).
# kinds: page (560 wide), header (1300x372), thumb (square, 1024), gallery (own pixels, JPEG).
RECIPES = [
    ("christmas-village.png", "the village square at dusk round its middle Christmas tree", [
        ("page", "christmas", 1536, 864),
        ("gallery", "christmas", 1536, 864),
    ]),
    ("tavern-christmas.png", "the tavern's front at dusk, Christmas only", [
        ("page", "christmas-tavern", 1280, 640),
    ]),
    ("tavern-christmas-halloween.png", "the tavern's front at dusk, Christmas and Halloween", [
        ("page", "christmas-halloween", 1280, 640),
        ("gallery", "christmas-halloween", 1280, 640),
        ("header", "nexus-header-christmas", 1300, 372),
        ("thumb", "Thumbnail-christmas", 900, 900),  # the user, 2026-12-19: the tavern with both events, not the village
    ]),
    ("tavern-inside.png", "inside the tavern with Christmas", [
        ("page", "christmas-tavern-inside", 1536, 864),
        ("gallery", "tavern-inside", 1536, 864),
    ]),
    ("santa-hat-zombie.png", "a zombie in a Santa hat", [
        ("page", "christmas-santa-hat", 800, 450),
        ("gallery", "santa-hat", 800, 450),
    ]),
    ("options-christmas.png", "the options window, Christmas tab", [
        ("page-window", "options-christmas", 14, 13),
        ("gallery-window", "options-christmas", 14, 13),
    ]),
    ("options-notice.png", "the options window, General tab, the game's events switch off", [
        ("page-window", "options-notice", 14, 13),
        ("gallery-window", "options-notice", 14, 13),
    ]),
]

# a new file -> the existing one whose place it would take on a page, if the user says yes
WOULD_REPLACE = {
    "Thumbnail-christmas.jpg": "media/workshop/GK2EventDecorations/Thumbnail.jpg (the Workshop item's preview, the tavern with both events; make-release-zip.py stages only Thumbnail.*)",
    "nexus-header-christmas.png": "media/event-decorations/nexus-header.png (the Nexus page's header)",
}


def parse_box(text):
    m = re.fullmatch(r"\s*(\d+)\s*,\s*(\d+)\s*-\s*(\d+)\s*,\s*(\d+)\s*", text or "")
    return tuple(int(v) for v in m.groups()) if m else None


def read_index(folder):
    path = os.path.join(folder, "pictures.tsv")
    if not os.path.isfile(path):
        sys.exit(f"no pictures.tsv in {folder}")
    with open(path, encoding="utf-8", newline="") as f:
        rows = list(csv.DictReader(f, delimiter="\t", quoting=csv.QUOTE_NONE))
    return {r["file"]: r for r in rows}


def centred(cx, cy, w, h, pw, ph):
    """A w x h box centred on (cx, cy), moved inside a pw x ph picture."""
    if w > pw or h > ph:
        return None
    l = min(max(0, round(cx - w / 2)), pw - w)
    t = min(max(0, round(cy - h / 2)), ph - h)
    return l, t, l + w, t + h


def out_path(root, kind, name):
    if kind.startswith("page") or kind == "header":
        return os.path.join(root, "media", "event-decorations", name + ".png")
    if kind == "thumb":
        return os.path.join(root, "media", "workshop", MOD, name + ".jpg")
    return os.path.join(root, "media", "workshop", MOD, "gallery", name + ".jpg")


def save_jpeg(im, path, qualities):
    for q in qualities:
        im.save(path, "JPEG", quality=q, optimize=True)
        if os.path.getsize(path) < LIMIT:
            return q
    os.remove(path)
    return None


def main():
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("folder", help="the run's folder: BepInEx/GK2-page-pictures/<yyyyMMdd-HHmmss>")
    ap.add_argument("--out", default=ROOT, help="the root the media/ folders are written under (default: this repository)")
    ap.add_argument("--dry-run", action="store_true", help="print the boxes, write nothing")
    ap.add_argument("--overwrite", action="store_true", help="replace a file that exists (it may be on a page already)")
    ap.add_argument("--shift", action="append", default=[], metavar="NAME=DX,DY", help="move an output's box (pixels at 1440 high)")
    a = ap.parse_args()
    if not os.path.isdir(a.folder):
        sys.exit(f"no such folder: {a.folder}")
    index = read_index(a.folder)
    shifts = {}
    for s in a.shift:
        m = re.fullmatch(r"\s*([\w-]+)\s*=\s*(-?\d+)\s*,\s*(-?\d+)\s*", s)
        if not m:
            sys.exit(f"--shift must be <name>=<dx>,<dy>, not {s!r}")
        shifts[m.group(1)] = (int(m.group(2)), int(m.group(3)))
    names = {o[1] for _, _, outs in RECIPES for o in outs}
    for n in shifts:
        if n not in names:
            sys.exit(f"--shift: no output named {n!r} (the names: {', '.join(sorted(names))})")
    written, kept, missing, readme = [], [], [], []
    for src, what, outputs in RECIPES:
        row = index.get(src)
        path = os.path.join(a.folder, src)
        if row is None or not os.path.isfile(path):
            missing.append(f"{src} ({what}): not in this run")
            continue
        im = Image.open(path).convert("RGB")
        pw, ph = im.size
        scale = ph / BASE_H
        subject = parse_box(row.get("subject box"))
        if subject is None:
            print(f"note: {src} has no subject box; its boxes are centred on the picture")
            subject = (0, 0, pw, ph)
        cx, cy = (subject[0] + subject[2]) / 2, (subject[1] + subject[3]) / 2
        for kind, name, bw, bh in outputs:
            if kind.endswith("-window"):
                mx, my = round(bw * scale), round(bh * scale)
                box = (max(0, subject[0] - mx), max(0, subject[1] - my), min(pw, subject[2] + mx), min(ph, subject[3] + my))
                kind = kind[:-len("-window")]
            else:
                dx, dy = shifts.get(name, (0, 0))
                box = centred(cx + dx * scale, cy + dy * scale, round(bw * scale), round(bh * scale), pw, ph)
                if box is None:
                    missing.append(f"{name}: a {round(bw * scale)}x{round(bh * scale)} box doesn't fit the {pw}x{ph} {src}")
                    continue
            out = out_path(a.out, kind, name)
            l, t, r, b = box
            cut_w, cut_h = r - l, b - t
            box_text = f"{l},{t}-{r},{b}"
            if kind == "page":
                size = (560, max(1, round(cut_h * 560 / cut_w)))
            elif kind == "header":
                size = (1300, 372)
            elif kind == "thumb":
                s = min(1024 / cut_w, 2.0)
                size = (round(cut_w * s), round(cut_h * s))
            else:
                size = (cut_w, cut_h)
            rel = os.path.relpath(out, a.out).replace(os.sep, "/")
            readme.append(f"{rel}: from {src} ({row.get('time of day', '?')}, {row.get('lighting', '?')}), box {box_text} ({cut_w}x{cut_h}), {size[0]}x{size[1]}")
            if a.dry_run:
                continue
            if os.path.exists(out) and not a.overwrite:
                kept.append(f"{rel} exists: not replaced (--overwrite to replace it)")
                continue
            if kind == "header" and (cut_w, cut_h) != size and cut_w < size[0]:
                print(f"note: {name} is scaled up from {cut_w}x{cut_h} (the screen is under 1440 high)")
            cut = im.crop(box)
            os.makedirs(os.path.dirname(out), exist_ok=True)
            if kind in ("page", "header"):
                img = cut if cut.size == size else cut.resize(size, Image.LANCZOS)
                img.save(out, optimize=True)
                note = ""
            elif kind == "thumb":
                q = save_jpeg(cut.resize(size, Image.LANCZOS), out, (92, 88, 84, 80, 75, 70))
                if q is None:
                    missing.append(f"{rel}: over 1 MB even at quality 70")
                    continue
                note = f", quality {q}"
            else:
                q = save_jpeg(cut, out, (95, 92, 90, 88, 85))
                if q is None:
                    missing.append(f"{rel}: over 1 MB even at quality 85; cut a smaller box")
                    continue
                note = f", quality {q}"
            written.append(f"{rel}: {size[0]}x{size[1]}{note}, {os.path.getsize(out):,} bytes")
    print("Boxes (left,top-right,bottom in the run's pictures; for media/README.md):")
    for line in readme:
        print("  " + line)
    if written:
        print("Written:")
        for line in written:
            print("  " + line)
    if kept:
        print("Left as they are:")
        for line in kept:
            print("  " + line)
    if missing:
        print("Not made:")
        for line in missing:
            print("  " + line)
    print("Would replace on a page, only with the user's yes (nothing was replaced here):")
    for new, old in WOULD_REPLACE.items():
        print(f"  {new} -> {old}")
    print("  every other file is new (the pages' texts don't show it yet)")


if __name__ == "__main__":
    main()
