#!/usr/bin/env python3
"""Store achievement icons for the service record medals (Prompts/38, plan 37 §2.1).

One icon per achievement id `medal_<key>_<class>`: the medal of the record
screen (ribbon over a disc, `UiSprites.Medal`) in the class colour, with an
emblem per medal in the disc and 1-3 stars on the ribbon for the class.
Pillow only, no GPU.

    python tools/achievements/generate_icons.py          # -> tools/achievements/out/
    python tools/achievements/generate_icons.py --sheet  # + contact sheet

Writes gc/<id>.png (1024x1024, Game Center, opaque) and play/<id>.png
(512x512, Play Games), plus achievements.json (id, points, en/cs title
and description from the Loc catalogues). The ids, classes and colours must match
`Meta/ServiceRecord.cs` (Medals, ClassColor).
"""
import argparse
import math
import os

from PIL import Image, ImageDraw, ImageFilter

# key -> thresholds as shown in the description (ServiceRecord.Medals,
# append-only order; LONG SERVICE in hours like its Display)
MEDALS = [
    ("wings", [1]), ("victory", [1, 25, 150]), ("ace", [3, 5, 10]),
    ("untouchable", [1, 10, 50]), ("campaign", [10, 100, 500]), ("champion", [1, 5, 25]),
    ("baron", [1, 10, 50]), ("squadron", [1, 25, 100]), ("nerve", [1, 10, 50]),
    ("service", [1, 10, 50]),
]
POINTS = {1: 10, 2: 25, 3: 50}   # Game Center points per class; single-class = 10
LANGS = ["en", "cs"]
CATALOGUES = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Doodlebugs", "Resources", "Localization")

# ServiceRecord.ClassColor: bronze, silver, gold
CLASS = {
    1: ((204, 128, 51), (120, 66, 24)),
    2: ((199, 204, 214), (108, 114, 128)),
    3: ((237, 186, 36), (150, 104, 10)),
}
RIBBON = [(150, 32, 38), (232, 220, 196), (40, 60, 110)]   # three-stripe ribbon
BG_TOP, BG_BOTTOM = (34, 44, 58), (16, 20, 28)
EMBLEM = (40, 30, 18)

S = 2048   # drawing size, downsampled for antialiasing
C = S / 2


def star(cx, cy, r, inner=0.42, points=5, rot=-math.pi / 2):
    pts = []
    for i in range(points * 2):
        rr = r if i % 2 == 0 else r * inner
        a = rot + i * math.pi / points
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    return pts


