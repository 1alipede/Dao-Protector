"""Draws the emblem of the app: the layers in src/emblem.png, which src/Emblem.cs puts together, and one large picture, docs/art/emblem.png.
Run it from any folder:  python docs/emblem.py

It needs Python with Pillow and numpy. The emblem is drawn five times, each time for other sizes: the smaller it is shown, the fewer
and bolder its parts. All places are in a square of 256. Every shape is a distance to its edge, so all edges are smooth.
"""
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image

DOCS = Path(__file__).resolve().parent
OX, OY = 128, 142                               # the middle of the shield
FLAME = (87, 0, 82, 104)                        # x, y, width and height of the place of the flame
IRIS, LIDS = (20, 90, 216, 112), (36, 90, 184, 112)

# rim: how thick. open: half the width of the eye, its height up and down. frame: the same, how much more. ey: the middle of the eye.
# iris, slit: the radius, and half the width and height of the pupil. flame: foot, height and half width. edge: the dark line around it.
# seam: the edge of the lids. cut: how deep the ridge in the gold is. fine: how many small things there are.
LARGE = dict(rim=17, open=(82, 48, 43), frame=(15, 8.5, 8), ey=147, iris=50, slit=(8, 44), flame=(86, 76, 30), edge=3.4, seam=5, cut=1, fine=1)
MEDIUM = dict(rim=19, open=(81, 47, 42), frame=(15, 10, 9.5), ey=147, iris=50, slit=(8.5, 44), flame=(87, 78, 31), edge=4.2, seam=6.5, cut=.3, fine=.8)
MIDDLE = dict(rim=22, open=(86, 54, 48), frame=(0, 0, 0), ey=149, iris=57, slit=(9.5, 52), flame=(89, 80, 32), edge=5.5, seam=8, cut=0, fine=.6)
SMALL = dict(rim=26, open=(82, 50, 45), frame=(0, 0, 0), ey=150, iris=66, slit=(12, 54), flame=(90, 80, 33), edge=8, seam=11, cut=0, fine=.3)
TINY = dict(rim=31, open=(80, 50, 46), frame=(0, 0, 0), ey=152, iris=84, slit=(16, 60), flame=(92, 80, 34), edge=9, seam=14, cut=0, fine=0)


def rgb(text):
    return np.array([int(text[n:n + 2], 16) for n in (0, 2, 4)], float)


NIGHT = rgb("050b10")
PLATE = [(0, rgb("081a21")), (.5, rgb("12333d")), (1, rgb("2a6470"))]
GOLD = [(0, rgb("5c300a")), (.3, rgb("ad691b")), (.58, rgb("e9b045")), (.82, rgb("ffdf8e")), (1, rgb("fff8e0"))]
LID = [(0, rgb("0a2028")), (.5, rgb("1b4752")), (1, rgb("3f818a"))]
BLUE = [(0, rgb("a4f4ff")), (.35, rgb("2fc8ff")), (.75, rgb("0b74f2")), (1, rgb("0a3fb4"))]
ORANGE = [(0, rgb("fff0b0")), (.35, rgb("ffb02e")), (.75, rgb("ff6f14")), (1, rgb("c93a0c"))]
RED = [(0, rgb("ffc0a0")), (.35, rgb("ff4a3c")), (.75, rgb("ee1226")), (1, rgb("8f0418"))]
AMBER = [(0, rgb("fff6c0")), (.35, rgb("ffd24a")), (.75, rgb("f39a12")), (1, rgb("a85a08"))]
JADE_FIRE = [(0, rgb("0b9f78")), (.3, rgb("25e09c")), (.65, rgb("6bffc6")), (1, rgb("f2fff8"))]
GOLD_FIRE = [(0, rgb("e08a08")), (.3, rgb("ffc021")), (.65, rgb("ffe26a")), (1, rgb("fffdf0"))]
RED_FIRE = [(0, rgb("a81208")), (.3, rgb("ef3512")), (.65, rgb("ff7a2a")), (1, rgb("ffe0a0"))]
EMBER = [(0, rgb("1c5a4c")), (.3, rgb("2f7e69")), (.65, rgb("4b9c84")), (1, rgb("8cc8b2"))]


# ---- Tools

