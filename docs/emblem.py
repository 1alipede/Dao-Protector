"""Cuts the two pictures in docs/art/ into the layers of the living emblem: src/emblem.png, which src/Emblem.cs puts together.
Run it from any folder:  python docs/emblem.py

It needs Python with Pillow and numpy. All places below are in pixels of docs/art/main.png. The pictures of docs/art/moods.png are
nearly the same drawing, so they are first laid over the main one.
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

DOCS = Path(__file__).resolve().parent
SIZE = 1024
X, Y, WIDE = 53, 39, 918                        # the square around the emblem. It becomes 256 pixels
EYE, FLAME = (36, 68, 220, 188), (90, 0, 166, 72)     # in those 256: the opening of the eye, and the flame with room to sway
# Where each mood lies in moods.png (measured on the golden frame): closed, half closed, alarm.
PLACES = ((.5202, .0026, 2.6, -.0008, .529, 239.13), (.5206, -.0004, 500.75, -.0007, .5302, 238.16), (.5218, -.0013, 1012.73, -.0011, .5291, 239.03))

main = Image.open(DOCS / "art" / "main.png").convert("RGBA")
closed, half, alarm = (Image.open(DOCS / "art" / "moods.png").convert("RGBA").transform((SIZE, SIZE), Image.AFFINE, p, Image.BICUBIC) for p in PLACES)


# ---- Masks: white is what stays

def shape(points, soft=1.2):
    m = Image.new("L", (SIZE * 2, SIZE * 2), 0)
    ImageDraw.Draw(m).polygon([(x * 2, y * 2) for x, y in points], 255)
    return m.resize((SIZE, SIZE), Image.LANCZOS).filter(ImageFilter.GaussianBlur(soft))


def curve(points):
    """A smooth line from left to right through these points."""
    x, y = np.array(points, float).T
    tilt = np.gradient(y, x)
    out = []
    for n in range(len(x) - 1):
        t, w = np.linspace(0, 1, 20), x[n + 1] - x[n]
        h = (2 * t ** 3 - 3 * t ** 2 + 1) * y[n] + (t ** 3 - 2 * t ** 2 + t) * w * tilt[n] + (3 * t ** 2 - 2 * t ** 3) * y[n + 1] + (t ** 3 - t ** 2) * w * tilt[n + 1]
        out += zip(x[n] + t * w, h)
    return out


def both(points):
    """The left half of a line and its mirror picture. The middle of the emblem is at 512."""
    return points + [(1024 - x, y) for x, y in points[::-1] if x != 512]


def cut(im, mask):
    im = im.copy()
    im.putalpha(ImageChops.multiply(im.getchannel("A"), mask))
    return im


def over(*layers):
    out = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    for im in layers:
        out.alpha_composite(im)
    return out


BLACK = Image.new("RGBA", (SIZE, SIZE), (3, 5, 6, 255))
FRAME = shape(both([(201, 494), (338, 374), (512, 324)]) + both([(201, 494), (345, 612), (512, 684)])[::-1])          # inside the golden frame of the eye
GAP = shape(curve(both([(232, 490), (300, 432), (400, 383), (512, 366)])) + curve(both([(232, 490), (300, 548), (400, 600), (512, 616)]))[::-1])       # between the open lids
LID = shape([(150, 250), (874, 250)] + curve(both([(190, 497), (300, 491), (400, 487), (512, 486)]))[::-1])        # above the edge of the half closed lid


# ---- The flame, and the shield without it

def rim(x):
    """The upper edge of the golden frame of the eye, where the flame ends."""
    return 274 + np.abs(x - 512) * .36


y, x = np.mgrid[:SIZE, :SIZE]
place = (x > 417) & (x < 608) & (y < rim(x))
rgb = np.asarray(main.convert("RGB")).astype(int)
green = Image.fromarray((place & (rgb[..., 1] - rgb[..., 0] > 34) & (y > 44)).astype(np.uint8) * 255)
red = shape([(523, 52), (492, 80), (468, 112), (445, 147), (435, 189), (416, 207), (425, 235), (452, 268), (512, 262), (565, 268), (595, 247), (602, 212), (587, 170), (568, 116), (541, 101), (529, 74)], 2.5)


def wider(mask, by, soft):
    """The mask, grown by some pixels with round corners."""
    return mask.filter(ImageFilter.GaussianBlur(by)).point(lambda v: 255 * (v > 28)).filter(ImageFilter.GaussianBlur(soft))


def filled(mask):
    """Without the holes in it."""
    out = mask.copy()
    ImageDraw.floodfill(out, (0, 0), 255)
    return ImageChops.lighter(mask, ImageChops.invert(out))


def fire(im, mask):
    """A flame with the dark edge around it that it has in the picture."""
    mask = filled(mask.filter(ImageFilter.MedianFilter(5)))
    edge = wider(mask, 7, 1)
    below = Image.fromarray((np.clip(rim(x) - y + .5, 0, 1) * 255).astype(np.uint8))
    im = over(BLACK, cut(im, wider(mask, 3, 2)))
    return cut(im, ImageChops.multiply(edge, below))


def golden(im):
    """The jade flame in gold: as bright, and as white in its heart."""
    a = np.asarray(im).astype(float)
    top, low = a[..., :3].max(-1), a[..., :3].min(-1)
    white = np.clip((low / np.maximum(top, 1) - .35) / .5, 0, 1)[..., None]
    color = (np.array([255, 178, 22]) * (1 - white) + np.array([255, 250, 214]) * white) * np.clip(top / 225, 0, 1)[..., None]
    return Image.fromarray(np.dstack([color, a[..., 3]]).round().clip(0, 255).astype(np.uint8), "RGBA")


def sway(im, n):
    """The flame leans, the tip more than the foot. Four of these are one round."""
    a = np.asarray(im.convert("RGBa")).astype(float)
    up = np.clip((285 - np.arange(SIZE)) / 235, 0, 1.1)
    turn = n * np.pi / 2
    move = 26 * up ** 1.4 * np.sin(turn) + 9 * np.sin(up * 5 + turn) * up - 9 * np.sin(up * 5) * up
    out = np.empty_like(a)
    for row in range(SIZE):
        for c in range(4):
            out[row, :, c] = np.interp(np.arange(SIZE) - move[row], np.arange(SIZE), a[row, :, c])
    return Image.fromarray(out.round().astype(np.uint8), "RGBa").convert("RGBA")


def shield():
    """The main picture. The golden edge goes on behind the flame, and below it is a dark hollow."""
    a = np.asarray(main).astype(float).copy()
    hollow = np.asarray(wider(filled(green), 16, 6)).astype(float) / 255
    hollow = (hollow * np.clip(rim(x) - y, 0, 1))[..., None]
    a[..., :3] = a[..., :3] * (1 - hollow) + np.array([4, 7, 8]) * hollow
    # The golden edge again, moved along itself up to the middle. The two sides are not equally steep.
    whole, rows = np.asarray(main).astype(float), np.arange(SIZE)
    for col in range(392, 633):
        side, steep = (-1, .3465) if col < 512 else (1, .3602)
        old, top = whole[:, col + side * 112], 101 + abs(col - 512) * steep
        band = (np.clip(top + 66 - rows, 0, 1) * min(1, (121 - abs(col - 512)) / 22))[:, None]
        moved = np.stack([np.interp(rows + 112 * steep, rows, old[:, c]) for c in range(4)], -1)
        a[:, col] = moved * band + a[:, col] * (1 - band)
        if col in (511, 512):                   # the joint in the middle, as at the other corners
            a[:, col, :3] *= 1 - .6 * band
    return Image.fromarray(a.round().clip(0, 255).astype(np.uint8), "RGBA")


# ---- The sheet

def small(im):
    return im.crop((X, Y, X + WIDE, Y + WIDE)).resize((256, 256), Image.LANCZOS)


def scaled(im, k, cy=495):
    return im.transform((SIZE, SIZE), Image.AFFINE, (1 / k, 0, 512 - 512 / k, 0, 1 / k, cy - cy / k), Image.BICUBIC)


def layers():
    jade, scarlet = fire(main, green), fire(alarm, red)
    gold = golden(jade)
    inside = shape(curve(both([(250, 492), (300, 450), (400, 402), (512, 384)])) + curve(both([(250, 492), (300, 540), (400, 583), (512, 597)]))[::-1], 3)
    low = shape(curve(both([(240, 492), (512, 490)])) + curve(both([(240, 492), (300, 540), (400, 588), (512, 603)]))[::-1], 2)
    # The shield lies over all of these and hides their edges, so they reach a little below it.
    under = wider(FRAME, 5, 1)
    eye = [over(BLACK, cut(main, GAP)), over(BLACK, scaled(cut(alarm, inside), 1.12)), over(BLACK, cut(half, low)),
           cut(main, ImageChops.multiply(under, ImageChops.invert(GAP))), cut(half, ImageChops.multiply(under, LID)), cut(closed, under)]
    eye[:3] = [cut(e, under) for e in eye[:3]]
    return cut(shield(), ImageChops.invert(FRAME)), eye, [sway(jade, n) for n in range(4)] + [sway(gold, n) for n in range(4)] + [scarlet]


def sheet():
    """The shield at the left, the eyes beside it in two columns, the flames below."""
    body, eyes, flames = layers()
    out = Image.new("RGBA", (256 + 2 * 184, 3 * 120 + 72), (0, 0, 0, 0))
    out.paste(small(body), (0, 0))
    for n, e in enumerate(eyes):
        out.paste(small(e).crop(EYE), (256 + n % 2 * 184, n // 2 * 120))
    for n, f in enumerate(flames):
        out.paste(small(f).crop(FLAME), (n % 8 * 76, 360) if n < 8 else (0, 280))
    # Fewer steps of color make the file small. Nobody sees the difference.
    a = np.asarray(out).copy()
    a[a[..., 3] < 4] = 0
    a[..., 3][a[..., 3] > 245] = 255             # the picture shines through a little in some places
    a[..., :3] = np.minimum(255, (a[..., :3].astype(int) + 2) // 4 * 4)
    return Image.fromarray(a, "RGBA")


if __name__ == "__main__":
    file = DOCS.parent / "src" / "emblem.png"
    sheet().save(file, optimize=True)
    print(f"src/emblem.png: {file.stat().st_size / 1024:.0f} KB")
