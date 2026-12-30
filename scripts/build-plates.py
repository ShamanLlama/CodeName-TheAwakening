"""Prepares the Sidney Sime plates shipped in Resources/UI/Plates from the scans listed in
unity/Assets/Awakening/Licenses/SIME_PLATES.md: crop to the plate, even the tone, write ink coverage.

The inspector's broken watch (vale) is ours: this script engraves it, with no source image.

Usage: python3 scripts/build-plates.py <folder-with-scans> [name ...]
The JPEGs are masks: white is full ink, black is bare paper. Plates.cs turns them into tinted ink.
They end in .bytes so Unity ships the small JPEG instead of a recompressed texture.
"""
import pathlib, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

OUT = pathlib.Path(__file__).parent.parent / "unity/Assets/Awakening/Resources/UI/Plates"
WIDTH = 560
# Plates that only illustrate a case file are printed under 190 units wide.
FILED = 384
# name: (scan, crop box in fractions of the scan or None to find the plate on its page, gamma)
PLATES = {
    "sleeper": ("Dreams_of_Mana_Yood_Sushai", None, 1.0),
    "pact": ("The_Ship_of_Yoharneth", (0.018, 0.016, 0.982, 0.984), 1.0),
    "ward": ("Hish_Peg_na", None, 1.0),
    "painter": ("Ranorada", None, 1.0),
    "census": ("Mung_and_the_Beast_of_Mung", None, 0.9),
    "visitor": ("The_Lean_High_House_Of_The_Gnoles", (0.02, 0.016, 0.98, 0.984), 1.05),
    "alignment": ("It_Peg_na", None, 1.0),
    "tide": ("Slid_Peg_na", None, 1.0),
    "lost": ("Page_182_The_Sword_of_Welleran", (0.02, 0.01, 0.98, 0.985), 1.25),
    "raid": ("Page_34_The_Sword_of_Welleran", (0.012, 0.13, 0.985, 0.985), 1.35),
    "inquiry": ("Page_140_The_Sword_of_Welleran", (0.012, 0.01, 0.985, 0.985), 1.35),
    "lodge": ("Page_112_The_Sword_of_Welleran", (0.07, 0.5, 0.995, 0.975), 1.35),
}
SMALL = {"raid", "inquiry", "lodge", "vale"}

def plate_box(grey):
    """The plate is the large rectangle darker than its page; find where the page colour ends."""
    h, w = grey.shape
    paper = np.median(grey[int(h * .06):int(h * .12), int(w * .3):int(w * .7)])
    dark = grey < paper - 14
    cols = np.where(dark[int(h * .3):int(h * .65)].mean(0) > .45)[0]
    rows = np.where(dark[:, int(w * .3):int(w * .7)].mean(1) > .45)[0]
    cols = cols[(cols > w * .1) & (cols < w * .9)]
    rows = rows[(rows > h * .1) & (rows < h * .85)]
    inset = 6
    return cols.min() + inset, rows.min() + inset, cols.max() - inset, rows.max() - inset

def cuts(at, tone, pitch):
    """An engraver's tone: parallel cuts that swell with it. `at` runs across them, in pixels."""
    across = np.abs(at / pitch - np.round(at / pitch)) * pitch      # distance to the middle of the nearest cut
    return np.clip(tone * pitch * .56 - across + .5, 0, 1) * (tone > .05)

