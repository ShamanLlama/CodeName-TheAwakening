#!/usr/bin/env python3
"""Draws Resources/Fonts/AwakeningSymbols.ttf: the few marks the period faces lack.

Desktop systems lend missing glyphs from their own fonts; a browser has none to lend, so the
WebGL build drew blanks and boxes. Needs fonttools (pip install fonttools).
"""
from math import cos, pi, sin
from pathlib import Path

from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen

OUT = Path(__file__).resolve().parent.parent / "unity/Assets/Awakening/Resources/Fonts/AwakeningSymbols.ttf"
CX, CY, WIDTH = 300, 300, 600  # Courier's advance; the middle of its lower case


def diamond(r):
    return [(CX, CY + r), (CX + r, CY), (CX, CY - r), (CX - r, CY)]


def circle(r, n=40):
    return [(CX + r * sin(2 * pi * i / n), CY + r * cos(2 * pi * i / n)) for i in range(n)]


def hole(points):
    return points[::-1]


DOWN = [(CX - 38, 600), (CX + 38, 600), (CX + 38, 170), (CX + 170, 300), (CX + 215, 245), (CX, 20),
        (CX - 215, 245), (CX - 170, 300), (CX - 38, 170)]
UP = [(x, 620 - y) for x, y in reversed(DOWN)]
RIGHT = [(CX + 310 - y, CY + x - CX) for x, y in DOWN]

GLYPHS = {
    "▶": [[(50, 600), (570, 300), (50, 0)]],
    "◆": [diamond(300)],
    "◇": [diamond(300), hole(diamond(205))],
    "◈": [diamond(300), hole(diamond(220)), diamond(125)],
    "○": [circle(265), hole(circle(190))],
    "↓": [DOWN],
    "↑": [UP],
    "→": [RIGHT],
}


def draw(contours):
    pen = TTGlyphPen(None)
    for contour in contours:
        pen.moveTo(contour[0])
        for point in contour[1:]:
            pen.lineTo(point)
        pen.closePath()
    return pen.glyph()


names = {ch: f"uni{ord(ch):04X}" for ch in GLYPHS}
order = [".notdef", "space", *names.values()]
font = FontBuilder(1000, isTTF=True)
font.setupGlyphOrder(order)
font.setupCharacterMap({0x20: "space", **{ord(ch): name for ch, name in names.items()}})
empty = TTGlyphPen(None).glyph()
font.setupGlyf({".notdef": empty, "space": empty, **{names[ch]: draw(c) for ch, c in GLYPHS.items()}})
font.setupHorizontalMetrics({name: (WIDTH, font.font["glyf"][name].xMin if font.font["glyf"][name].numberOfContours else 0) for name in order})
font.setupHorizontalHeader(ascent=750, descent=-250)
font.setupNameTable({"familyName": "Awakening Symbols", "styleName": "Regular"})
font.setupOS2(sTypoAscender=750, sTypoDescender=-250, usWinAscent=750, usWinDescent=250)
font.setupPost()
font.save(OUT)
print(OUT, OUT.stat().st_size, "bytes")
