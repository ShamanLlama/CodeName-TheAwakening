#!/usr/bin/env python3
"""Bakes the interface materials (wood, brass, paper, folder), the cover, the sea chart and the victory plate.

Original procedural art; no source images. The coastlines come from the game's own
earth_regions.json (Natural Earth, public domain). Needs numpy and Pillow:
    python3 scripts/build-ui-art.py            # everything
    python3 scripts/build-ui-art.py cover      # one piece
Light always falls from the upper left, so highlights sit on top-left edges and shadows run right.
"""
import json, pathlib, sys, uuid
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = pathlib.Path(__file__).resolve().parent.parent / "unity/Assets/Awakening"
OUT = ROOT / "Resources/UI/Art"
rng = np.random.default_rng(1908)


def noise(h, w, fy, fx, seed, octaves=4, fall=.5):
    """Value noise that repeats over the tile: fy × fx cells across the picture."""
    r = np.random.default_rng(seed)
    total, amp, norm = np.zeros((h, w)), 1.0, 0.0
    for o in range(octaves):
        cy, cx = max(1, int(fy * 2 ** o)), max(1, int(fx * 2 ** o))
        grid = r.random((cy, cx))
        y, x = np.arange(h) * cy / h, np.arange(w) * cx / w
        iy, ix = y.astype(int), x.astype(int)
        ty, tx = y - iy, x - ix
        ty, tx = (ty * ty * (3 - 2 * ty))[:, None], (tx * tx * (3 - 2 * tx))[None, :]
        a, b = grid[iy % cy][:, ix % cx], grid[iy % cy][:, (ix + 1) % cx]
        c, d = grid[(iy + 1) % cy][:, ix % cx], grid[(iy + 1) % cy][:, (ix + 1) % cx]
        total += amp * ((a * (1 - tx) + b * tx) * (1 - ty) + (c * (1 - tx) + d * tx) * ty)
        norm += amp
        amp *= fall
    return total / norm


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def mix(a, b, t):
    t = np.asarray(t)[..., None]
    return np.asarray(a, float) * (1 - t) + np.asarray(b, float) * t


def blur(a, radius):
    return np.asarray(Image.fromarray(np.uint8(np.clip(a, 0, 1) * 255)).filter(ImageFilter.GaussianBlur(radius)), float) / 255


def over(top, ta, base, ba):
    """Composites straight-alpha colour over straight-alpha colour."""
    a = ta + ba * (1 - ta)
    safe = np.where(a > 0, a, 1)[..., None]
    return (top * ta[..., None] + base * (ba * (1 - ta))[..., None]) / safe, a


def save(name, rgb, alpha=None, wrap="clamp", quality=1):
    OUT.mkdir(parents=True, exist_ok=True)
    data = np.uint8(np.clip(rgb, 0, 255))
    path = OUT / name
    if alpha is not None:
        data = np.dstack([data, np.uint8(np.clip(alpha, 0, 1) * 255)])
    image = Image.fromarray(data)
    image.save(path, **({"quality": 90, "subsampling": 0} if name.endswith("jpg") else {"optimize": True}))
    meta(path, wrap, alpha is not None, quality)
    print(f"{name}: {image.size[0]}x{image.size[1]}, {path.stat().st_size // 1024} KB")