def emblem(d, key, cx, cy, r, ink):
    """Draw the medal's emblem in a circle of radius r around (cx, cy)."""
    w = r * 0.16
    if key == "wings":   # a pair of swept wings around a small disc
        for side in (-1, 1):
            for i in range(3):
                y = cy - r * 0.25 + i * r * 0.28
                x0 = cx + side * r * 0.18
                x1 = cx + side * r * (0.95 - i * 0.18)
                d.polygon([(x0, y), (x1, y - r * 0.22), (x1 - side * r * 0.1, y + r * 0.12), (x0, y + r * 0.2)], fill=ink)
        d.ellipse([cx - r * 0.2, cy - r * 0.2, cx + r * 0.2, cy + r * 0.2], fill=ink)
    elif key == "victory":   # crosshair
        d.ellipse([cx - r * 0.7, cy - r * 0.7, cx + r * 0.7, cy + r * 0.7], outline=ink, width=int(w))
        d.ellipse([cx - r * 0.16, cy - r * 0.16, cx + r * 0.16, cy + r * 0.16], fill=ink)
        for a in range(4):
            dx, dy = math.cos(a * math.pi / 2), math.sin(a * math.pi / 2)
            d.line([(cx + dx * r * 0.35, cy + dy * r * 0.35), (cx + dx * r * 0.98, cy + dy * r * 0.98)], fill=ink, width=int(w))
    elif key == "ace":   # three stacked chevrons = a streak
        for i in range(3):
            y = cy - r * 0.55 + i * r * 0.5
            d.line([(cx - r * 0.7, y + r * 0.35), (cx, y - r * 0.1), (cx + r * 0.7, y + r * 0.35)], fill=ink, width=int(w * 1.1), joint="curve")
    elif key == "untouchable":   # shield
        d.polygon([(cx - r * 0.7, cy - r * 0.7), (cx + r * 0.7, cy - r * 0.7), (cx + r * 0.7, cy),
                   (cx, cy + r * 0.85), (cx - r * 0.7, cy)], fill=ink)
    elif key == "campaign":   # flag on a pole
        d.rectangle([cx - r * 0.6, cy - r * 0.8, cx - r * 0.45, cy + r * 0.85], fill=ink)
        d.polygon([(cx - r * 0.45, cy - r * 0.8), (cx + r * 0.75, cy - r * 0.55), (cx - r * 0.45, cy - r * 0.05)], fill=ink)
    elif key == "champion":   # crown
        d.polygon([(cx - r * 0.8, cy + r * 0.5), (cx - r * 0.8, cy - r * 0.45), (cx - r * 0.4, cy),
                   (cx, cy - r * 0.7), (cx + r * 0.4, cy), (cx + r * 0.8, cy - r * 0.45), (cx + r * 0.8, cy + r * 0.5)], fill=ink)
        d.rectangle([cx - r * 0.8, cy + r * 0.6, cx + r * 0.8, cy + r * 0.78], fill=ink)
    elif key == "baron":   # a cog: beating the top bot tier
        teeth = 8
        pts = []
        for i in range(teeth * 4):
            a = i * 2 * math.pi / (teeth * 4)
            rr = r * (0.82 if (i % 4) in (1, 2) else 0.62)
            pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
        d.polygon(pts, fill=ink)
        d.ellipse([cx - r * 0.25, cy - r * 0.25, cx + r * 0.25, cy + r * 0.25], fill=None, outline=None)
        return "hole"
    elif key == "squadron":   # three planes (triangles) in formation
        for ox, oy in ((0, -0.45), (-0.5, 0.25), (0.5, 0.25)):
            x, y = cx + ox * r, cy + oy * r
            d.polygon([(x, y - r * 0.32), (x + r * 0.3, y + r * 0.25), (x, y + r * 0.12), (x - r * 0.3, y + r * 0.25)], fill=ink)
    elif key == "nerve":   # lightning bolt
        d.polygon([(cx + r * 0.15, cy - r * 0.9), (cx - r * 0.5, cy + r * 0.1), (cx - r * 0.05, cy + r * 0.1),
                   (cx - r * 0.2, cy + r * 0.9), (cx + r * 0.5, cy - r * 0.15), (cx + r * 0.05, cy - r * 0.15)], fill=ink)
    elif key == "service":   # clock
        d.ellipse([cx - r * 0.78, cy - r * 0.78, cx + r * 0.78, cy + r * 0.78], outline=ink, width=int(w))
        d.line([(cx, cy), (cx, cy - r * 0.55)], fill=ink, width=int(w))
        d.line([(cx, cy), (cx + r * 0.4, cy + r * 0.12)], fill=ink, width=int(w))
        for i in range(12):
            a = i * math.pi / 6
            d.ellipse([cx + r * 0.62 * math.cos(a) - w * 0.3, cy + r * 0.62 * math.sin(a) - w * 0.3,
                       cx + r * 0.62 * math.cos(a) + w * 0.3, cy + r * 0.62 * math.sin(a) + w * 0.3], fill=ink)
    return None


