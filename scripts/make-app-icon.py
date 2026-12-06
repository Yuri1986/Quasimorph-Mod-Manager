#!/usr/bin/env python3
"""Draws the app icon (logo mark B: an orange hexagon Q on a dark tile, spec "Appearance") from the same geometry as
src/QMM.App/Theme/Views/LogoMark.axaml, and writes Assets/QMM.ico (Windows exe, window icon, Setup.exe) and
Assets/QMM.png (Linux AppImage icon and desktop entry). Needs Pillow. Run from anywhere:

    python3 scripts/make-app-icon.py
"""
import math
from pathlib import Path

from PIL import Image, ImageDraw

ASSETS = Path(__file__).resolve().parent.parent / "src" / "QMM.App" / "Assets"
TILE = (0x16, 0x19, 0x1C, 255)
BORDER = (0x2C, 0x32, 0x38, 255)
ACCENT = (0xE8, 0x83, 0x3A, 255)
HEXAGON = [(32, 9), (52, 20.5), (52, 43.5), (32, 55), (12, 43.5), (12, 20.5)]
TAIL = [(35, 37), (50, 54)]
ICO_SIZES = [16, 20, 24, 32, 40, 48, 64, 128, 256]


def stroke(draw, points, width, scale, closed):
    pts = [(x * scale, y * scale) for x, y in points]
    w = width * scale
    segments = list(zip(pts, pts[1:] + pts[:1])) if closed else list(zip(pts, pts[1:]))
    for a, b in segments:
        draw.line([a, b], fill=ACCENT, width=round(w))
    for x, y in pts:  # round joins and caps
        draw.ellipse([x - w / 2, y - w / 2, x + w / 2, y + w / 2], fill=ACCENT)


def render(size):
    scale = size * 8 / 64  # draw 8x larger, then downsample for smooth edges
    big = math.ceil(64 * scale)
    image = Image.new("RGBA", (big, big), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    draw.rounded_rectangle([0, 0, big - 1, big - 1], radius=14 * scale, fill=BORDER)
    inset = 1.5 * scale
    draw.rounded_rectangle([inset, inset, big - 1 - inset, big - 1 - inset], radius=12.5 * scale, fill=TILE)
    stroke(draw, HEXAGON, 5.5, scale, closed=True)
    stroke(draw, TAIL, 6, scale, closed=False)
    return image.resize((size, size), Image.LANCZOS)


def main():
    images = [render(size) for size in ICO_SIZES]
    images[-1].save(ASSETS / "QMM.ico", format="ICO", sizes=[(s, s) for s in ICO_SIZES], append_images=images[:-1])
    render(512).save(ASSETS / "QMM.png", optimize=True)


if __name__ == "__main__":
    main()