def meta(path, wrap, alpha, quality):
    """Import settings: no power-of-two resampling. Keeps the GUID of an existing file."""
    target = path.with_name(path.name + ".meta")
    guid = uuid.uuid5(uuid.NAMESPACE_URL, "awakening/ui-art/" + path.name).hex
    mode = 0 if wrap == "repeat" else 1
    target.write_text(f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
  isReadable: 0
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: {mode}
    wrapV: {mode}
    wrapW: {mode}
  nPOTScale: 0
  alphaUsage: {1 if alpha else 0}
  alphaIsTransparency: {1 if alpha else 0}
  textureType: 0
  textureShape: 1
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: {quality}
    compressionQuality: 50
""")


# --- Desk: walnut board, brass moulding, leather blotter ----------------------------------------

def wood():
    h, w = 256, 1024
    y = np.arange(h)[:, None] / h
    warp = noise(h, w, 2, 3, 11, 3) * .55 + noise(h, w, 4, 1, 12, 2) * .5
    figure = .5 + .5 * np.sin((y * 9 + warp * 5.5) * 2 * np.pi)
    # Growth rings: slow light bands that close into a sharp dark line.
    rings = figure ** 2.2
    fibre = noise(h, w, 128, 10, 13, 2)
    pores = smooth(.70, .84, noise(h, w, 128, 22, 14, 1)) * smooth(.35, .75, noise(h, w, 6, 8, 15, 2))
    tone = .30 + .34 * rings + .30 * (fibre - .5) + .30 * (noise(h, w, 2, 4, 16, 3) - .5)
    rgb = mix((22, 14, 11), (72, 46, 29), np.clip(tone, 0, 1))
    rgb = mix(rgb, (13, 8, 7), pores * .75)
    # Handling: fine pale scratches and a rubbed bloom.
    marks = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(marks)
    for _ in range(26):
        x0, y0, n = rng.integers(0, w), rng.integers(6, h - 6), rng.integers(18, 110)
        slope = rng.normal(0, .12)
        d.line((x0, y0, x0 + n, y0 + n * slope), fill=int(rng.integers(30, 90)), width=1)
    rgb = mix(rgb, (150, 112, 74), np.asarray(marks, float) / 255 * .35)
    save("wood.png", rgb, wrap="repeat")


def rail():
    """A half-round brass moulding, 12 units high, with a slotted screw in each length."""
    h, w = 12, 512
    y = (np.arange(h)[:, None] + .5) / h
    # Quirk, bead, fillet: the profile as brightness.
    profile = np.interp(y[:, 0], [0, .08, .12, .30, .50, .72, .80, .86, 1], [.18, .20, .95, 1.0, .66, .34, .20, .62, .16])[:, None]
    wear = noise(h, w, 2, 26, 21, 4)
    stain = smooth(.52, .80, noise(h, w, 1, 14, 22, 3))
    tone = profile * (.80 + .36 * (wear - .5)) + .10 * (noise(h, w, 12, 90, 23, 1) - .5)
    rgb = mix((38, 25, 14), (214, 171, 103), np.clip(tone, 0, 1))
    rgb = mix(rgb, np.array((60, 66, 52)) * (profile[..., None] * .8 + .35), stain * .55)  # verdigris in the hollows
    big = Image.new("RGBA", (w * 4, h * 4), (0, 0, 0, 0))
    d = ImageDraw.Draw(big)
    for cx in (256,):
        c, m = cx * 4, 22
        d.ellipse((c - 21, m - 19, c + 21, m + 21), fill=(24, 15, 9, 220))
        d.ellipse((c - 18, m - 18, c + 18, m + 17), fill=(170, 131, 76, 255))
        d.ellipse((c - 16, m - 17, c + 8, m + 6), fill=(209, 169, 106, 255))
        d.line((c - 13, m + 7, c + 13, m - 8), fill=(36, 23, 12, 255), width=5)
    screw = np.asarray(big.resize((w, h), Image.LANCZOS), float)
    rgb = rgb * (1 - screw[..., 3:] / 255) + screw[..., :3] * screw[..., 3:] / 255
    save("rail.png", rgb, wrap="repeat")


def blotter():
    """The desk's leather skiver: pebbled grain as light and shade over the desk colour."""
    n = 256
    grain = noise(n, n, 44, 44, 31, 2, .6)
    gy, gx = np.gradient(blur(np.pad(grain, 8, mode="wrap"), 1.0)[8:-8, 8:-8])
    relief = -(gx + gy) * 9
    relief += (noise(n, n, 3, 3, 32, 3) - .5) * .5
    light = np.clip(relief, 0, 1) * .34
    dark = np.clip(-relief, 0, 1) * .55
    rgb = np.where((light > dark)[..., None], (120, 168, 166), (0, 5, 8))
    save("blotter.png", rgb, np.maximum(light, dark) * .55, wrap="repeat")


# --- Paper on the desk --------------------------------------------------------------------------

def card(size, margin, rough, tear, shadow, toast, seed, light=True):
    """
    The edge of a sheet as a nine-slice with a hollow middle: cast shadow and paper fringe outside
    the sheet, browned rim inside it. `margin` units of the picture lie outside the sheet.
    """
    n = size
    yy, xx = np.mgrid[0:n, 0:n] + .5
    # Distance inside the sheet, positive inwards.
    left, right, top, bottom = xx - margin, n - margin - xx, yy - margin, n - margin - yy
    def wander(axis, k):
        # A cut edge drifts slowly; a torn one also has teeth. One value per unit along the edge.
        line = (noise(1, n, 1, 9, seed + k, 3) - .5) * 2 * rough + (noise(1, n, 1, 70, seed + k + 9, 2) - .5) * 2 * tear
        return np.broadcast_to(line, (n, n)) if axis == "x" else np.broadcast_to(line.T, (n, n))
    out = rough + tear
    inside = np.minimum(np.minimum(left + out * .55 + wander("y", 1), right + out * .55 + wander("y", 2)),
                        np.minimum(top + out * .55 + wander("x", 3), bottom + out * .55 + wander("x", 4)))
    body = np.clip(inside + .5, 0, 1)
    straight = np.minimum(np.minimum(left, right), np.minimum(top, bottom))
    # Shadow: tight where the sheet touches the desk, wide and soft to the lower right.
    dx, dy, soft, deep = shadow
    def cast(ox, oy, r, a):
        return blur(np.roll(np.roll(body, oy, 0), ox, 1), r) * a
    shade = 1 - (1 - cast(dx, dy, soft, deep)) * (1 - cast(1, 2, 2.2, deep * .85))
    # The fringe is old paper, darker at its very edge; inside the sheet only a browned rim remains.
    fleck = noise(n, n, 60, 60, seed + 20, 2) - .5
    fibre = mix((214, 196, 154), (150, 118, 76), np.clip(1 - inside / 3.2, 0, 1) * .8)
    fibre = fibre * (1 + fleck[..., None] * .22)
    fringe = body * (straight < .75)
    # Browning varies in small patches: a broad drift would repeat with every tile and be seen.
    uneven = noise(n, n, 20, 20, seed + 21, 2)
    rim = np.clip(1 - straight / (toast[0] * (.75 + .5 * uneven)), 0, 1) ** 1.8 * toast[1] * (straight >= .75)
    rim_rgb = np.broadcast_to(np.array((104, 66, 26), float), (n, n, 3))
    rgb, a = over(fibre, fringe, np.zeros((n, n, 3)) + (4, 7, 9), shade * (straight < .75))
    rgb, a = over(rim_rgb, rim, rgb, a)
    if light:
        # The lamp catches the upper and left cut edges.
        lit = np.clip(1.6 - np.minimum(np.abs(left - 1.5), 9), 0, 1) * (top > 0) * (bottom > 0)
        lit = np.maximum(lit, np.clip(1.6 - np.minimum(np.abs(top - 1.5), 9), 0, 1) * (left > 0) * (right > 0)) * .55
        rgb, a = over(np.zeros((n, n, 3)) + (255, 247, 222), lit, rgb, a)
    return rgb, a


def seamless(rgb, a, edge, fade):
    """
    Lets the middle of each side of a nine-slice repeat. Its end runs into what comes before its start, and
    the far corner opens as the middle does, so neither the joins between tiles nor the last one show.
    """
    out = np.concatenate([np.broadcast_to(rgb, a.shape + (3,)) * a[..., None], a[..., None] * 255], 2)
    for axis in (0, 1):
        n = out.shape[axis]
        out = np.moveaxis(out, axis, 0).copy()
        k = np.linspace(0, 1, fade)[:, None, None]
        out[n - edge:n - edge + fade] = out[edge:edge + fade] * (1 - k) + out[n - edge:n - edge + fade] * k
        out[n - edge - fade:n - edge] = out[n - edge - fade:n - edge] * (1 - k) + out[edge - fade:edge] * k
        out = np.moveaxis(out, 0, axis)
    a = out[..., 3] / 255
    return out[..., :3] / np.maximum(a, 1e-6)[..., None], a


def paper():
    save("sheet.png", *seamless(*card(320, 40, 1.6, 1.5, (9, 13, 11, .62), (30, .34), 41), 100, 50))
    save("slip.png", *seamless(*card(96, 12, .5, .35, (2, 3, 3, .42), (12, .17), 61), 32, 16))


def clipping():
    """A newspaper cutting, whole: fill, cut edge and shadow lie inside the control's own box."""
    w, h, m = 192, 64, 6
    yy, xx = np.mgrid[0:h, 0:w] + .5
    def edge(n, k, amount):
        return (noise(1, n, 1, 7, 70 + k, 3)[0] - .5) * amount
    inside = np.minimum(np.minimum(xx - 2 + edge(h, 1, 2)[:, None], w - m - xx + edge(h, 2, 3)[:, None]),
                        np.minimum(yy - 2 + edge(w, 3, 2)[None, :], h - m - yy + edge(w, 4, 3)[None, :]))
    body = np.clip(inside + .5, 0, 1)
    shade = np.maximum(blur(np.roll(np.roll(body, 3, 0), 3, 1), 2.4) * .6, blur(np.roll(body, 1, 0), 1) * .5)
    tone = (noise(h, w, 32, 48, 75, 3) - .5) * .13 + (noise(h, w, 2, 4, 76, 2) - .5) * .07
    # Show-through: the ghost of set lines on the back of newsprint.
    ghost = (np.sin(yy * 2 * np.pi / 5.33) > .1) * (noise(h, w, 12, 60, 77, 1) > .42) * .022
    rgb = np.array((226, 212, 176), float) * (1 + tone - ghost)[..., None]
    rgb = mix(rgb, (142, 104, 56), np.clip(1 - inside / 9, 0, 1) ** 2 * .5)
    out, a = over(rgb, body, np.zeros((h, w, 3)) + (3, 6, 8), shade)
    save("clipping.png", out, a)


def telegram():
    """Telegram strip edges: a perforated stub on the left, a clean cut elsewhere."""
    rgb, a = card(128, 14, .3, .2, (4, 6, 5, .6), (14, .20), 81)
    n = 128
    yy, xx = np.mgrid[0:n, 0:n] + .5
    pitch = 8
    hole = np.hypot(xx - 14, (yy % pitch) - pitch / 2)
    punched = np.clip(3.1 - hole, 0, 1) * (yy > 14) * (yy < n - 14)
    rgb, a = over(np.zeros((n, n, 3)) + (10, 20, 24), punched, rgb, a)
    save("telegram.png", rgb, a)


def folder():
    """
    The case file: a manila folder whose cover shows round the page. Hollow middle; the page's own
    colour fills it. 24 units lie outside the panel on the left only.
    """
    w, h, lip = 160, 256, 24
    yy, xx = np.mgrid[0:h, 0:w] + .5
    x = xx - lip                                       # 0 at the panel's left edge
    wob = (noise(1, h, 1, 6, 91, 3)[0] - .5)[:, None] * 2.4
    fold = 13                                          # manila outside the panel
    cover = np.clip(x + fold + wob + .5, 0, 1)
    fib = (noise(h, w, 128, 60, 92, 2) - .5) * .16 + (noise(h, w, 4, 3, 93, 3) - .5) * .16
    manila = np.array((186, 148, 92), float) * (1 + fib)[..., None]
    manila = mix(manila, (92, 62, 30), np.clip(1 - (x + fold + wob) / 5, 0, 1) ** 1.5 * .7)
    # Two scored creases along the spine.
    for at, k in ((-7.5, .5), (-4.5, .35)):
        manila = mix(manila, (70, 46, 22), np.clip(1.1 - np.abs(x - at), 0, 1) * k)
        manila = mix(manila, (236, 206, 150), np.clip(1 - np.abs(x - at - 1.2), 0, 1) * k)
    page = np.minimum(np.minimum(x - 5, w - lip - 5 - x), np.minimum(yy - 5, h - 5 - yy))
    page = page + (noise(h, 1, 40, 1, 94, 2) - .5) * 1.2
    leaf = np.clip(page + .5, 0, 1)
    solid = cover * (1 - leaf)
    contact = np.clip(1 - np.abs(page) / 4.5, 0, 1) ** 1.6 * (page < 0) * .55
    manila = mix(manila, (40, 24, 12), contact)
    rim = np.clip(1 - page / 20, 0, 1) ** 2 * .22 * leaf
    shade = np.clip(blur(np.pad(cover, ((0, 0), (12, 12)), mode="edge"), 6)[:, 12:-12], 0, 1) * (1 - cover) * .8
    rgb, a = over(manila, solid, np.zeros((h, w, 3)) + (3, 6, 8), shade)
    rgb, a = over(np.zeros((h, w, 3)) + (104, 66, 26), rim, rgb, a)
    save("folder.png", rgb, a)

    # The index tab, cut from the same card.
    W, H = 64, 60
    k = 4
    shape = Image.new("L", (W * k, H * k), 0)
    d = ImageDraw.Draw(shape)
    d.polygon([(W * k, 3 * k), (13 * k, 3 * k), (6 * k, 9 * k), (6 * k, 49 * k), (13 * k, 55 * k), (W * k, 55 * k)], fill=255)
    tab = np.asarray(shape.filter(ImageFilter.GaussianBlur(4)).resize((W, H), Image.LANCZOS), float) / 255
    tab = smooth(.3, .7, tab)
    card_rgb = np.array((190, 152, 95), float) * (1 + (noise(H, W, 30, 24, 95, 2) - .5) * .18)[..., None]
    inner = blur(tab, 2.2)
    card_rgb = mix(card_rgb, (92, 62, 30), np.clip(1 - inner, 0, 1) * 1.1)
    ty, tx = np.gradient(blur(tab, 1))
    card_rgb = mix(card_rgb, (244, 216, 160), np.clip(ty + tx, 0, 1) * .8)
    sh = blur(np.roll(np.roll(tab, 2, 0), -1, 1), 2.6) * .6
    rgb, a = over(card_rgb, tab, np.zeros((H, W, 3)) + (3, 6, 8), sh)
    save("tab.png", rgb, a)


# --- Things that can be pressed -----------------------------------------------------------------

def plate():
    """An engraved plate in neutral metal; the tint decides brass, verdigris or tarnish."""
    w, h, m = 128, 48, 3
    yy, xx = np.mgrid[0:h, 0:w] + .5
    def box(p):
        cx = np.minimum(xx - p, w - p - xx)
        cy = np.minimum(yy - p, h - p - yy)
        # Clipped corners, as on a drawer label.
        return np.minimum(np.minimum(cx, cy), (cx + cy - 5) / 1.414)
    d = box(m)
    body = np.clip(d + .5, 0, 1)
    brush = (noise(h, w, 48, 6, 101, 2) - .5) * .13 + (noise(h, w, 3, 5, 102, 3) - .5) * .16
    tone = .86 + brush + np.interp(yy, [0, h], [.09, -.10])
    gy, gx = np.gradient(blur(np.clip(d / 4, 0, 1), 1.0))
    tone += np.clip(gy + gx, 0, 1) * .85 - np.clip(-(gy + gx), 0, 1) * 1.1
    # An engraved line inside the edge.
    tone -= np.clip(1 - np.abs(d - 5.2) * 1.4, 0, 1) * .26
    tone += np.clip(1 - np.abs(d - 6.3) * 1.4, 0, 1) * .12
    tone -= np.clip(1 - d / 4, 0, 1) * smooth(.45, .8, noise(h, w, 6, 16, 103, 3)) * .35
    shade = blur(np.roll(np.roll(body, 2, 0), 1, 1), 1.8) * .75
    grey = np.repeat((np.clip(tone, 0, 1) * 255)[..., None], 3, 2)
    rgb, a = over(grey, body, np.zeros((h, w, 3)), shade)
    save("plate.png", rgb, a)


def key():
    """A dark inlaid key with a worn brass bezel, for controls set into the wood."""
    n, m = 64, 3
    yy, xx = np.mgrid[0:n, 0:n] + .5
    cx, cy = np.minimum(xx - m, n - m - xx), np.minimum(yy - m, n - m - yy)
    d = np.minimum(np.minimum(cx, cy), (cx + cy - 4) / 1.414)
    body = np.clip(d + .5, 0, 1)
    wear = noise(n, n, 6, 6, 111, 3)
    lit = np.interp(((xx + yy) / (2 * n)).ravel(), [0, 1], [1.15, .62]).reshape(n, n)
    bezel = np.array((188, 146, 84), float) * (lit * (.72 + .56 * wear))[..., None]
    face = np.array((25, 27, 26), float) * (1 + (noise(n, n, 32, 32, 112, 2) - .5) * .24 + np.interp(yy, [0, n], [.26, -.22]))[..., None]
    rgb = mix(face, bezel, np.clip(2.1 - d, 0, 1))
    rgb = mix(rgb, (6, 7, 7), np.clip(1 - np.abs(d - 2.7), 0, 1) * .8)
    shade = blur(np.roll(body, 2, 0), 1.6) * .7
    out, a = over(rgb, body, np.zeros((n, n, 3)), shade)
    save("key.png", out, a)


def press():
    """Letterpress relief for buttons printed on paper: a bite of light and shade, no fill."""
    n = 48
    yy, xx = np.mgrid[0:n, 0:n] + .5
    d = np.minimum(np.minimum(xx, n - xx), np.minimum(yy, n - yy))
    top_left = np.minimum(xx, yy) < np.minimum(n - xx, n - yy)
    lit = np.clip(2.4 - d, 0, 1) * top_left * .55
    dark = np.clip(1 - d / 5, 0, 1) ** 1.4 * (~top_left) * .30
    mottle = (noise(n, n, 16, 16, 121, 2) - .5)
    a = np.maximum(np.maximum(lit, dark), np.clip(np.abs(mottle) * .16, 0, 1))
    rgb = np.where((lit > dark)[..., None], (255, 250, 232), (58, 36, 14))
    save("press.png", rgb, a)


# --- The almanac rule ---------------------------------------------------------------------------

def brass(d, lit, seed):
    """Worn brass over a distance field that is 0 at the plate's edge; `lit` is the slope towards the lamp."""
    h, w = d.shape
    wear = (noise(h, w, 48, 5, seed, 2) - .5) * .20 + (noise(h, w, 3, 9, seed + 1, 3) - .5) * .30
    tone = np.clip(.60 + wear + lit, 0, 1)
    rgb = np.stack([np.interp(tone, [0, .35, .7, 1], c) for c in ((38, 128, 198, 250), (24, 86, 150, 226), (12, 40, 88, 166))], 2)
    return mix(rgb, (24, 14, 8), np.clip(1.6 - d, 0, 1) * .55)


def bezel(name, low):
    """
    The brass channel a paper strip slides in, hollow in the middle. Drawn at twice its size as a nine-slice:
    3 units of shadow, a lip of 4 (6 at the ends, `low` below, where the years are engraved) and 6 of shade.
    """
    s, w = 2, 256
    h = (3 + 4 + 20 + low + 3) * s
    yy, xx = np.mgrid[0:h, 0:w] + .5
    left, right, up, down = xx - 3 * s, w - 3 * s - xx, yy - 3 * s, h - 3 * s - yy
    d = np.minimum(np.minimum(left, right), np.minimum(up, down))
    d = np.minimum(d, (np.minimum(left, right) + np.minimum(up, down) - 6) / 1.414)
    hole = np.minimum(np.minimum(left - 6 * s, right - 6 * s), np.minimum(up - 4 * s, down - low * s))
    body = np.clip(d + .5, 0, 1) * np.clip(.5 - hole, 0, 1)
    band = np.minimum(d, -hole)
    relief = blur(np.clip(band / 5, 0, 1), 1.0)
    gy, gx = np.gradient(relief)
    lit = np.clip(gy + gx, 0, 1) * 1.9 - np.clip(-gy - gx, 0, 1) * 1.7
    metal = brass(band, lit, 131)
    # Under the lip the paper lies in shade, deepest towards the lamp.
    lip = np.clip(1 - np.minimum(up - 4 * s, (left - 6 * s) * 1.3) / (6 * s), 0, 1) ** 2 * .62
    lip = np.maximum(lip, np.clip(1 - np.minimum(right - 6 * s, down - low * s) / (2 * s), 0, 1) ** 2 * .42) * np.clip(hole + .5, 0, 1)
    cast = blur(np.roll(np.clip(d + .5, 0, 1), 2, 0), 3) * .8 * np.clip(.5 - d, 0, 1)
    shade = np.maximum(lip, cast)
    out, a = over(metal, body, np.zeros((h, w, 3)) + (20, 11, 5), shade)
    save(name, out, a)


def rule():
    bezel("rule.png", 18)
    bezel("rule_low.png", 4)


def boss():
    """The medallion the rite's rule runs into: a turned brass collar round black enamel. The eye is drawn by the game."""
    s, n = 2, 104
    yy, xx = np.mgrid[0:n, 0:n] + .5
    dx, dy = xx - n / 2 + 1, yy - n / 2 + 2
    r = np.hypot(dx, dy)
    a = np.arctan2(dy, dx)
    out = 22 * s
    d = out - r
    body = np.clip(d + .5, 0, 1)
    # Rope edge, hollow, fillet; then the enamel, domed.
    rope = (d < 4 * s)
    height = np.interp(d, [0, 2 * s, 4 * s, 4.6 * s, 6.4 * s, 7 * s], [0, 3.4, 1.2, .4, 2.2, .2])
    height = height + rope * 1.1 * np.sin(a * 44 + d * .9) * np.clip(d / 3, 0, 1)
    gy, gx = np.gradient(blur(np.clip(height / 5, 0, 1), .7))
    lit = .06 + np.clip(gy + gx, 0, 1) * 2.3 - np.clip(-gy - gx, 0, 1) * 1.9
    metal = brass(np.maximum(d, .2), lit, 151)
    enamel = np.array((10, 24, 29), float) * (1.05 + .5 * np.clip(-(dx + dy) / (out * 1.1), -1, 1))[..., None]
    inner = np.clip(r - (out - 7 * s) + .5, 0, 1)
    enamel = mix(enamel, (2, 5, 7), np.clip(1 - (out - 7 * s - r) / 7, 0, 1) ** 2 * .8)
    rgb = mix(enamel, metal, inner)
    shade = blur(np.roll(np.roll(body, 3, 0), 2, 1), 3) * .8
    rgb, alpha = over(rgb, body, np.zeros((n, n, 3)), shade)
    save("boss.png", rgb, alpha)


# --- Tags pinned to the chart -------------------------------------------------------------------

def tag(name, fill, rim, paper, seed):
    """
    A figure on the chart, at twice its size: an enamel label in a brass frame, or a slip of paper with
    a printed rule. One unit of shadow lies inside the picture, right and below.
    """
    h, w = 48, 64
    yy, xx = np.mgrid[0:h, 0:w] + .5
    cx, cy = np.minimum(xx - .5, w - 2.5 - xx), np.minimum(yy - .5, h - 3 - yy)
    if paper:
        # Cut by hand: the corners are nipped and no side is quite straight.
        cx = cx + (noise(1, h, 1, 8, seed, 2)[0] - .5)[:, None] * 1.7
        cy = cy + (noise(1, w, 1, 9, seed + 1, 2)[0] - .5)[None, :] * 1.5
    d = np.minimum(np.minimum(cx, cy), (cx + cy - (3.5 if paper else 5)) / 1.414)
    body = np.clip(d + .5, 0, 1)
    if paper:
        tone = (noise(h, w, 24, 30, seed + 2, 2) - .5) * .07
        rgb = np.array(fill, float) * (1 + tone)[..., None]
        rgb = mix(rgb, (120, 82, 38), np.clip(1 - d / 7, 0, 1) ** 1.6 * .42)
        line = np.clip(1.5 - np.abs(d - 5), 0, 1)
        rgb = mix(rgb, rim, line * (.80 + .3 * (noise(h, w, 20, 26, seed + 3, 1) - .5)))
        rgb = mix(rgb, (255, 250, 230), np.clip(1.3 - d, 0, 1) * (np.minimum(xx, yy) < 3) * .7)
    else:
        face = np.array(fill, float) * (1 + (noise(h, w, 24, 32, seed + 2, 2) - .5) * .14 + np.interp(yy, [0, h], [.16, -.14]))[..., None]
        gy, gx = np.gradient(blur(np.clip(np.minimum(d, 5.4 - d) / 2.4, 0, 1), .6))
        lit = np.clip(gy + gx, 0, 1) * 1.1 - np.clip(-gy - gx, 0, 1) * .9
        wear = 1 + (noise(h, w, 6, 9, seed + 3, 3) - .5) * .5
        frame = np.array(rim, float) * (np.clip(.84 + lit, .25, 1.3) * wear)[..., None]
        rgb = mix(face, frame, np.clip(4.6 - d, 0, 1))
        rgb = mix(rgb, (3, 8, 9), np.clip(1.4 - np.abs(d - 5.4), 0, 1) * .6)
    shade = np.clip(blur(np.roll(np.roll(body, 2, 0), 1, 1), 1.1), 0, 1) * .75
    out, a = over(rgb, body, np.zeros((h, w, 3)) + (3, 8, 10), shade)
    save(name, out, a)


def tags():
    brass_rim, tarnish = (224, 182, 112), (118, 158, 134)
    tag("tag_cell.png", (11, 52, 50), tarnish, False, 161)
    tag("tag_public.png", (10, 66, 56), brass_rim, False, 171)
    tag("tag_offer.png", (35, 24, 50), brass_rim, False, 181)
    tag("tag_locked.png", (205, 191, 157), (96, 84, 58), True, 191)
    tag("tag_threat.png", (246, 236, 207), (151, 47, 35), True, 201)
    tag("tag_madness.png", (240, 230, 206), (73, 56, 108), True, 211)


def runner():
    """The sliding cursor of the rule: a knurled brass thumb over an open frame with a hair line. Twice its size."""
    s, w, h = 2, 44, 112
    yy, xx = np.mgrid[0:h, 0:w] + .5
    cx = np.abs(xx - w / 2)
    thumb = np.minimum(8 * s - cx, np.minimum(yy - 2 * s, 9 * s - yy))                 # 16 × 7
    thumb = np.minimum(thumb, (8 * s - cx + yy - 2 * s - 5) / 1.414)
    foot = np.minimum(6.5 * s - cx, np.minimum(yy - (h - 7 * s), h - 3 * s - yy))      # 13 × 4
    rails = np.minimum(np.minimum(6.5 * s - cx, cx - 4.7 * s), np.minimum(yy - 8 * s, h - 5 * s - yy))
    d = np.maximum(np.maximum(thumb, foot), rails)
    body = np.clip(d + .5, 0, 1)
    gy, gx = np.gradient(blur(np.clip(d / 4, 0, 1), .8))
    lit = .22 + np.clip(gy + gx, 0, 1) * 1.7 - np.clip(-gy - gx, 0, 1) * 1.5
    lit += np.where(thumb > 1.5, np.where(np.floor((xx - w / 2) / 2.0) % 2 == 0, .26, -.34), 0)
    metal = brass(np.maximum(d, 1.2), lit, 141)
    hair = np.clip(1.3 - cx, 0, 1) * (yy > 8 * s) * (yy < h - 6 * s)
    rgb, a = over(metal, body, np.zeros((h, w, 3)) + (21, 14, 9), hair * .95)
    glass = np.clip(np.minimum(4.7 * s - cx, np.minimum(yy - 8 * s, h - 6 * s - yy)) + .5, 0, 1) * .16
    rgb, a = over(rgb, a, np.zeros((h, w, 3)) + (255, 244, 214), glass)
    shade = blur(np.roll(np.roll(np.maximum(body, 0), 3, 0), 3, 1), 2.6) * .75
    rgb, a = over(rgb, a, np.zeros((h, w, 3)), shade)
    save("runner.png", rgb, a)


# --- The sea chart ------------------------------------------------------------------------------

# Mountain crests as (half-width in map units, strength, lon, lat, lon, lat…), traced by hand from general geography.
RANGES = [
    # North America
    (7, .9, -153, 61.5, -149, 63, -145, 62.6, -141, 60.8, -137, 59.4, -133, 57),
    (8, 1, -128.5, 58.5, -124, 55, -120.5, 53, -116.5, 51, -114, 48.6, -112.5, 46, -110, 44, -109, 42.5),
    (8, .95, -107.5, 41.8, -106, 39.5, -106.3, 37.5, -105.4, 35.6),
    (4.5, .8, -125, 54, -122.6, 50.5, -121.4, 48, -121.8, 45, -122, 42.6, -120.4, 39.6, -118.5, 36.6),
    (3.5, .55, -117.5, 41, -115.5, 39, -114, 37.5),
    (6, .85, -108.5, 30, -107, 27, -105, 24, -103.6, 21.8),
    (4.5, .7, -101.4, 26.5, -100, 24.2, -98.6, 21.4, -97.2, 19.2),
    (4.2, .6, -85, 34.3, -82, 36.6, -79.6, 38.8, -77.3, 41, -74.4, 42.6, -71.6, 44.4),
    (4, .5, -129, 66.5, -131, 65, -128, 63.5, -126, 61.5),
    (5, .55, -45, 61.6, -43.5, 64.5, -37, 66.3, -31, 68.8, -26, 70.6),
    # Central and South America
    (3.4, .7, -92, 15.4, -89.6, 14.6, -86, 13, -83.6, 9.8),
    (6.5, 1, -75.6, 6.5, -76.6, 2.4, -78.4, -1.5, -78.8, -5.5, -76.6, -10, -73.6, -13.8, -70, -16.4),
    (8, 1, -69.4, -17, -67.6, -20.4, -67.4, -24, -69, -28, -70, -32.4),
    (5.5, .95, -70, -33, -70.9, -37, -71.4, -41, -72.4, -45.4, -73, -49.4, -72, -52),
    (3.4, .7, -73.2, 7.5, -71, 9),
    (4.2, .5, -42.2, -13, -43.4, -17.4, -44.6, -20.4, -47, -22.6, -49.4, -25.6),
    (3.6, .45, -64.6, 4.6, -61.4, 5, -58, 3.2),
    # Europe
    (3.6, 1, 5.9, 44.6, 7, 45.8, 9.4, 46.5, 12, 47, 14.6, 47.2),
    (2.4, .7, -1.4, 43, .8, 42.6, 2.6, 42.4),
    (2.4, .6, 9.4, 44.4, 12.2, 43.2, 14.2, 41.6, 16, 40),
    (3, .7, 14.8, 45, 17, 43.7, 19.6, 42.3, 21.4, 40),
    (3.2, .8, 18.6, 49.2, 21.4, 49.2, 24, 48.2, 25.6, 46.6, 24.2, 45.4, 22.6, 45.2),
    (4.8, .85, 7.2, 59.8, 8.4, 61.6, 12.4, 63.8, 14.8, 66, 18, 68.2, 21.6, 69.2),
    (2.2, .5, -4.6, 57.2, -5, 56.2),
    (2.4, .5, -5.6, 40.4, -3.4, 41, -2.6, 40.4),
    (2.8, .5, -3.2, 37.2, -1.6, 38),
    (3.6, .85, 64.4, 67.3, 62.8, 66.2, 60.6, 65, 59.4, 63, 59.2, 61, 59, 59, 59.4, 57, 58.8, 55, 58.8, 53),
    # Africa
    (4, .85, -9, 30.6, -6.6, 31.8, -3.6, 33.4, .6, 34.4, 5, 35.4, 8.4, 35.8),
    (5.4, .9, 39.4, 14.4, 38.8, 12, 38.4, 9.6, 36.8, 7),
    (3.6, .7, 41.6, 9.4, 40, 8, 38.6, 6.4),
    (4, .75, 30, 1.6, 29.4, -1.6, 29.4, -4.6, 31, -7.8, 34.2, -10, 35, -14),
    (3.6, .65, 36, 1.6, 36.8, -1.6, 36.6, -4.6, 36.4, -7.6),
    (4, .75, 30.6, -25, 29.4, -28.2, 28, -30.4, 24.6, -32),
    (2.8, .5, 19.4, -33, 22.6, -33.3),
    (3.4, .55, 5.6, 23.6, 7.6, 22.6),
    (3.6, .6, 16.6, 21.4, 18.6, 19.6),
    (3, .55, 9.8, 5.4, 12.6, 7, 13.6, 9),
    (3, .5, 14.6, -9.6, 15, -12.8, 14.6, -15.4),
    (3, .55, 48.4, -15.4, 47.4, -18.8, 46.8, -22),
    # West Asia
    (3.6, .95, 39.4, 43.9, 42.6, 43.2, 45.4, 42.5, 48, 41.3),
    (3.4, .75, 30.6, 37.2, 34.4, 37.2, 37.4, 38.2, 40.6, 39.2, 43.6, 39),
    (2.6, .55, 33, 41.3, 37, 40.6, 41, 40.7),
    (5, .95, 44.4, 37, 46.6, 35, 49, 32.6, 51.6, 30.4, 54.6, 28.4),
    (3, .75, 49, 37.3, 51.6, 36, 54.6, 36.6, 58, 37.2),
    (4, .65, 37.4, 25.6, 39.8, 22, 42, 18.6, 44, 14.8),
    (2.4, .55, 56.2, 25.4, 57.4, 23.4, 59, 22.8),
    # South Asia
    (5.5, 1, 73.2, 35.2, 76.4, 33.4, 79.4, 31, 83, 29, 87, 28, 91, 28.1, 95, 29.2),
    (4.4, .9, 66, 34.6, 69.4, 35.4, 72, 36.6),
    (3, .7, 66.6, 26.6, 67.6, 29, 69.6, 31.6),
    (2.8, .6, 73.8, 19.4, 74.4, 16, 75.4, 13, 77, 9.8),
    (2.4, .4, 79.4, 14.6, 79.8, 17, 83, 18.6),
    # East Asia
    (5, .95, 74, 38, 78, 36.2, 83, 35.8, 88, 36, 93, 35.8, 98, 34.8),
    (4.4, .8, 86, 32.2, 90, 32.8, 95, 32.4),
    (5, .95, 72.4, 41.4, 76, 42, 80.4, 42.4, 85, 43.2, 90, 43.4, 94, 43),
    (4.4, .85, 85, 49.6, 88.6, 48.4, 92.4, 46.6, 97, 45.2),
    (4.4, .75, 90, 52.4, 95, 52.6, 99.4, 51.8, 103, 51.6),
    (4.2, .65, 108, 52, 112, 53.6, 116, 55.4),
    (4.8, .75, 118, 56, 123, 56.4, 128, 55.8, 133, 57),
    (5.4, .8, 127.4, 69.6, 129.4, 66.6, 134, 63.6, 139, 62),
    (5, .75, 139.6, 68, 143, 65.6, 148, 63.6),
    (4.6, .65, 154, 62.6, 160, 63.6, 166, 65, 172, 66),
    (3, .75, 157, 52.8, 159.6, 55.8, 161, 58),
    (5, .85, 98.6, 33, 100, 30, 100.4, 27, 100.2, 25),
    (3.8, .65, 104, 33.8, 108, 33.8, 111.6, 33.4),
    (3.4, .6, 110.6, 35.4, 112.6, 38, 115.4, 40.6),
    (4, .65, 119, 45.4, 121, 48, 123, 50.8),
    (3, .55, 127, 41.6, 129.4, 43.4),
    (3, .55, 110, 26, 113.6, 25.2, 117, 27, 118.6, 28.6),
    (2.8, .6, 94, 25.4, 93.6, 22.4, 94.4, 19),
    (2.8, .6, 104, 20.4, 105.4, 18, 107.6, 15.4, 108.4, 12.6),
    (2.6, .75, 133, 34.8, 136, 35.6, 138.2, 36.4, 139.8, 38, 140.8, 40),
    (2.6, .75, 96.4, 4.4, 98.6, 2, 100.4, -.6, 102.4, -3.4, 104, -5),
    (2.6, .65, 117, 4.6, 115.4, 3, 114, 1.4),
    (2, .6, 107, -7, 110, -7.3, 113, -7.8),
    (2.2, .6, 120, -1.4, 120.4, -3, 119.8, 1),
    # Oceania
    (3.6, .95, 134.4, -3.4, 137.6, -4, 141, -5, 144, -5.9, 147, -8.2, 149, -9.6),
    (4.2, .85, 145.4, -17, 146.6, -20.4, 149.6, -24, 151.6, -28, 150.8, -31.6, 148.6, -35.6, 146.4, -37.2),
    (3.2, .5, 133.4, -23.6, 130.4, -23.8),
    (2.8, .45, 128.4, -17, 126.4, -16.4),
    (2.4, .9, 168, -44.8, 170.6, -43.4, 172.4, -42),
    (1.8, .6, 175.6, -39.2, 177.4, -38),
]


def project(lon, lat):
    """Natural Earth projection in map units, as Geo.Project."""
    lam, phi = np.radians(lon), np.radians(lat)
    p2 = phi * phi
    p4 = p2 * p2
    x = lam * (.8707 - .131979 * p2 + p4 * (-.013791 + p4 * (.003971 * p2 - .001529 * p4)))
    y = phi * (1.007226 + p2 * (.015085 + p4 * (-.044475 + .028874 * p2 - .005916 * p4)))
    return x * 182.8, -y * 182.8


def isolines(field, level, x0, y0, step):
    """Marching squares: the level curves of a grid as lists of map points."""
    f = field - level
    s = f > 0
    # A crossing on the edge to the right of a node, or below it.
    with np.errstate(divide="ignore", invalid="ignore"):
        tx, ty = f[:, :-1] / (f[:, :-1] - f[:, 1:]), f[:-1] / (f[:-1] - f[1:])
    h, w = f.shape
    links = {}
    def join(a, b):
        links.setdefault(a, []).append(b)
        links.setdefault(b, []).append(a)
    code = s[:-1, :-1] * 1 + s[:-1, 1:] * 2 + s[1:, 1:] * 4 + s[1:, :-1] * 8
    for y, x in zip(*np.nonzero((code > 0) & (code < 15))):
        c = code[y, x]
        top, right, bottom, left = (0, y, x), (1, y, x + 1), (0, y + 1, x), (1, y, x)
        if c in (5, 10):
            middle = f[y:y + 2, x:x + 2].sum() > 0
            if (c == 5) == middle:
                join(top, right), join(bottom, left)
            else:
                join(top, left), join(right, bottom)
        else:
            cut = [e for e, on in ((top, c in (1, 2, 6, 9, 13, 14)), (right, c in (2, 4, 3, 12, 11, 13)),
                                   (bottom, c in (4, 8, 6, 9, 7, 11)), (left, c in (1, 8, 3, 12, 7, 14))) if on]
            join(*cut)
    def at(e):
        k, y, x = e
        return (x0 + (x + (tx[y, x] if k == 0 else 0)) * step, y0 + (y + (ty[y, x] if k == 1 else 0)) * step)
    out, seen = [], set()
    for start in sorted(links, key=lambda e: len(links[e])):    # open ends first, then closed rings
        if start in seen:
            continue
        line, here = [], start
        while here is not None:
            seen.add(here)
            line.append(at(here))
            here = next((n for n in links[here] if n not in seen), None)
        if len(links[start]) == 2 and len(line) > 2:
            line.append(line[0])
        out.append(np.array(line))
    return out


def simplify(line, tolerance, longest):
    """Douglas–Peucker, then long runs are divided again so that a line can stop anywhere for lettering."""
    keep, stack = np.zeros(len(line), bool), [(0, len(line) - 1)]
    keep[0] = keep[-1] = True
    while stack:
        a, b = stack.pop()
        if b - a < 2:
            continue
        d, p = line[b] - line[a], line[a + 1:b] - line[a]
        n = np.hypot(*d)
        off = np.abs(d[0] * p[:, 1] - d[1] * p[:, 0]) / n if n > 1e-6 else np.hypot(p[:, 0], p[:, 1])
        k = int(np.argmax(off))
        if off[k] > tolerance:
            keep[a + 1 + k] = True
            stack += [(a, a + 1 + k), (a + 1 + k, b)]
    kept = line[keep]
    out = [kept[:1]]
    for a, b in zip(kept[:-1], kept[1:]):
        n = max(1, int(np.ceil(np.hypot(*(b - a)) / longest)))
        out.append(a + (b - a) * (np.arange(1, n + 1) / n)[:, None])
    return np.concatenate(out)


def runs(line, mask):
    """The stretches of a line where the mask holds."""
    cuts = np.flatnonzero(np.diff(np.r_[False, mask, False].astype(int)))
    return [line[a:b] for a, b in zip(cuts[::2], cuts[1::2]) if b - a > 2]


def reopen(line, mask):
    """A closed line starts again where the mask cuts it, so that its first point does not show as a gap."""
    if mask.all() or np.hypot(*(line[0] - line[-1])) > 1e-6:
        return line, mask
    k = int(np.argmin(mask))
    return np.concatenate([line[k:-1], line[:k + 1]]), np.concatenate([mask[k:-1], mask[:k + 1]])


def distance(land, reach):
    """Distance in cells from every cell to the nearest land, exact up to `reach`."""
    h, w = land.shape
    x = np.broadcast_to(np.arange(w, dtype=np.float32), (h, w))
    before = np.maximum.accumulate(np.where(land, x, -1e6), 1)
    after = np.minimum.accumulate(np.where(land, x, 1e6)[:, ::-1], 1)[:, ::-1]
    along = np.minimum(np.minimum(x - before, after - x), reach) ** 2
    best = along.copy()
    for k in range(1, reach):
        best[k:] = np.minimum(best[k:], along[:-k] + k * k)
        best[:-k] = np.minimum(best[:-k], along[k:] + k * k)
    return np.sqrt(np.minimum(best, reach * reach))


def chart():
    """
    The engraved lines of the strategy map, as coordinates so that they stay sharp at any zoom:
    water lines along the coast, isobaths for each stage of the awakening, mountain hachures and
    soundings. ChartPlate.cs reads this file. Map units are those of Geo.Project.
    """
    raw = json.loads((ROOT / "Resources/Data/earth_regions.json").read_text())
    rings = [np.array(project(np.array(r[0::2]), np.array(r[1::2]))).T for v in raw.values() for c in v for r in c["rings"]]
    every = np.concatenate(rings)
    # The frame often shows more sea than the world has: the lines run on past its edges.
    x0, y0 = every.min(0) - (190, 60)
    x1, y1 = every.max(0) + (190, 60)
    def area(r):
        return abs(np.sum(r[:, 0] * np.roll(r[:, 1], -1) - np.roll(r[:, 0], -1) * r[:, 1])) / 2
    def fill(cells, least=0):
        im = Image.new("L", (int((x1 - x0) * cells), int((y1 - y0) * cells)), 0)
        d = ImageDraw.Draw(im)
        for r in rings:
            if area(r) >= least:
                d.polygon([tuple(p) for p in (r - (x0, y0)) * cells - .5], fill=255, outline=255)
        return np.asarray(im) > 0
    def sample(grid, cells, p):
        q = np.clip(((p - (x0, y0)) * cells).astype(int), 0, np.array(grid.shape)[::-1] - 1)
        return grid[q[:, 1], q[:, 0]]
    def soften(a, r):
        im = Image.fromarray(np.float32(a))
        return np.asarray(im.resize((max(1, int(im.width / r)), max(1, int(im.height / r))), Image.BOX).resize(im.size, Image.BICUBIC))
    def wander(shape, cell, seed, octaves=2):
        return noise(*shape, shape[0] / cell, shape[1] / cell, seed, octaves) - .5

    # Water lines: the engraver follows the shore more loosely with every pass.
    FINE = 2
    near_all, near = distance(fill(FINE), 34) / FINE, distance(fill(FINE, 8), 34) / FINE
    water = []
    for k, at in enumerate((1.7, 3.7, 6.2, 9.3)):
        d = near_all if k < 2 else near
        loose = soften(d, 1 + k * 1.6) + wander(d.shape, 26, 300 + k) * (0, .5, 1.1, 2)[k]
        for line in isolines(loose, at, x0 + .25, y0 + .25, 1 / FINE):
            if len(line) > 8:
                water.append((k, simplify(line, .10, 6)))

    # The sea floor. Shelves follow the land; the trench at R'lyeh deepens and bends them all to itself.
    STEP = 2
    w, h = int((x1 - x0) / STEP), int((y1 - y0) / STEP)
    gx, gy = np.meshgrid(x0 + (np.arange(w) + .5) * STEP, y0 + (np.arange(h) + .5) * STEP)
    far = np.asarray(Image.fromarray(np.float32(distance(fill(.5, 30), 150) * 2)).resize((w, h), Image.BICUBIC))
    shore = soften(far, 5)
    def ashore(p, start, full):
        """0 where a sea line meets the shelf of the coast, 1 in open water: the burin eases out before it lifts."""
        q = np.clip(((p - (x0, y0)) / STEP).astype(int), 0, (w - 1, h - 1))
        return smooth(start, full, np.maximum(sample(near, FINE, p), np.where(shore[q[:, 1], q[:, 0]] > 15, shore[q[:, 1], q[:, 0]], 0)))
    drift, fine = wander((h, w), 44, 311, 2), wander((h, w), 17, 312, 2)
    R = 56.0                                            # WorldMap.EyeWorld: the rose's radius
    ex, ey = project(-126.72, -47.15)
    ey -= R * 1.65
    turn = 2 * abs(project(180, -47)[0])
    states = []
    #            lid: half-width, height; trench: contours, reach, floor; shelves
    for stage, (half, tall, deep, reach, floor, shelf) in enumerate((
            (1.22, 1.18, 3.2, 70, 26, 1.0), (1.42, 1.18, 7.5, 120, 30, .95), (1.70, 1.20, 12, 190, 36, .85),
            (2.05, 1.24, 19, 330, 46, .66), (2.18, 1.27, 24, 430, 50, .50), (2.30, 1.30, 30, 560, 56, .34))):
        half, tall = half * R, tall * R
        r = (half * half + tall * tall) / (2 * tall)
        def lens(px, py):
            ux, uy = np.abs(px - ex), np.abs(py - ey)
            return np.where(uy * half > (r - tall) * (ux - half), np.hypot(ux, uy + r - tall) - r, np.hypot(ux - half, uy))
        # East of the date line the floor already leans towards the sleeper, who lies beyond the sheet.
        away = np.minimum(lens(gx, gy), np.maximum(lens(gx - turn, gy), 150))
        open_sea = np.clip(away / 90, 0, 1)
        height = shelf * 11 * np.log1p(shore / 58) + deep * np.log((reach + floor) / (np.clip(away, 0, None) + floor)) \
            + (drift * 3.4 + fine * .9) * open_sea * (.45 + .55 * shelf)
        lines = []
        for rank, level in enumerate(np.arange(np.ceil(height.min()), height.max())):
            for line in isolines(height, level + .37, x0 + STEP / 2, y0 + STEP / 2, STEP):
                line = simplify(line, .16, 6)
                for part in runs(*reopen(line, (sample(near, FINE, line) > 12.2) & (lens(*line.T) > 2.5))):
                    if np.hypot(*np.diff(part, axis=0).T).sum() > 16:
                        tone = np.exp(-np.clip(lens(*part.T), 0, None) / (22 + 14 * stage))
                        lines.append((rank % 2, part, (.37 + .63 * tone) * ashore(part, 12.2, 46)))
        # The lid itself: its rim, then cuts that run from corner to corner under the rose.
        u = np.sin(np.linspace(-np.pi / 2, np.pi / 2, 121))
        arc = np.sqrt(np.maximum(r * r - (u * half) ** 2, 0)) - (r - tall)
        for v in (1, .90, .78, .65, .51, .36, .20):
            for side in (-1, 1):
                lid = simplify(np.stack([ex + u * half, ey + side * v * arc], 1), .05, 6)
                for part in runs(lid, (np.hypot(lid[:, 0] - ex, lid[:, 1] - ey) > R * 1.0) & (sample(near, FINE, lid) > 3)):
                    lines.append((2, part, (.37 + .63 * (1.0 if v == 1 else .35 + .4 * v)) * ashore(part, 3, 26)))
        states.append(lines)

    # Relief as Lehmann drew it: crests and spurs raise a surface, and short cuts run straight down it from
    # one level to the next, crowded at the summit and heavier on the side away from the lamp.
    land = fill(FINE)
    inland = distance(~land, 8) / FINE
    r4 = np.random.default_rng(1908)
    peak = np.zeros(land.shape, np.float32)
    def raise_ridge(ridge, top, width):
        """Lifts the surface along a ridge whose height runs along `top`."""
        for (a, b), (ha, hb) in zip(zip(ridge[:-1], ridge[1:]), zip(top[:-1], top[1:])):
            i0, j0 = np.maximum(((np.minimum(a, b) - width - (x0, y0)) * FINE).astype(int), 0)
            i1, j1 = ((np.maximum(a, b) + width - (x0, y0)) * FINE).astype(int) + 1
            part = peak[j0:j1, i0:i1]
            px = x0 + (i0 + np.arange(part.shape[1]) + .5) / FINE - a[0]
            py = (y0 + (j0 + np.arange(part.shape[0]) + .5) / FINE - a[1])[:, None]
            d = b - a
            t = np.clip((px * d[0] + py * d[1]) / max(d @ d, 1e-6), 0, 1)
            np.maximum(part, ha + (hb - ha) * t - np.hypot(px - d[0] * t, py - d[1] * t) / width, out=part)
    for width, strength, *line in RANGES:
        width *= 1.85
        crest = np.array(project(np.array(line[0::2], float), np.array(line[1::2], float))).T
        run = np.r_[0, np.cumsum(np.hypot(*np.diff(crest, axis=0).T))]
        s = np.linspace(0, run[-1], max(6, int(run[-1])))
        crest = np.stack([np.interp(s, run, crest[:, k]) for k in (0, 1)], 1)
        for _ in range(6):                                                   # round the corners
            crest[1:-1] = (crest[:-2] + 2 * crest[1:-1] + crest[2:]) / 4
        t = np.gradient(crest, axis=0)
        t /= np.maximum(np.hypot(*t.T), 1e-6)[:, None]
        sway = sum(np.sin(s / k + r4.uniform(0, 7)) * a for k, a in ((6.1, .16), (2.7, .07)))
        crest = crest + np.stack([-t[:, 1], t[:, 0]], 1) * (sway * width)[:, None]
        top = strength * np.minimum(1, .35 + 3 * np.minimum(s, s[-1] - s) / s[-1]) * (.86 + .14 * np.sin(s / 3.1 + r4.uniform(0, 7)))
        raise_ridge(crest, top, width)
        at, side = r4.uniform(1, 4), 1
        while at < s[-1] - 1:
            k = min(int(at), len(crest) - 1)
            lean = r4.uniform(.8, 1.3) * side
            ahead = np.array([t[k, 0] * np.cos(lean) - t[k, 1] * np.sin(lean), t[k, 0] * np.sin(lean) + t[k, 1] * np.cos(lean)])
            f = np.linspace(0, 1, 5)[:, None]
            spur = crest[k] + (ahead * f + np.array((-ahead[1], ahead[0])) * r4.normal(0, .2) * f * f) * width * r4.uniform(.7, 1.05)
            raise_ridge(spur, top[k] * np.linspace(.92, .30, 5), width * .62)
            at += width * r4.uniform(.45, .75)
            side = -side
    peak = soften(peak, 1.5)
    down_y, down_x = np.gradient(-peak)
    steep = np.maximum(np.hypot(down_x, down_y), 1e-5)
    down_x, down_y = down_x / steep, down_y / steep
    cuts, levels = [], (.76, .50, .25, .02, -.16)
    for tier, (level, floor) in enumerate(zip(levels, levels[1:])):
        for line in isolines(peak, level, x0 + .25, y0 + .25, 1 / FINE):
            run = np.r_[0, np.cumsum(np.hypot(*np.diff(line, axis=0).T))]
            if run[-1] < 2:
                continue
            at = r4.uniform(0, 1)
            while at < run[-1]:
                a = p = np.array([np.interp(at, run, line[:, k]) for k in (0, 1)])
                n, reach = 0, floor + (level - floor) * r4.uniform(-.12, .30)
                aim = np.array((sample(down_x, FINE, p[None])[0], sample(down_y, FINE, p[None])[0]))
                shade = .5 + .5 * (aim[0] * .6 + aim[1] * .8)                 # 1 faces away from the lamp
                while n < 36 and sample(peak, FINE, p[None])[0] > reach and sample(inland, FINE, p[None])[0] > .8:
                    p = p + np.array((sample(down_x, FINE, p[None])[0], sample(down_y, FINE, p[None])[0])) * .2
                    n += 1
                if n > 3:
                    cuts.append((*a, *p, (.24 + .76 * shade ** 1.3) * (1 - .15 * tier) * r4.uniform(.85, 1.1)))
                at += (1.16 + .10 * tier) * (1.4 - .5 * shade) * r4.uniform(.9, 1.1)

    # Soundings, in fathoms: spread over the open sea, clear of the sleeper.
    marks, tries = [], 0
    while len(marks) < 52 and tries < 60000:
        tries += 1
        x, y = r4.uniform(x0 + 110, x1 - 110), r4.uniform(y0 + 50, y1 - 40)
        here = np.array([[x, y]])
        if sample(near, FINE, here)[0] < 15.5 or np.hypot(x - ex, (y - ey) * 1.35) < R * 3.5 or any(np.hypot(x - a, (y - b) * 1.7) < 62 for a, b, _ in marks):
            continue
        k = int((y - y0) / STEP), int((x - x0) / STEP)
        marks.append((x, y, int(420 + 2300 * (1 - np.exp(-shore[k] / 48)) + r4.normal(0, 150) + 900 * np.exp(-np.hypot(x - ex, y - ey) / 90))))

    # Positions are twentieths of a map unit; along a line each point is a signed byte from the one before.
    out = bytearray()
    def shorts(*v):
        out.extend(np.array(v, "<i2").tobytes())
    def path(p):
        q = np.round(p * 20).astype(int)
        step = np.diff(q, axis=0)
        assert np.abs(step).max(initial=0) < 128
        shorts(len(q), *q[0])
        out.extend(step.astype("i1").tobytes())
    shorts(len(water))
    for k, line in water:
        out.append(k)
        path(line)
    shorts(len(states))
    for lines in states:
        shorts(len(lines))
        for rank, line, tone in lines:
            out.append(rank)
            path(line)
            out.extend(np.uint8(tone * 255).tobytes())
    shorts(len(cuts))
    for *p, weight in cuts:
        q = np.round(np.reshape(p, (2, 2)) * 20).astype(int)
        shorts(*q[0])
        out.extend((q[1] - q[0]).astype("i1").tobytes())
        out.append(int(min(1, weight) * 255))
    shorts(len(marks))
    for x, y, fathoms in marks:
        shorts(round(x * 20), round(y * 20), fathoms)
    (OUT / "chart.bytes").write_bytes(bytes(out))
    print(f"chart.bytes: {len(out) // 1024} KB; water lines {sum(len(l) for _, l in water)} points, isobaths "
          f"{[sum(len(l) for _, l, _ in s) for s in states]}, {len(cuts)} hachures, {len(marks)} soundings")


# --- The victory plate --------------------------------------------------------------------------

def burin(phase, tone, cap=99.0):
    """Parallel cuts, one per whole number of `phase`, whose width carries the tone."""
    gy, gx = np.gradient(phase)
    slope = np.clip(np.hypot(gx, gy), 1e-4, .6)
    gap = np.abs((phase + .5) % 1 - .5) / slope
    return np.clip(np.minimum(np.clip(tone, 0, .92) / (2 * slope), cap) - gap + .5, 0, 1) * np.clip(tone * 14, 0, 1)


def risen():
    """
    R'lyeh above the water under the open eye. The city is a small scene of leaning blocks, ray-cast for
    its light and shadow and then cut line by line along every face. It fills the left of the picture;
    the sheet with the record covers the right.
    """
    W, H, S = 1600, 900, 2
    w, h = W * S, H * S
    r = np.random.default_rng(1925)
    def fractal(fy, fx, seed, octaves=3):
        return np.asarray(Image.fromarray(np.float32(noise(450, 800, fy, fx, seed, octaves))).resize((w, h), Image.BICUBIC)) - .5
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    xx, yy = (xx + .5) / S, (yy + .5) / S
    cx, horizon, focal, eye_y = 384.0, 640.0, 800.0, 236.0
    camera = np.array((0, 3.2, -62), np.float32)

    # Every block: base, half-sizes, height, turn, lean, taper and a sloping top. None of them is square.
    solids = []
    def block(x, y, z, a, b, tall, turn=0., lean=(0., 0.), taper=(0., 0.), top=(0., 0.), kind=0):
        c, s = np.cos(turn), np.sin(turn)
        # World to block: undo the lean, then the turn.
        m = np.array(((c, 0, -s), (0, 1, 0), (s, 0, c))) @ np.array(((1, -lean[0], 0), (0, 1, 0), (0, -lean[1], 1)))
        planes = np.array(((1, taper[0], 0, a), (-1, taper[0], 0, a), (0, taper[1], 1, b), (0, taper[1], -1, b),
                           (-top[0], 1, -top[1], tall), (0, -1, 0, 0)))
        solids.append((m.astype(np.float32), np.array((x, y, z), np.float32), planes.astype(np.float32), kind))
    for i, (a, b, up) in enumerate(((27, 13, 1.5), (23.5, 11, 1.7), (19, 9, 1.8), (14.5, 7.4, 1.8), (10.5, 6, 1.7))):
        block(r.normal(0, .5), 1.55 * i - .3, 9 + i * .5, a, b, up, r.normal(0, .035), top=(r.normal(0, .010), 0), taper=(.12, .12), kind=1)
    for i in range(13):
        block(0, 0, -6.2 + i * .72, 4.9 - i * .11, .8, .62 * (i + 1), kind=2)
    base = 7.4
    block(-6.6, base - 1, 6.6, 3.5, 3.2, 21.5, .03, (.075, 0), (.055, .02), (.34, 0))
    block(6.9, base - 1, 6.6, 3.7, 3.2, 19.0, -.04, (-.07, 0), (.055, .02), (-.22, 0))
    for i in range(4):                                                       # a porch of frames, each set further back
        inner, up, z = 3.9 - i * .62, 14.6 - i * 1.25, 3.4 + i * .85
        for side in (-1, 1):
            block(side * (inner + .9), base, z, .95, .9, up, r.normal(0, .02), (-side * .035, 0))
        block(r.normal(0, .1), base + up - .2, z, inner + 1.5 - i * .1, .95, 1.5 + (i == 0) * .9, r.normal(0, .015), top=(r.normal(0, .04), 0))
    block(0, base, 7.4, 3, .5, 11.5, kind=3)
    for side in (-1, 1):
        for x, z, a, tall, lean, turn in (
                (11.6, 3.4, 1.5, 13.5, .03, .35), (12.4, 9.0, 1.9, 22.5, -.05, -.3), (14.9, 5.0, 1.3, 8.0, .10, .6), (16.4, 9.8, 1.9, 16.5, .05, .2),
                (18.4, 3.6, 1.4, 10.5, -.05, -.5), (20.4, 8.4, 1.6, 13.2, .10, .4), (23.0, 5.0, 1.3, 6.2, .15, -.35), (25.2, 9.4, 1.3, 8.4, .17, .3),
                (9.6, 15.0, 1.6, 27.0, -.03, .5), (14.4, 17.0, 1.7, 20.5, .06, .7), (19.4, 18.0, 1.6, 15.0, .02, .3), (24.0, 18.5, 1.4, 11.0, .10, .1)):
            x, tall, z = x + r.normal(0, .6), tall * r.uniform(.78, 1.2), z + r.normal(0, .8)
            foot = 1.5 * max(0, 5 - abs(x) / 5.2) - .4
            turn = turn * side + r.normal(0, .15)
            thin = r.uniform(.45, .95) * a / tall                            # they narrow to blades and broken stumps
            block(side * x, foot, z, a, a * r.uniform(.8, 1.1), tall, turn, (side * lean, r.normal(0, .03)), (thin, thin * r.uniform(.5, 1)), (r.normal(0, .9), r.normal(0, .3)))
            if r.random() < .22:
                block(side * (x + lean * tall * .6), foot + tall * .6, z, a * .95, a * .95, r.uniform(.9, 1.6), turn + r.normal(0, .3), top=(r.normal(0, .3), 0))
            for _ in range(r.integers(0, 3)):
                block(side * (x + r.normal(0, 1.6)), foot - .5, z - a * r.uniform(.8, 1.7), a * r.uniform(.35, .7), a * .5, tall * r.uniform(.18, .55), turn + r.normal(0, .5), (side * lean + r.normal(0, .06), 0), (.05, .05), (r.normal(0, .9), 0))
    for k in range(9):                                                       # drowned stones, further out
        x = r.choice((-1, 1)) * r.uniform(24, 35)
        block(x, -.6, r.uniform(-10, 8), r.uniform(.6, 1.5), r.uniform(.6, 1.2), r.uniform(1.4, 4.8), r.uniform(0, 1.5), (r.normal(0, .22), 0), (.08, .08), (r.normal(0, .6), 0))

    def cast(origin, ray, nearest, which, box=None):
        """Nearest block along each ray; origin and ray are 3 arrays."""
        for n, (m, at, planes, _) in enumerate(solids):
            o = [sum(m[i, j] * (origin[j] - at[j]) for j in range(3)) for i in range(3)]
            d = [sum(m[i, j] * ray[j] for j in range(3)) for i in range(3)]
            enter, leave, face = np.full(ray[0].shape, 1e-3, np.float32), np.full(ray[0].shape, 1e6, np.float32), np.full(ray[0].shape, -1, np.int32)
            for k, (nx, ny, nz, off) in enumerate(planes):
                along = nx * d[0] + ny * d[1] + nz * d[2]
                along = np.where(np.abs(along) < 1e-7, 1e-7, along)
                t = (off - nx * o[0] - ny * o[1] - nz * o[2]) / along
                closer = (along < 0) & (t > enter)
                enter = np.where(closer, t, enter)
                face = np.where(closer, k, face)
                leave = np.where(along > 0, np.minimum(leave, t), leave)
            hit = (enter < leave) & (face >= 0) & (enter < nearest)
            nearest[hit] = enter[hit]
            which[hit] = n * 6 + face[hit]
        return nearest, which

    x1, y0, y1 = 820 * S, 150 * S, int((horizon + 72) * S)
    px, py = xx[y0:y1, :x1], yy[y0:y1, :x1]
    ray = [(px - cx) / focal, (horizon - py) / focal, np.ones_like(px)]
    depth, which = cast([np.float32(c) for c in camera], ray, np.full(px.shape, 1e5, np.float32), np.full(px.shape, -1, np.int32))
    stone = which >= 0
    spot = [camera[k] + ray[k] * np.where(stone, depth, 0) for k in range(3)]
    # The swell laps at the lowest stones.
    stone &= spot[1] > .35 + 1.5 * fractal(50, 60, 415, 2)[y0:y1, :x1]

    light = np.array((-.62, .52, -.58), np.float32)
    light /= np.linalg.norm(light)
    normal, local, kind = np.zeros(px.shape + (3,), np.float32), np.zeros(px.shape + (3,), np.float32), np.zeros(px.shape, int)
    for n, (m, at, planes, sort) in enumerate(solids):
        here = which // 6 == n
        if not here.any():
            continue
        across = planes[:, :3] @ m
        across /= np.linalg.norm(across, axis=1)[:, None]
        normal[here] = across[which[here] % 6]
        local[here] = np.stack([sum(m[i, j] * (spot[j][here] - at[j]) for j in range(3)) for i in range(3)], 1)
        kind[here] = sort
    face = which % 6
    half = (slice(None, None, 2), slice(None, None, 2))
    start = [(spot[k] + normal[..., k] * .05)[half] for k in range(3)]
    _, blocked = cast(start, [np.full(start[0].shape, v, np.float32) for v in light], np.full(start[0].shape, 1e5, np.float32), np.full(start[0].shape, -1, np.int32))
    shadow = np.asarray(Image.fromarray(np.uint8((blocked >= 0) * 255)).resize((px.shape[1], px.shape[0]), Image.BILINEAR), np.float32) / 255
    key = np.clip(normal @ light, 0, 1) * (1 - .86 * shadow)
    glow = np.array((0, 34, 40), np.float32)                                 # the eye, behind and above
    to_eye = glow - np.stack(spot, -1)
    to_eye /= np.linalg.norm(to_eye, axis=-1)[..., None]
    back = np.clip((normal * to_eye).sum(-1), 0, 1)
    grain, stain = fractal(60, 100, 401, 3)[y0:y1, :x1], fractal(5, 90, 402, 3)[y0:y1, :x1]
    haze = np.clip((spot[2] - 2) / 26, 0, 1)
    climb = np.clip(spot[1] / 26, 0, 1)
    tone = .03 + .78 * key ** 1.25 * (.50 + .75 * climb) + .24 * back * climb + .20 * grain + .42 * stain * (.4 + key)
    tone *= .45 + .55 * np.clip(spot[1] / 9, 0, 1)
    tone = np.clip(tone * (1 - .40 * haze), 0, 1)

    # The cuts follow each face: upright on the fronts, level on the tops, aslant in the shade.
    upright, level = np.where(face < 2, local[..., 2], local[..., 0]), local[..., 1]
    wobble = grain * .55
    front = burin(upright * 3.3 + wobble, tone * 1.15)
    slant = burin(upright * 2.0 + level * 1.6 + wobble, np.clip(.26 - tone, 0, .26) * .8 + .05)
    top = burin(depth * 2.2 + wobble, .25 + tone * .9)
    cuts = np.where(face == 4, top, np.where(tone > .17, front, np.maximum(front * .8, slant)))
    # Courses of masonry, never two alike.
    course = level / 2.3 + .25 * np.sin(upright * .7 + (which // 6))
    row = np.floor(course)
    joint = np.minimum(np.abs(course - row - .0) * 2.3, np.abs((upright / 2.9 + (row * .37 + which // 6 * .21)) % 1) * 2.9)
    cuts = np.where((kind == 0) & (face != 4), cuts * np.clip(joint * 12.9 * S / 1.9 - .3, .05, 1), cuts)
    # Water still pours off the terraces.
    pour = burin(upright * 3.6 + grain * .9, .26 + .95 * fractal(3, 150, 403, 2)[y0:y1, :x1] + .5 * stain + .16 * np.clip(level, 0, 1.5))
    cuts = np.where((kind == 1) & (face != 4), pour, cuts)
    # The stair is all level edges, worn and wet, with the light of the door down its middle.
    tread = np.exp(-(local[..., 0] / 2.6) ** 2) * (kind == 2)
    cuts = np.where(kind == 2, burin(level / .62 * 2 + depth * .8 + wobble * .6, .16 + .45 * key + .34 * tread + .5 * grain), cuts)
    # Inside the gate it is dark, except where the leaves have parted.
    inside = kind == 3
    cuts = np.where(inside, burin(level * 2.4 + wobble, np.full(px.shape, .10)), cuts)
    ajar = np.exp(-(np.abs(local[..., 0]) / (.14 + .05 * (11 - level))) ** 2) * inside
    # Edges: a bright arris where the lamp or the eye finds it.
    def step(a):
        return np.maximum(np.abs(a - np.roll(a, 1, 0)), np.abs(a - np.roll(a, 1, 1)))
    edge = np.clip(step(which) > 0, 0, 1) * stone
    edge = np.asarray(Image.fromarray(np.uint8(edge * 255)).filter(ImageFilter.MaxFilter(3)), np.float32) / 255 * stone
    cuts = np.maximum(cuts * stone, edge * np.clip(.16 + tone * 1.3 + back * climb * .5, 0, 1) * (1 - .5 * haze))
    rimmed = np.clip(back * 1.5 - key, 0, 1) * stone

    city, warm, solid, shade = (np.zeros((h, w), np.float32) for _ in range(4))
    city[y0:y1, :x1], solid[y0:y1, :x1], shade[y0:y1, :x1] = cuts, stone, np.clip(tone, 0, 1) * stone
    warm[y0:y1, :x1] = np.maximum(np.maximum(rimmed * cuts, edge * back * climb * .9), np.maximum(ajar, tread * cuts * .75))

    # The eye: the cover's lid, open.
    half_w, tall = 212.0, 92.0
    ex, ey = xx - cx, yy - eye_y
    u = np.clip(ex / half_w, -1, 1)
    radius = (half_w ** 2 + tall ** 2) / (2 * tall)
    arc = np.sqrt(np.maximum(radius ** 2 - (u * half_w) ** 2, 0)) - (radius - tall)
    lens = np.where(np.abs(ey) * half_w > (radius - tall) * (np.abs(ex) - half_w),
                    np.hypot(ex, np.abs(ey) + radius - tall) - radius, np.hypot(np.abs(ex) - half_w, ey))
    away, angle = np.hypot(ex, ey), np.arctan2(ey, ex)
    fine, drift = fractal(22, 40, 404, 2), fractal(5, 8, 405)
    ball = lens < 0
    v = ey / np.maximum(arc, 1)
    iris, pupil = 74.0, 17 * np.sqrt(np.clip(1 - (ey / 66) ** 2, 0, 1))
    white = burin(v * 13 + .5 * drift + .12 * fine, np.where(ball, .30 + .34 * (1 - np.abs(v)) + .3 * u * v, 0))
    spokes = burin(angle * 88 / (2 * np.pi) + fine * .8, .40 + .42 * np.exp(-((away - 40) / 15) ** 2) + .28 * np.exp(-((away - iris) / 7) ** 2) - .25 * (ey < -44))
    eye = np.where(away < iris, spokes, white) * ball
    eye = np.where(np.abs(ex) < pupil, 0, eye) * np.where((away < iris) & (np.abs(ex) >= pupil), 1, .92)
    eye = np.maximum(eye, np.exp(-((np.abs(ex) - pupil) / 1.3) ** 2) * (np.abs(ey) < 66) * ball)
    eye = np.maximum(eye, np.exp(-((away - iris) / 1.2) ** 2) * ball * .9)
    shadow_lid = np.clip((ey + arc) / 20, .25, 1)
    eye *= np.where(ball, shadow_lid, 0)
    rim = np.exp(-(np.abs(lens) / 1.6) ** 2)
    # Lids: contours that crowd at the rim, as on the chart; beyond them, light.
    out = np.clip(lens, 0, None)
    folds = burin(15 * np.log1p(np.clip(out + drift * np.clip(out * .5, 0, 40), 0, None) / 34), (.62 * np.exp(-out / 34) + .10 * np.exp(-out / 160)) * (lens > 0), 3.2)
    beam = .5 + .5 * np.sin(angle * 24 + 5 * fractal(3, 5, 406, 2))
    rays = burin(angle * 300 / (2 * np.pi) + .35 * fine, (.35 + 1.3 * fractal(40, 60, 416, 2)) * 1.6 * (.08 + .34 * beam ** 2) * np.exp(-out / 230) * np.clip(out / 46 - .5, 0, 1), 2.6)
    halo = np.maximum(np.maximum(eye, rim), np.maximum(folds, rays * .85))

    # Sky: level cloud rulings, broken by the light. Below, the sea in the same hand.
    sky = yy < horizon
    cloud = fractal(7, 5, 407, 4) + .35 * fractal(3, 3, 408, 2)
    ruled = burin(yy / 5.2 + cloud * 5.5, np.clip(.05 + 1.1 * cloud, 0, .5) * np.clip(out / 150 - .25, 0, 1) * (1 - np.exp(-(horizon - yy) / 30)) * .8)
    fall = np.clip(yy - horizon, 0, None)
    swell = fractal(26, 9, 409, 3)
    lines = 21 * np.log1p(fall / 15) + swell * np.clip(fall / 70, .15, 1.5) * 2.4 + .8 * fractal(60, 16, 410, 2)
    mirror = np.clip((2 * horizon - yy) * S + swell * fall * .30 * S, 0, h - 1).astype(int)
    column = np.clip((xx + fractal(80, 12, 411, 2) * (8 + fall * .35)) * S, 0, w - 1).astype(int)
    seen = blur(shade, 5)[mirror, column]
    dark = blur(solid, 4)[mirror, column]
    lit = np.exp(-(np.abs(xx - cx + swell * 90 * np.clip(fall / 90, 0, 1)) / (15 + fall * .17)) ** 2) * np.exp(-fall / 260)
    foam = np.exp(-fall / 9) * np.clip(1.25 - np.abs(xx - cx) / 380, 0, 1) * (.5 + 1.5 * fractal(40, 160, 412, 2))
    water = burin(lines, (.20 + .55 * swell + .50 * seen * np.exp(-fall / 170) - .10 * dark + foam * .8) * np.clip(1.25 - fall / 420, .3, 1), 3.4) * (fall > 0) * (1 - solid)
    path = burin(lines, np.clip(lit * 1.05 + swell * .5 * lit, 0, .9), 5) * (fall > 0) * (1 - solid)

    ground = np.zeros((h, w, 3), np.float32) + np.array((7, 26, 34), np.float32)
    ground *= (1 + fractal(110, 200, 413, 2) * .18 + fractal(4, 6, 414) * .3)[..., None]
    warmth = np.exp(-out / 150)[..., None] * sky[..., None]
    ground += np.array((40, 28, 12), np.float32) * warmth
    ground = ground * (1 - .72 * solid[..., None]) + np.array((3, 11, 15), np.float32) * (.72 * solid[..., None])
    verdigris, bright = np.array((86, 146, 135), np.float32), np.array((190, 238, 212), np.float32)
    brass, hot = np.array((222, 176, 108), np.float32), np.array((255, 236, 190), np.float32)
    ground *= np.where((np.abs(ex) < pupil) & ball, .22, 1)[..., None]
    def lay(rgb, ink, colour):
        return rgb * (1 - ink[..., None]) + colour * ink[..., None]
    rgb = lay(ground, ruled * sky * .55, verdigris)
    rgb = lay(rgb, halo * sky, brass * (1 - eye[..., None]) + hot * eye[..., None])
    rgb = np.where(solid[..., None] > .5, ground, rgb)
    rgb = lay(rgb, city, verdigris + (bright - verdigris) * np.clip(shade * 1.9, 0, 1)[..., None])
    rgb = lay(rgb, warm, brass * .75 + hot * .25)
    rgb = lay(rgb, water * (.5 + .5 * np.exp(-fall / 200)), verdigris + (bright - verdigris) * np.clip(seen + foam, 0, 1)[..., None] * .7)
    rgb = lay(rgb, path * .95, brass + (hot - brass) * np.exp(-fall / 60)[..., None])

    # The five that had to align, on one bearing over the eye.
    stars = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(stars)
    for k, size in enumerate((5, 7, 11, 7, 5)):
        sx, sy = (cx + (k - 2) * 104) * S, (74 + abs(k - 2) ** 2 * 9) * S
        for dx, dy in ((size, 0), (0, size * 1.5)):
            d.polygon([(sx - dx * S, sy - dy * S), (sx - (dy > 0) * S * 1.1, sy + (dx > 0) * S * 1.1), (sx + dx * S, sy + dy * S), (sx + (dy > 0) * S * 1.1, sy - (dx > 0) * S * 1.1)], fill=255)
    rgb = lay(rgb, np.asarray(stars, np.float32) / 255, hot)

    # Lamplight falls off towards the corners and under the sheet.
    vignette = np.clip(1.18 - (np.hypot((xx - cx) / 980, (yy - 400) / 760)) ** 2 * .9, .40, 1)
    rgb *= vignette[..., None]
    picture = Image.fromarray(np.uint8(np.clip(rgb, 0, 255))).resize((W, H), Image.LANCZOS)
    # Its height does not halve down to whole blocks, so as a texture Unity ships it raw: 5.5 MB of download.
    # In .bytes it stays this JPEG; UI/Kit/RisenCity.cs decodes it when it is shown.
    picture.save(OUT / "risen.bytes", "JPEG", quality=84, subsampling=0)
    print(f"risen.bytes: {(OUT / 'risen.bytes').stat().st_size // 1024} KB")


# --- The cover ----------------------------------------------------------------------------------

def cover():
    """
    An engraved chart of the South Pacific centred on R'lyeh. Its depth contours close into a
    sleeping eyelid, and every rhumb line on the sheet leads to it. Drawn at twice its size.
    """
    from PIL import ImageFont
    W, H, S = 1600, 900, 2
    w, h = W * S, H * S
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    xx, yy = (xx + .5) / S, (yy + .5) / S
    cx, cy, half, tall = 808.0, 684.0, 236.0, 104.0
    sheet = (34, 30, W - 34, H - 30)

    def fractal(fy, fx, seed, octaves=3):
        small = noise(450, 800, fy, fx, seed, octaves)
        return np.asarray(Image.fromarray(np.float32(small)).resize((w, h), Image.BICUBIC))

    # Land, from the game's own coastlines, with the ocean in the middle of the sheet.
    deg = 6.1
    raw = json.loads((ROOT / "Resources/Data/earth_regions.json").read_text())
    land = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(land)
    for countries in raw.values():
        for country in countries:
            for ring in country["rings"]:
                lon = (np.array(ring[0::2]) + 126.72 + 540) % 360 - 180
                if lon.max() - lon.min() > 180:
                    continue
                px = (cx + lon * deg) * S
                py = (cy - (np.array(ring[1::2]) + 47.15) * deg * 1.06) * S
                d.polygon(list(zip(px, py)), fill=255)
    land = np.asarray(land.filter(ImageFilter.GaussianBlur(2.2)), np.float32) / 255
    land = (land > .5).astype(np.float32)
    # Distance to the coast by repeated dilation: enough for a handful of water lines.
    coast, grown = np.full((h, w), 99, np.float32), Image.fromarray(np.uint8(land * 255))
    for k in range(1, 46):
        grown = grown.filter(ImageFilter.MaxFilter(3)) if k % 3 else grown.filter(ImageFilter.GaussianBlur(1.2)).point(lambda v: 255 if v > 96 else 0)
        mask = np.asarray(grown) > 127
        coast = np.where(mask & (coast > 98) & (land < .5), k / S, coast)

    # The lid: a lens, and its distance field for every contour outside it.
    r = (half * half + tall * tall) / (2 * tall)
    off = r - tall
    ux, uy = np.abs(xx - cx), yy - cy
    corner = np.hypot(ux - half, uy)
    arc = np.hypot(ux, np.abs(uy) + off) - r
    lens = np.where((np.abs(uy) * half) > off * (ux - half), arc, corner)
    u = np.clip((xx - cx) / half, -1, 1)
    bow = 1 - u * u
    seam = cy + tall * bow * .46 + 1.5 * np.sin(u * 9)
    top = cy - (np.sqrt(np.maximum(r * r - (u * half) ** 2, 0)) - off)
    low = cy + (np.sqrt(np.maximum(r * r - (u * half) ** 2, 0)) - off)

    def engrave(phase, tone, cap=9.0):
        """Parallel cuts whose width carries the tone, up to `cap` picture units, as a burin makes them."""
        gy, gx = np.gradient(phase)
        slope = np.maximum(np.hypot(gx, gy), 1e-4)
        gap = np.abs((phase + .5) % 1 - .5) / slope
        half_width = np.minimum(np.clip(tone, 0, .9) / (2 * slope), cap * S / 2)
        return np.clip(half_width - gap + .5, 0, 1) * np.clip(tone * 12, 0, 1)

    drift = fractal(5, 8, 201) - .5
    fine = fractal(22, 40, 202, 2) - .5
    far = np.clip(lens, 0, None)
    depth = far + drift * np.clip(far * .55, 0, 95) + fine * np.clip(far * .06, 0, 7)
    # Contours crowd at the lid and open out to sea.
    rings = 25 * np.log1p(np.clip(depth, 0, None) / 88)
    ebb = np.exp(-far / 330)
    lamp = np.clip(1.12 - np.hypot((xx - 420) / 1150, (yy - 170) / 820), .16, 1.1)
    swell = .5 + .5 * np.sin(depth / 37 + 5 * drift)
    sea_tone = (.12 + .30 * ebb + .10 * swell * ebb + .05 * lamp) * (.84 + .5 * fine)
    ink = engrave(rings, np.where(lens > 0, sea_tone, 0), .75 + 1.7 * np.exp(-far / 90)) * (.26 + .70 * np.exp(-far / 240))

    # Lid, crease and lower lid, each cut along its own curve.
    upper = (lens <= 0) & (yy < seam)
    lower = (lens <= 0) & (yy >= seam)
    s = np.where(upper, (seam - yy) / np.maximum(seam - top, 1), 0)
    t = np.where(lower, (yy - seam) / np.maximum(low - seam, 1), 0)
    globe = np.clip(1 - ((u + .24) / .74) ** 2 - ((s - .52) / .50) ** 2, 0, 1)
    lid_tone = .13 + .60 * globe ** 1.15 - .10 * np.exp(-((s - .86) / .06) ** 2) + .26 * np.exp(-((s - .96) / .035) ** 2)
    lid_tone += .10 * fine
    lid = engrave(s * 21 + .3 * drift, np.where(upper, np.clip(lid_tone, .05, .92), 0))
    # Cross-hatching turns the shaded side of the lid.
    hatch = engrave((xx * .74 - yy * .67) / 6.2, np.where(upper & (s > .04), np.clip(.30 - globe * 1.1, 0, .3) * np.clip((u + .5) * 1.4, 0, 1), 0)) * .55
    under = engrave(t * 6 + .2, np.where(lower, .10 + .22 * np.exp(-((t - .72) / .25) ** 2) * bow, 0))
    ink = np.maximum(ink, np.maximum(np.maximum(lid, hatch) * 1.0, under * .8))
    rim = np.exp(-(np.abs(lens) / 1.1) ** 2) * .7
    ink = np.maximum(ink, rim) * (1 - land)

    # Rhumb lines: thirty-two winds, all of them blowing from the sleeper.
    angle = np.arctan2(yy - cy, xx - cx)
    away = np.hypot(xx - cx, yy - cy)
    for k in range(32):
        a = k * np.pi / 16
        gap = np.abs(np.sin(angle - a)) * away
        ahead = np.cos(angle - a) > 0
        strong = 1.0 if k % 4 == 0 else .55
        ink = np.maximum(ink, np.clip(1.0 - gap * 1.25, 0, 1) * ahead * (lens > 26) * .20 * strong * np.clip(lens / 160, 0, 1) * (1 - land))

    # Lashes hang from the seam like the barbels of a deep-water fish.
    lashes = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(lashes)
    r2 = np.random.default_rng(47)
    for k in range(58):
        q = -0.93 + 1.86 * (k + .5) / 58 + r2.normal(0, .006)
        x0, y0 = cx + q * half, cy + tall * (1 - q * q) * .46 + 1.5 * np.sin(q * 9)
        length = (10 + 31 * (1 - q * q) ** .7) * r2.uniform(.7, 1.12)
        lean, curl = q * .75 + r2.normal(0, .05), q * .5
        prev = None
        for j in range(15):
            f = j / 14
            px, py = x0 + length * (lean * f + curl * f * f), y0 + length * (f - .10 * f * f)
            if prev:
                d.line((prev[0] * S, prev[1] * S, px * S, py * S), fill=int(255 * (1 - .5 * f)), width=max(1, int(round((2.6 - 2.0 * f) * S * .8))))
            prev = (px, py)
    lashes = np.asarray(lashes, np.float32) / 255
    shut = np.exp(-(np.abs(yy - seam) / 2.6) ** 2) * (np.abs(u) < .995) * (lens < 3)

    # Coast, water lines and a ruled tint over the land.
    water = np.zeros((h, w), np.float32)
    for at, power in ((3.2, .62), (6.8, .46), (11, .33), (16, .22), (21.5, .13)):
        water = np.maximum(water, np.clip(1.1 - np.abs(coast - at) * 1.5, 0, 1) * power)
    near_land = np.clip(1 - coast / 26, 0, 1) * (land < .5)
    ink = np.maximum(ink * (1 - .75 * near_land), water * (lens > 4))
    edge = np.clip(1.3 - np.abs(coast - .5), 0, 1) * (coast < 3)
    relief = fractal(16, 28, 203, 4) - .5
    ruled = engrave((xx + yy * 1.6) / 9 + relief * 1.6, land * (.20 + .9 * np.clip(relief, 0, 1)))

    # Colour: blue-backed chart paper, verdigris ink, land in lamp-warm sepia.
    tooth = fractal(110, 200, 204, 2) - .5
    base = np.zeros((h, w, 3), np.float32) + np.array((9, 33, 42), np.float32)
    base *= (1 + tooth * .16 + (fractal(4, 6, 205) - .5) * .26)[..., None]
    base = base * (1 - .55 * np.exp(-np.clip(lens, 0, None) / 46) * (lens > 0))[..., None]
    land_rgb = np.array((44, 56, 50), np.float32) * (1 + relief * .5)[..., None]
    base = base * (1 - land[..., None]) + land_rgb * land[..., None]
    verdigris, bright = np.array((92, 150, 139), np.float32), np.array((176, 232, 205), np.float32)
    glow = np.clip(np.exp(-np.clip(lens, 0, None) / 60), 0, 1)[..., None]
    line_rgb = verdigris * (1 - glow) + bright * glow
    rgb = base * (1 - ink[..., None]) + line_rgb * ink[..., None]
    sepia = np.array((146, 140, 112), np.float32)
    rgb = rgb * (1 - (ruled * .30)[..., None]) + sepia * (ruled * .30)[..., None]
    rgb = rgb * (1 - (edge * .75)[..., None]) + sepia * (edge * .75)[..., None]
    rgb = rgb * (1 - (shut * .95)[..., None]) + np.array((3, 10, 13), np.float32) * (shut * .95)[..., None]
    rgb = rgb * (1 - (lashes * .9)[..., None]) + np.array((186, 222, 190), np.float32) * (lashes * .9)[..., None]
    # A thread of light: it is not quite shut.
    thread = np.exp(-(np.abs(yy - seam - .2) / 1.25) ** 2) * np.clip(1 - np.abs(u + .04) / .60, 0, 1) ** .7
    halo = np.exp(-(np.abs(yy - seam) / 20) ** 1.2) * np.clip(1 - np.abs(u + .04) / .72, 0, 1) ** 1.3 * (lens < 0)
    rgb += np.array((150, 96, 34), np.float32) * (halo * .62)[..., None]
    rgb = rgb * (1 - thread[..., None]) + np.array((255, 226, 160), np.float32) * thread[..., None]

    # Lettering and the ruled neatline.
    marks = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(marks)
    def spaced(text, x, y, font, gap, fill):
        f = ImageFont.truetype(str(ROOT / "Resources/Fonts" / font[0]), int(font[1] * S))
        total = sum(f.getlength(c) for c in text) + gap * S * (len(text) - 1)
        at = x * S - total / 2
        for c in text:
            d.text((at, y * S), c, font=f, fill=fill)
            at += f.getlength(c) + gap * S
    spaced("47° 9′ S  ·  126° 43′ W", cx, cy + 124, ("OldStandard-Italic.ttf", 18), 2.6, 255)
    r3 = np.random.default_rng(1925)
    sounding = ImageFont.truetype(str(ROOT / "Resources/Fonts/OldStandard-Regular.ttf"), 11 * S)
    placed = []
    while len(placed) < 80:
        x, y = r3.uniform(sheet[0] + 40, sheet[2] - 60), r3.uniform(sheet[1] + 40, sheet[3] - 50)
        i, j = int(y * S), int(x * S)
        if land[i, j] or coast[i, j] < 12 or lens[i, j] < 52 or (60 < x < 850 and 235 < y < 650) \
                or any(abs(x - a) < 48 and abs(y - b) < 26 for a, b in placed):
            continue
        fathoms = int(700 + 1900 * np.exp(-lens[i, j] / 260) + r3.normal(0, 130))
        d.text((x * S, y * S), str(fathoms), font=sounding, fill=int(r3.uniform(70, 125)))
        placed.append((x, y))
    x0, y0, x1, y1 = [v * S for v in sheet]
    for inset, weight, fill in ((13, 2, 190), (17, 1, 130), (27, 1, 170)):
        i = inset * S
        d.rectangle((x0 + i, y0 + i, x1 - i, y1 - i), outline=fill, width=weight)
    a, b, step = 19 * S, 25 * S, 30 * S
    for k, at in enumerate(range(x0 + 27 * S, x1 - 27 * S, step)):
        if k % 2 == 0:
            for y in (y0, y1 - (a + b)):
                d.rectangle((at, y + a, min(at + step, x1 - 27 * S), y + b), fill=150)
    for k, at in enumerate(range(y0 + 27 * S, y1 - 27 * S, step)):
        if k % 2 == 0:
            for x in (x0, x1 - (a + b)):
                d.rectangle((x + a, at, x + b, min(at + step, y1 - 27 * S)), fill=150)
    # The burin stops short of the lettering.
    clear = np.clip(np.asarray(marks.filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.GaussianBlur(5)), np.float32) / 40, 0, 1)
    rgb = rgb * (1 - (.86 * clear)[..., None]) + base * (.86 * clear)[..., None]
    marks = np.asarray(marks, np.float32) / 255
    inside = (xx > sheet[0] + 28) & (xx < sheet[2] - 28) & (yy > sheet[1] + 28) & (yy < sheet[3] - 28)
    border = np.zeros((h, w, 3), np.float32) + np.array((10, 34, 42), np.float32) * (1 + tooth * .2)[..., None]
    rgb = np.where(inside[..., None], rgb, border)
    rgb = rgb * (1 - (marks * .8)[..., None]) + np.array((190, 180, 142), np.float32) * (marks * .8)[..., None]

    # Folds: the chart has spent years in quarters.
    for at in (sheet[0] + (sheet[2] - sheet[0]) * k / 3 for k in (1, 2)):
        rgb *= (1 - .20 * np.exp(-((xx - at) / 1.2) ** 2) + .10 * np.exp(-((xx - at + 3) / 2.2) ** 2))[..., None]
    at = (sheet[1] + sheet[3]) / 2
    rgb *= (1 - .20 * np.exp(-((yy - at) / 1.2) ** 2) + .10 * np.exp(-((yy - at + 3) / 2.2) ** 2))[..., None]

    # The sheet lies on the desk.
    ragged = (fractal(60, 100, 206, 2) - .5) * 3
    body = np.minimum(np.minimum(xx - sheet[0], sheet[2] - xx), np.minimum(yy - sheet[1], sheet[3] - yy)) + ragged
    leaf = np.clip(body * S + .5, 0, 1)
    board = np.asarray(Image.open(OUT / "wood.png").convert("RGB"), np.float32)
    desk = np.asarray(Image.fromarray(np.uint8(np.tile(board, (4, 2, 1))[:H, :W])).resize((w, h), Image.BICUBIC), np.float32)
    small = blur(np.asarray(Image.fromarray(np.uint8(leaf * 255)).resize((W, H))) / 255, 12)
    fall = np.asarray(Image.fromarray(np.uint8(np.roll(np.roll(small, 11, 0), 8, 1) * 255)).resize((w, h)), np.float32) / 255
    desk *= (1 - .78 * fall)[..., None] * 1.05
    lip = np.exp(-np.clip(body, 0, None) / 1.1)
    rgb = rgb * (1 - (lip * .7)[..., None]) + np.array((168, 158, 124), np.float32) * (lip * .7)[..., None]
    rgb = desk * (1 - leaf[..., None]) + rgb * leaf[..., None]

    # Lamplight: warm and close at the upper left, cold at the far corner. The title needs a quiet ground.
    warm = np.clip(1.15 - np.hypot((xx - 330) / 900, (yy - 90) / 640), 0, 1)
    light = .50 + .72 * smooth(0, 1, np.clip(1.25 - np.hypot((xx - 420) / 1300, (yy - 200) / 900), 0, 1))
    light = np.maximum(light, .98 * np.exp(-(np.clip(lens, 0, None) / 210) ** 2))
    quiet = smooth(0, 90, xx - 40) * smooth(0, 190, 880 - xx) * smooth(0, 70, yy - 215) * smooth(0, 80, 672 - yy)
    ground = np.array((8, 28, 36), np.float32)
    rgb = rgb * (1 - (.60 * quiet)[..., None]) + ground * (.60 * quiet)[..., None]
    rgb *= light[..., None] * (1 + warm[..., None] * np.array((.60, .26, -.06), np.float32))
    rgb += warm[..., None] ** 2 * np.array((26, 16, 5), np.float32)
    rgb += r3.normal(0, 1.3, (h, w, 1)).astype(np.float32)
    picture = Image.fromarray(np.uint8(np.clip(rgb, 0, 255))).resize((W, H), Image.LANCZOS)
    save("cover.jpg", np.asarray(picture), quality=2)


def ember():
    """The light behind the lid, as a separate glow so that it can breathe."""
    h, w = 32, 256
    yy, xx = np.mgrid[0:h, 0:w] + .5
    a = np.exp(-(np.abs(yy - h / 2) / 7) ** 1.5) * np.clip(1 - np.abs(xx - w / 2) / (w / 2), 0, 1) ** 1.3
    save("ember.png", np.zeros((h, w, 3)) + (255, 200, 118), a * .8)


def fall():
    """The shadow under a bar's lip."""
    a = (np.linspace(1, 0, 16) ** 2 * .62)[:, None].repeat(4, 1)
    save("fall.png", np.zeros((16, 4, 3)) + (2, 4, 6), a)


PIECES = {"wood": wood, "rail": rail, "blotter": blotter, "paper": paper, "clipping": clipping, "telegram": telegram,
          "folder": folder, "plate": plate, "key": key, "press": press, "rule": rule, "runner": runner, "boss": boss, "tags": tags, "cover": cover, "ember": ember, "chart": chart, "risen": risen, "fall": fall}

if __name__ == "__main__":
    for piece in sys.argv[1:] or PIECES:
        PIECES[piece]()