def render(key, cls, classes):
    grad = Image.new("RGB", (1, 2))   # vertical gradient background
    grad.putpixel((0, 0), BG_TOP)
    grad.putpixel((0, 1), BG_BOTTOM)
    img = grad.resize((S, S), Image.BILINEAR)
    d = ImageDraw.Draw(img)

    face, edge = CLASS[3 if classes == 1 else cls]

    # ribbon: three stripes in a trapezoid above the disc
    top, bottom = S * 0.08, S * 0.46
    half_top, half_bottom = S * 0.24, S * 0.12
    for i, col in enumerate(RIBBON):
        a0, a1 = i / 3, (i + 1) / 3
        xt0, xt1 = C - half_top + 2 * half_top * a0, C - half_top + 2 * half_top * a1
        xb0, xb1 = C - half_bottom + 2 * half_bottom * a0, C - half_bottom + 2 * half_bottom * a1
        d.polygon([(xt0, top), (xt1, top), (xb1, bottom), (xb0, bottom)], fill=col)
    # class stars on the ribbon (single-class medals show none)
    if classes > 1:
        n = cls
        for i in range(n):
            sx = C + (i - (n - 1) / 2) * S * 0.12
            d.polygon(star(sx, S * 0.2, S * 0.05), fill=face, outline=edge)

    # disc with shadow, rim and engraved ring
    cy, r = S * 0.62, S * 0.3
    shadow = Image.new("L", (S, S), 0)
    ImageDraw.Draw(shadow).ellipse([C - r, cy - r + S * 0.02, C + r, cy + r + S * 0.02], fill=160)
    shadow = shadow.filter(ImageFilter.GaussianBlur(S * 0.02))
    img.paste((0, 0, 0), mask=shadow)
    d = ImageDraw.Draw(img)
    d.ellipse([C - r, cy - r, C + r, cy + r], fill=edge)
    d.ellipse([C - r * 0.92, cy - r * 0.92, C + r * 0.92, cy + r * 0.92], fill=face)
    d.ellipse([C - r * 0.78, cy - r * 0.78, C + r * 0.78, cy + r * 0.78], outline=edge, width=int(S * 0.012))
    # soft highlight on the upper left of the face
    hl = Image.new("L", (S, S), 0)
    ImageDraw.Draw(hl).ellipse([C - r * 0.75, cy - r * 0.85, C + r * 0.1, cy - r * 0.1], fill=70)
    hl = hl.filter(ImageFilter.GaussianBlur(S * 0.03))
    img.paste((255, 255, 255), mask=hl)
    d = ImageDraw.Draw(img)

    if emblem(d, key, C, cy, r * 0.55, edge) == "hole":
        hr = r * 0.55 * 0.25
        d.ellipse([C - hr, cy - hr, C + hr, cy + hr], fill=face)
    return img


def ids():
    for key, thresholds in MEDALS:
        classes = len(thresholds)
        for cls in range(1, classes + 1):
            yield f"medal_{key}_{cls}", key, cls, classes


def catalogue(lang):
    out = {}
    with open(os.path.join(CATALOGUES, lang + ".txt"), encoding="utf-8") as f:
        for line in f:
            if "=" in line and not line.startswith(("#", "@")):
                k, v = line.rstrip("\n").split("=", 1)
                out[k] = v
    return out


def manifest():
    """Store texts per achievement: title = medal (+ class), description = the
    record screen's medal description with the class threshold filled in."""
    cats = {l: catalogue(l) for l in LANGS}
    rows = []
    for aid, key, cls, classes in ids():
        threshold = dict(MEDALS)[key][cls - 1]
        loc = {}
        for l, c in cats.items():
            title = c["medal." + key]
            if classes > 1:
                title += " - " + c["record.class." + str(cls)]
            loc[l] = {"title": title, "description": c["medal." + key + ".desc"].replace("{0}", str(threshold))}
        rows.append({"id": aid, "points": 10 if classes == 1 else POINTS[cls], "loc": loc})
    return rows


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", default=os.path.join(os.path.dirname(__file__), "out"))
    ap.add_argument("--sheet", action="store_true", help="also write sheet.png with every icon")
    args = ap.parse_args()
    os.makedirs(os.path.join(args.out, "gc"), exist_ok=True)
    os.makedirs(os.path.join(args.out, "play"), exist_ok=True)
    thumbs = []
    for aid, key, cls, classes in ids():
        big = render(key, cls, classes)
        big.resize((1024, 1024), Image.LANCZOS).save(os.path.join(args.out, "gc", aid + ".png"))
        small = big.resize((512, 512), Image.LANCZOS)
        small.save(os.path.join(args.out, "play", aid + ".png"))
        thumbs.append(small.resize((160, 160), Image.LANCZOS))
    if args.sheet:
        cols = 7
        rows = math.ceil(len(thumbs) / cols)
        sheet = Image.new("RGB", (cols * 170, rows * 170), (255, 255, 255))
        for i, t in enumerate(thumbs):
            sheet.paste(t, ((i % cols) * 170 + 5, (i // cols) * 170 + 5))
        sheet.save(os.path.join(args.out, "sheet.png"))
    import json
    with open(os.path.join(args.out, "achievements.json"), "w", encoding="utf-8") as f:
        json.dump(manifest(), f, ensure_ascii=False, indent=1)
    print(f"{len(thumbs)} icons + achievements.json -> {args.out}")


if __name__ == "__main__":
    main()