def ramp(t, colors):
    """The color at t, from 0 to 1, in a row of colors."""
    at = [p for p, _ in colors]
    return np.stack([np.interp(t, at, [c[n] for _, c in colors]) for n in range(3)], -1)


def step(a, b, v):
    """Goes softly from 0 at a to 1 at b."""
    t = np.clip((v - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


class Paint:
    """A picture of one place of the square. Colors are kept times their alpha, so nothing gets a fringe."""

    def __init__(self, place, scale):
        x, y, w, h = place
        self.fine = 2 if scale >= 1 else 4       # so many points for each pixel in both directions
        self.k = scale * self.fine
        self.y, self.x = (np.mgrid[:round(h * self.k), :round(w * self.k)] + .5) / self.k
        self.x += x
        self.y += y
        self.a = np.zeros(self.x.shape + (4,))

    def lay(self, color, alpha):
        """Lays a color over it, where alpha is 0 to 1."""
        alpha = np.clip(np.broadcast_to(alpha, self.x.shape), 0, 1)[..., None]
        color = np.broadcast_to(color, self.x.shape + (3,))
        self.a = self.a * (1 - alpha) + np.concatenate([color * alpha, 255 * alpha], -1)

    def cut(self, alpha):
        self.a = self.a * np.clip(alpha, 0, 1)[..., None]

    def inside(self, d):
        """1 where the distance to the edge is below 0. The points are fine, so half a point of softness is enough."""
        return np.clip(.5 - d * self.k, 0, 1)

    def done(self):
        h, w, n = self.a.shape[0] // self.fine, self.a.shape[1] // self.fine, self.fine
        return self.a.reshape(h, n, w, n, 4).mean((1, 3))


# ---- Shapes, as distances: below 0 is inside

def octagon(x, y, r, soft):
    """The shield with a corner on top, a little wider than high, its corners round by `soft`."""
    turn = np.arange(8) * np.pi / 4
    n = turn + np.pi / 8                        # the middle of each side
    reach = (r - soft / np.cos(np.pi / 8)) * np.cos(np.pi / 8)
    px, py = (x - OX) / 1.05, y - OY
    d = np.max([px * np.sin(a) - py * np.cos(a) for a in n], 0) - reach
    # Outside the corners the distance is the one to the corner.
    cx, cy = (r - soft / np.cos(np.pi / 8)) * np.sin(turn), -(r - soft / np.cos(np.pi / 8)) * np.cos(turn)
    side = (cx[1] - cx[0]) ** 2 + (cy[1] - cy[0]) ** 2
    far = np.full(x.shape, 1e9)
    for i in range(8):
        j = (i + 1) % 8
        t = np.clip(((px - cx[i]) * (cx[j] - cx[i]) + (py - cy[i]) * (cy[j] - cy[i])) / side, 0, 1)
        far = np.minimum(far, np.hypot(px - cx[i] - t * (cx[j] - cx[i]), py - cy[i] - t * (cy[j] - cy[i])))
    return np.where(d > 0, far, d) - soft


def almond(x, y, cy, w, up, down):
    """Two arcs that meet in a sharp corner on each side."""
    a, b = (w * w + up * up) / (2 * up), (w * w + down * down) / (2 * down)
    return np.maximum(np.hypot(x - OX, y - cy - a + up) - a, np.hypot(x - OX, y - cy + b - down) - b)


def bend(points, n=10):
    """A line through curves: a start, then two handles and an end for each."""
    out, a = [], np.array(points[0], float)
    for i in range(1, len(points), 3):
        b, c, d = (np.array(p, float) for p in points[i:i + 3])
        for t in np.arange(n) / n:
            out.append(a * (1 - t) ** 3 + 3 * b * t * (1 - t) ** 2 + 3 * c * t * t * (1 - t) + d * t ** 3)
        a = d
    return np.array(out)


def outline(x, y, p):
    """The distance to a closed line of any form."""
    far, odd = np.full(x.shape, 1e9), np.zeros(x.shape, bool)
    for a, b in zip(p, np.roll(p, -1, 0)):
        d = b - a
        t = np.clip(((x - a[0]) * d[0] + (y - a[1]) * d[1]) / max(d @ d, 1e-9), 0, 1)
        far = np.minimum(far, (x - a[0] - t * d[0]) ** 2 + (y - a[1] - t * d[1]) ** 2)
        if a[1] != b[1]:
            odd ^= ((a[1] > y) != (b[1] > y)) & (x < d[0] * (y - a[1]) / d[1] + a[0])
    return np.where(odd, -1, 1) * np.sqrt(far)


# ---- The parts

def metal(p, d, thick, cut):
    """A golden band with a ridge in the middle, lit from the upper left. d is 0 at its outer edge and -thick at the inner one.
    cut: how deep the ridge is. On a small icon it would only make some pixels lighter than the others, so there the band is even."""
    gy, gx = np.gradient(d)
    size = np.maximum(np.hypot(gx, gy), 1e-9)
    light = -(gx * .5 + gy * .87) / size        # 1: the side looks to the light
    t = np.clip(-d / thick, 0, 1)
    ridge = step(.40, .60, t)                   # the outer slope, then the inner one
    shade = .56 + .30 * light * (1 - ridge) - .36 * light * ridge
    shade += .16 * np.exp(-((t - .46) / .07) ** 2)
    shade -= .16 * step(.8, 1, t) + .10 * step(.14, 0, t)
    shade = shade * cut + (.60 + .15 * light) * (1 - cut)
    p.lay(ramp(shade, GOLD), p.inside(d) * p.inside(-d - thick))


def shield(z, scale):
    """The rim, the plate and the frame of the eye, with a hole for the eye. The upper lid throws its shadow into the hole."""
    p = Paint((0, 0, 256, 256), scale)
    d = octagon(p.x, p.y, 112, 9)
    w, up, down = z["open"]
    hole = almond(p.x, p.y, z["ey"], w, up, down)
    gy, gx = np.gradient(d)
    light = -(gx * .5 + gy * .87) / np.maximum(np.hypot(gx, gy), 1e-9)
    # The plate is cut like a stone: each side has its own light. Beside the rim lies a shadow.
    shade = .42 + .17 * light - .34 * step(-z["rim"] - 13, -z["rim"], d) + .12 * step(60, 0, np.hypot(p.x - 128, p.y - 84))
    p.lay(ramp(shade, PLATE), p.inside(d + 1))
    metal(p, d, z["rim"], z["cut"])
    fw, fu, fd = z["frame"]
    if fw:
        edge = almond(p.x, p.y, z["ey"], w + fw, up + fu, down + fd)
        p.lay(NIGHT, .75 * step(9, 0, edge) * p.inside(d + z["rim"]))
        thick = np.maximum(hole - edge, .5)     # it runs out thinly at the corners
        metal(p, edge, thick, z["cut"])
    else:
        p.lay(NIGHT, .8 * step(8, 0, hole) * p.inside(d + z["rim"]))
    p.cut(p.inside(-hole))
    # The shadow lies below what is there already.
    dark = .62 * step(z["ey"] - up * .15, z["ey"] - up * 1.02, p.y) * p.inside(hole - 1) * (.6 + .4 * z["fine"])
    rest = Paint((0, 0, 256, 256), scale)
    rest.lay(NIGHT, dark)
    p.a = p.a + rest.a * (1 - p.a[..., 3:] / 255)
    return p.done()


def iris(z, scale, left, right):
    """The eye without its lids. It is wider than the opening, because it looks to the sides."""
    p = Paint(IRIS, scale)
    x, y = p.x - OX, p.y - z["ey"]
    r = np.hypot(x, y) / z["iris"]
    p.lay(NIGHT, 1)
    split = step(-3, 3, x)[..., None]
    both = lambda t: ramp(t, left) * (1 - split) + ramp(t, right) * split
    p.lay(both(np.full(x.shape, .8)), .24 * np.exp(-np.maximum(r - 1, 0) * 3))                 # its light on the dark of the eye
    sw, sh = z["slit"]
    arc = (sw * sw + sh * sh) / (2 * sw)
    slit = np.where(np.abs(y) < sh, np.hypot(np.abs(x) + arc - sw, y) - arc, np.hypot(x, np.abs(y) - sh))   # two arcs, sharp above and below
    t = np.clip(r, 0, 1) * .95 - .10 * step(-.2, 1, y / z["iris"])                                   # brighter below, like glass
    color = both(np.clip(t, 0, 1))
    if z["fine"] == 1:                          # soft rays, only where there is room for them
        turn = np.arctan2(y, x)
        color = color * (1 + .06 * np.cos(turn * 36 + 1.5 * np.sin(turn * 5)) * step(.2, .5, r) * step(1, .6, r))[..., None]
    p.lay(np.clip(color, 0, 255), p.inside((r - 1) * z["iris"]))
    p.lay(NIGHT, (.2 + .6 * z["fine"]) * step(.70, 1.0, r) * p.inside((r - 1) * z["iris"]))
    p.lay(both(np.zeros(x.shape)), (.85 * z["fine"]) * np.exp(-np.maximum(slit, 0) / 2.6))           # the bright edge of the pupil
    p.lay(NIGHT, p.inside(slit))
    if z["fine"] > .5:
        gx, gy = x + z["iris"] * .45, y + z["iris"] * .43
        glint = np.hypot((gx * .8 - gy * .6) / 1.55, gx * .6 + gy * .8) / (z["iris"] * .12)
        p.lay(np.array([255., 255, 255]), .9 * step(1.12, .8, glint))
    # What never comes into the opening would only make the file larger.
    side = 12 if z["fine"] else 16             # so far it moves in src/Emblem.cs
    p.cut(p.inside(np.min([almond(p.x - to, p.y, z["ey"], *z["open"]) for to in np.linspace(-side, side, 5)], 0) - 3))
    return p.done()


def lids(z, scale, closed):
    """The closed lids, or the upper lid down to the middle of the eye."""
    p = Paint(LIDS, scale)
    w, up, down = z["open"]
    x, y = (p.x - OX) / w, p.y - z["ey"]
    s = z["seam"]
    sag = (15 if closed else 5) * (1 - x * x) - (0 if closed else 4)            # the edge of the lid
    d = y - sag
    dome = .55 - .45 * x * x + .30 * step(-up * .9, -up * .35, y - sag) - .42 * step(-20, 2, d)
    dome = dome + .12 * step(.5, -.8, x)
    if closed:
        below = .30 - .30 * step(0, down * .8, d) - .15 * x * x
        p.lay(ramp(np.where(d < 0, dome, below), LID), 1)
    else:
        p.lay(ramp(dome, LID), p.inside(d))
        p.lay(NIGHT, .7 * step(14, 0, d) * (1 - p.inside(d)))
    # The edge itself: a golden sickle that runs out to the sides.
    thick = s * np.sqrt(np.clip(1 - (x / (.86 if closed else 1.02)) ** 2, 0, 1)) + .01
    band = np.abs(d) - thick / 2
    p.lay(NIGHT, .75 * step(s * .9 + 2, 0, band))
    p.lay(ramp(np.clip(.80 - .45 * (d / thick + .5) + .12 * step(.5, -.6, x), 0, 1), GOLD), p.inside(band))
    p.cut(p.inside(np.minimum(almond(p.x, p.y, z["ey"], *z["open"]), almond(p.x, p.y + 16, z["ey"], *z["open"])) - 4))
    return p.done()


FULL = [(.02, 0), (-.50, .01), (-.98, .16), (-.94, .46), (-.92, .62), (-.74, .72), (-.80, 1.0), (-.58, .90), (-.44, .78), (-.42, .62),
        (-.42, .92), (.02, 1.06), (-.02, 1.52), (.30, 1.24), (.44, 1.04), (.42, .74), (.54, .80), (.62, .92), (.60, 1.14),
        (.86, .92), (1.02, .70), (.96, .42), (.90, .14), (.50, 0), (.02, 0)]
PLAIN = [(0, 0), (-.60, 0), (-1, .16), (-.96, .46), (-.90, .82), (-.16, .92), (-.04, 1.5), (.34, 1.14), (1.02, .90), (.98, .46), (.94, .14), (.56, 0), (0, 0)]


def flame(z, scale, colors, n=0, large=1):
    """A flame with a dark edge, so that it stands off the gold. n: one of four pictures of its swaying."""
    p = Paint(FLAME, scale)
    foot, high, wide = z["flame"]
    high, wide = high * large, wide * large
    line = bend(FULL if z["fine"] > .5 else PLAIN)
    up = line[:, 1]
    turn = n * np.pi / 2
    # It leans, the tip more than the foot, and a wave runs up through it.
    lean = .17 * up ** 1.5 * np.sin(turn) + .08 * up * (np.sin(up * 5 + turn) - np.sin(up * 5))
    grow = 1 + .04 * np.sin(turn + 1.2)
    line = np.stack([OX + (line[:, 0] + lean) * wide, foot - up * high * .63 * grow], -1)
    d = outline(p.x, p.y, line)
    tall = np.clip((foot - p.y) / high, 0, 1)
    if z["fine"] == 1:
        glow = .5 * step(11, 0, d) * step(-6, -20, octagon(p.x, p.y, 112, 9) + 8)
        p.lay(colors[1][1], glow)
    p.lay(NIGHT, p.inside(d - z["edge"] * (1 - .7 * step(.35, .95, tall))))           # thinner at the tips, or they would look blunt
    # Bright in its heart, deep at its edge.
    heart = np.hypot((p.x - OX) / (wide * .62), (p.y - foot + high * .24) / (high * .46))
    t = .10 + .44 * step(0, wide * .34, -d) + .50 * step(1.25, 0, heart) - .06 * step(.35, 1, tall)
    if z["fine"] < .5:
        t = .34 + .16 * step(0, wide * .3, -d) + .45 * step(1.05, .2, heart)
    p.lay(ramp(np.clip(t, 0, 1), colors), p.inside(d))
    return p.done()


# ---- The sheet

def drawing(job):
    """One of the five drawings with all its layers in their places. src/Emblem.cs knows these places."""
    z, scale = job
    out = np.zeros((round(440 * scale), round(656 * scale), 4))

    def put(a, x, y):
        x, y = round(x * scale), round(y * scale)
        out[y:y + a.shape[0], x:x + a.shape[1]] = a
    put(shield(z, scale), 0, 0)
    for n, (a, b) in enumerate(((BLUE, ORANGE), (RED, RED), (AMBER, AMBER))):
        put(iris(z, scale, a, b), 256, n * 112)
    put(lids(z, scale, True), 472, 0)
    put(lids(z, scale, False), 472, 112)
    put(flame(z, scale, EMBER, large=.6), 472, 224)
    put(flame(z, scale, RED_FIRE, 3), 554, 224)
    for n in range(4):
        put(flame(z, scale, JADE_FIRE, n), n * 82, 336)
        put(flame(z, scale, GOLD_FIRE, n), (n + 4) * 82, 336)
    return out


def image(a, steps=2):
    """From colors times alpha to a usual picture. With fewer steps of color the file is much smaller, and nobody sees the difference."""
    alpha = a[..., 3:]
    color = np.where(alpha > .5, a[..., :3] * 255 / np.maximum(alpha, .5), 0)
    return Image.fromarray(np.concatenate([(color / steps).round() * steps, alpha], -1).round().clip(0, 255).astype(np.uint8), "RGBA")


def whole(k):
    """The watching eye with the large flame, put together as in src/Emblem.cs."""
    out = np.zeros((256 * k, 256 * k, 4))
    for (x, y, w, h), top in ((IRIS, iris(LARGE, k, BLUE, ORANGE)), ((0, 0, 256, 256), shield(LARGE, k)), (FLAME, flame(LARGE, k, JADE_FIRE))):
        below = out[y * k:(y + h) * k, x * k:(x + w) * k]
        if w == IRIS[2]:                        # only what lies in the opening
            at = Paint(IRIS, k)
            at.lay(NIGHT, at.inside(almond(at.x, at.y, LARGE["ey"], *LARGE["open"]) - 2))
            top = top * at.done()[..., 3:] / 255
        below[:] = top + below * (1 - top[..., 3:] / 255)
    return out


if __name__ == "__main__":
    with ProcessPoolExecutor(6) as pool:
        big = pool.submit(whole, 3)
        large, *others = pool.map(drawing, [(LARGE, 1), (MEDIUM, .5), (MIDDLE, .5), (SMALL, .5), (TINY, .5)])
        big = big.result()
    sheet = Image.new("RGBA", (656, 880))
    sheet.paste(image(large), (0, 0))
    for n, a in enumerate(others):
        sheet.paste(image(a, 4), (n % 2 * 328, 440 + n // 2 * 220))
    for im, file in ((sheet, DOCS.parent / "src" / "emblem.png"), (image(big), DOCS / "art" / "emblem.png")):
        im.save(file, optimize=True)
        print(f"{file.name}: {im.width} x {im.height}, {file.stat().st_size / 1024:.0f} KB")