def watch():
    """A pocket watch stopped by a blow, on a night cut in long strokes: the inspector's seal."""
    w, h, k = 768, 1008, 3
    yy, xx = np.mgrid[0:h, 0:w].astype(float)
    cx, cy, r = 384., 590., 262.
    d, a = np.hypot(xx - cx, yy - cy), np.arctan2(yy - cy, xx - cx)
    light = np.clip((-(xx - cx) - (yy - cy)) / (r * 1.5), -1, 1)       # the lamp stands to the upper left

    def drawn(paint):
        big = Image.new("L", (w * k, h * k), 0)
        paint(ImageDraw.Draw(big))
        return np.asarray(big.resize((w, h), Image.LANCZOS), float) / 255
    def polar(angle, radius):
        t = np.radians(angle - 90)
        return (cx + np.cos(t) * radius) * k, (cy + np.sin(t) * radius) * k

    # The night: strokes that bend round the case, thin near the lamp's halo, crossed in the corners.
    bend = 26 * np.exp(-((d - r) / 120) ** 2) * np.sin(a)
    halo = np.clip((d - r) / 330, 0, 1)
    night = np.clip(.40 + .5 * halo - .30 * np.clip(light, 0, 1) * (1 - halo), 0, .93)
    ink = np.maximum(cuts(yy + bend, night, 8.), cuts((xx + yy) * .7071, np.clip(night - .62, 0, 1) * 1.5, 9.))
    # What it throws on the desk.
    fallen = np.hypot(xx - cx - 30, yy - cy - 34) < r + 12
    ink = np.maximum(ink, fallen * np.maximum(cuts(yy + bend, np.full_like(d, .95), 8.), cuts((xx - yy) * .7071, np.full_like(d, .8), 9.)))

    # Bow, crown and chain.
    def ring(x, y, rx, ry, thick, lit=.35):
        nonlocal ink
        e = np.abs(np.hypot((xx - x) / rx, (yy - y) / ry) - 1) * min(rx, ry)
        side = np.clip(.5 + ((xx - x) / rx + (yy - y) / ry) * .5, 0, 1)
        body = np.clip(thick - e + .5, 0, 1)
        edge = np.clip(1.6 - np.abs(e - thick), 0, 1)
        ink = ink * (1 - np.clip(thick + 2.5 - e + .5, 0, 1)) + np.maximum(edge, body * cuts(e, np.clip(side - lit, 0, 1), 4.5))
    chain = [(384, 226), (424, 176), (474, 134), (530, 104), (590, 88), (650, 84), (710, 92), (770, 108)]
    for i, (x, y) in enumerate(chain[1:]):
        ring(x, y, 31 if i % 2 else 20, 15 if i % 2 else 22, 6)
    ring(384, 250, 50, 56, 9)
    stem = (np.abs(xx - cx) < 34 - np.abs(yy - 312) * .12) & (np.abs(yy - 312) < 24)
    ink = np.where((np.abs(xx - cx) < 38) & (np.abs(yy - 312) < 28), 1, ink)
    ink = np.where(stem, cuts(xx, np.clip(.32 + (xx - cx) / 80, .12, .9), 7.), ink)

    # The case: two turned rings, cut round and round.
    for outer, inner, turn in ((r, r - 24, 1), (r - 26, r - 40, -1)):
        band = (d < outer) & (d >= inner)
        slope = np.clip(.42 - .52 * light * turn, .04, .95)
        ink = np.where(band, cuts(d, slope, 5.2), ink)
    for at in (r + 1, r - 25, r - 41):
        ink = np.maximum(ink, np.clip(2.4 - np.abs(d - at), 0, 1))
    face = d < r - 42
    ink = np.where(face, cuts((xx - yy) * .7071, np.clip(-light - .28, 0, .5) + .5 * np.clip((d - r + 66) / 26, 0, 1) * (light > .1), 7.), ink)

    # The dial. It stopped at twenty-five past three, by the tide.
    font = ImageFont.truetype(str(OUT.parent.parent / "Fonts/OldStandard-Bold.ttf"), 50 * k)
    small = ImageFont.truetype(str(OUT.parent.parent / "Fonts/OldStandard-Bold.ttf"), 17 * k)
    def dial(p):
        for m in range(60):
            p.line((polar(m * 6, 214), polar(m * 6, 202 if m % 5 else 196)), fill=255, width=k * (6 if m % 5 == 0 else 2))
        for radius in (215, 201):
            x0, y0 = (cx - radius) * k, (cy - radius) * k
            p.ellipse((x0, y0, x0 + 2 * radius * k, y0 + 2 * radius * k), outline=255, width=int(1.6 * k))
        x0, y0 = polar(180, 94)
        for radius in (42, 38):
            p.ellipse((x0 - radius * k, y0 - radius * k, x0 + radius * k, y0 + radius * k), outline=255, width=int(1.4 * k))
        for m in range(12):
            t = np.radians(m * 30)
            p.line((x0 + np.cos(t) * 38 * k, y0 + np.sin(t) * 38 * k, x0 + np.cos(t) * 31 * k, y0 + np.sin(t) * 31 * k), fill=255, width=2 * k)
        p.line((x0 - 6 * k, y0 + 12 * k, x0 + 12 * k, y0 - 26 * k), fill=255, width=2 * k)
        p.text((cx * k, (cy - 82) * k), "LONDON", font=small, fill=255, anchor="mm")
    ink = np.where(face, np.maximum(ink, drawn(dial)), ink)
    for n, numeral in enumerate("XII I II III IIII V VI VII VIII IX X XI".split()):
        if n == 6:
            continue        # the small seconds stand there
        tile = Image.new("L", (240 * k, 90 * k), 0)
        ImageDraw.Draw(tile).text((120 * k, 45 * k), numeral, font=font, fill=255, anchor="mm")
        tile = tile.rotate(-n * 30, expand=True, resample=Image.BICUBIC)
        sheet = Image.new("L", (w * k, h * k), 0)
        x, y = polar(n * 30, 168)
        sheet.paste(tile, (int(x - tile.width / 2), int(y - tile.height / 2)))
        ink = np.maximum(ink, np.asarray(sheet.resize((w, h), Image.LANCZOS), float) / 255 * face)
    def hands(p):
        for angle, length, wide in ((102.5, 104, 11), (150, 172, 8)):
            tip, tail = polar(angle, length), polar(angle + 180, 34)
            left, right = polar(angle - 90, 1), polar(angle + 90, 1)
            mid = polar(angle, length * .62)
            ox, oy = (right[0] - left[0]) / 2 * wide, (right[1] - left[1]) / 2 * wide
            p.polygon([tail, (mid[0] + ox, mid[1] + oy), tip, (mid[0] - ox, mid[1] - oy)], fill=255)
        p.ellipse((cx * k - 13 * k, cy * k - 13 * k, cx * k + 13 * k, cy * k + 13 * k), fill=255)
    ink = np.maximum(ink, drawn(hands))
    ink = np.minimum(ink, 1 - np.clip(4.5 - d, 0, 1))

    # The blow landed low on the right: a star of white cuts, each with its shadow, and one lost splinter.
    rng = np.random.default_rng(1925)
    hit = np.array([cx + 92, cy + 70])
    def cracks(shift):
        def paint(p):
            r2 = np.random.default_rng(1925)
            for i in range(11):
                angle, at = i * 2 * np.pi / 11 + r2.normal(0, .16), hit.copy()
                for step in range(8):
                    to = at + np.array([np.cos(angle), np.sin(angle)]) * r2.uniform(22, 52)
                    p.line(tuple(np.r_[at + shift, to + shift] * k), fill=255, width=max(2, int(k * (4.2 - step * .5))))
                    at, angle = to, angle + r2.normal(0, .24)
                    if step > 2 and r2.random() < .3:
                        break
            for radius in (26, 58):
                points = [tuple((hit + shift + np.array([np.cos(t), np.sin(t)]) * radius * r2.uniform(.8, 1.2)) * k) for t in np.linspace(0, 5.2, 9)]
                p.line(points, fill=255, width=int(2.2 * k))
        return paint
    inside = d < r - 43
    ink = np.where(inside, np.maximum(ink, drawn(cracks(np.array([2.6, 2.6])))), ink)
    ink = np.where(inside, ink * (1 - drawn(cracks(np.array([0., 0.])))), ink)
    splinter = drawn(lambda p: p.polygon([tuple((hit + v) * k) for v in np.array([[-4, -6], [34, -20], [46, 14], [12, 30]])], fill=255))
    ink = ink * (1 - splinter) + splinter * np.maximum(cuts(yy, np.full_like(d, .72), 6.), cuts(xx, np.full_like(d, .5), 6.))
    # A plate is wiped by hand: the ink is never quite even.
    wipe = np.asarray(Image.fromarray((rng.random((14, 11)) * 255).astype("uint8")).resize((w, h), Image.BICUBIC), float) / 255
    return Image.fromarray((np.clip(ink, 0, 1) * (.88 + .12 * wipe) * 255).astype("uint8"))

def write(name, ink, source):
    target = OUT / f"{name}.bytes"
    ink.save(target, "JPEG", quality=62 if name in SMALL else 80, optimize=True)
    print(name, source, ink.size, target.stat().st_size // 1024, "KB")

def main(scans, only):
    OUT.mkdir(parents=True, exist_ok=True)
    if not only or "vale" in only:
        ink = watch()
        write("vale", ink.resize((FILED, round(ink.height * FILED / ink.width)), Image.LANCZOS), "engraved here")
    for name, (stem, box, gamma) in PLATES.items():
        if only and name not in only:
            continue
        width = FILED if name in SMALL else WIDTH
        path = next(p for p in pathlib.Path(scans).rglob(stem + ".*"))
        image = Image.open(path)
        if image.mode in ("RGBA", "LA", "P"):
            image = image.convert("RGBA")
            page = Image.new("RGBA", image.size, "white")
            page.alpha_composite(image)
            image = page
        image = image.convert("L")
        w, h = image.size
        box = plate_box(np.asarray(image, float)) if box is None else (box[0] * w, box[1] * h, box[2] * w, box[3] * h)
        image = image.crop(tuple(int(v) for v in box))
        image = image.resize((width, round(image.height * width / image.width)), Image.LANCZOS)
        grey = np.asarray(image, float)
        lo, hi = np.percentile(grey, (1.5, 98.5))
        ink = 1 - np.clip((grey - lo) / (hi - lo), 0, 1) ** gamma
        out = Image.fromarray((ink * 255).astype("uint8")).filter(ImageFilter.UnsharpMask(1.2, 60, 2))
        write(name, out, path.name)

main(sys.argv[1], sys.argv[2:])
