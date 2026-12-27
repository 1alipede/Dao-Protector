"""Makes the pictures of the README. Run it from any folder:  python docs/make.py

It needs Python with Pillow and numpy, and the fonts of Windows. All numbers in the pictures are made up. What it draws comes from
test/pictures/, which the tests write. Run these first, from the folder of the project:
    test/EmblemTest.exe messages test/pictures
    test/EmblemTest.exe moods docs/emblem
    test/WindowTest.exe film test/pictures/film 130
    test/WindowTest.exe pictures 200
Names after it, such as "banner alerts", make only those.
"""
import datetime
import json
import math
import re
import struct
import sys
from pathlib import Path

import numpy as np
from PIL import GifImagePlugin, Image, ImageDraw, ImageFilter, ImageFont

APP = "Dao Protector"
HAN = "\u62a4\u9053\u8005"
TAGLINE = "Watches your training. Tends your cauldron."

DOCS = Path(__file__).resolve().parent
SHOTS = DOCS.parent / "test" / "pictures"
EMBLEM = DOCS / "art" / "emblem.png"           # docs/emblem.py draws it
FONTS = Path("C:/Windows/Fonts")

# The colors of src/Ink.cs
BACK, LINE, TEXT, DIM = (9, 13, 14), (38, 51, 55), (234, 242, 238), (134, 153, 152)
JADE, GOLD = (60, 226, 164), (255, 210, 98)


# ---- Helpers

def font(name, size, style=None):
    f = ImageFont.truetype(str(FONTS / name), round(size))
    if style:
        f.set_variation_by_name(style)
    return f


def ramp(w, h, stops, across=True):
    """A straight color ramp. stops: (place 0 to 1, color)."""
    t = np.linspace(0, 1, w if across else h)
    row = np.stack([np.interp(t, [s[0] for s in stops], [s[1][c] for s in stops]) for c in range(3)], -1)
    a = np.repeat(row[None], h, 0) if across else np.repeat(row[:, None], w, 1)
    return Image.fromarray(a.round().astype(np.uint8), "RGB")


def spaced(text, f, gap):
    """Text with space between the letters, as a mask. Its height is the line height of the font."""
    w = sum(f.getlength(c) for c in text) + gap * (len(text) - 1)
    m = Image.new("L", (math.ceil(w) + 4, sum(f.getmetrics())), 0)
    d, x = ImageDraw.Draw(m), 0
    for c in text:
        d.text((x, 0), c, 255, font=f)
        x += f.getlength(c) + gap
    return m


def far(shape, cx, cy):
    """The distance of each pixel from a point."""
    y, x = np.ogrid[:shape[0], :shape[1]]
    return np.hypot(x + .5 - cx, y + .5 - cy)


def cover(a, color, alpha):
    """Lays a color over a float picture."""
    return a + (np.array(color, float) - a) * np.clip(alpha, 0, 1)[..., None]


def picture(a):
    return Image.fromarray(np.clip(a, 0, 255).round().astype(np.uint8), "RGB")


def emblem(size):
    """The emblem from its large picture."""
    return Image.open(EMBLEM).convert("RGBA").resize((size, size), Image.LANCZOS)


def save(im, name, **how):
    im.save(DOCS / name, **how)
    print(f"docs/{name}: {im.width} x {im.height}, {(DOCS / name).stat().st_size / 1024:.0f} KB")


# ---- docs/banner.png, twice as large as it is shown

def banner():
    w, h, cx, cy = 2560, 800, 500, 396
    a = np.empty((h, w, 3))
    a[:] = BACK
    d = far((h, w), cx, cy)
    a = cover(a, (26, 58, 52), np.clip(1 - d / 760, 0, 1) ** 1.4)
    a = cover(a, (52, 40, 18), .35 * np.clip(1 - far((h, w), 1560, 420) / 900, 0, 1) ** 1.6)
    grid = np.zeros((h, w))
    grid[:, ::64] = grid[::64, :] = 1
    a = cover(a, DIM, grid * .07)

    # The ticks of the window around the emblem.
    whole, a, d = a, a[:, :2 * cx], d[:, :2 * cx]
    turn = np.degrees(np.arctan2(np.arange(h)[:, None] + .5 - cy, np.arange(2 * cx)[None] + .5 - cx))
    for n in range(72):
        off = np.abs((turn - n * 5 - 3 + 180) % 360 - 180)
        large = n % 6 == 0
        line = np.clip((3 if large else 1.4) + .5 - np.radians(off) * d, 0, 1) * (np.abs(d - (362 if large else 356)) < (20 if large else 14))
        a = cover(a, GOLD if large else JADE, line * (.75 if large else .35))
    whole[:, :2 * cx] = a

    im = picture(whole).convert("RGBA")
    size = 672
    sign, at = emblem(size), (cx - size // 2, cy - round(size * .53))
    glow = Image.new("RGBA", im.size, JADE + (0,))
    mask = Image.new("L", im.size, 0)
    mask.paste(sign.getchannel("A").crop((0, 0, size, round(size * .27))), at)
    glow.putalpha(mask.filter(ImageFilter.GaussianBlur(44)).point(lambda v: round(v * .5)))
    im.alpha_composite(glow)
    im.alpha_composite(sign, at)

    lines = [spaced(s, font("bahnschrift.ttf", 148, "SemiBold"), 18) for s in APP.upper().split(" ", 1)]
    x, y = 1020, 170
    wide = max(m.width for m in lines)
    for n, m in enumerate(lines):
        paint = ramp(wide, m.height, [(0, JADE), (1, TEXT)] if n == 0 else [(0, TEXT), (1, GOLD)])
        im.paste(paint.crop((0, 0, m.width, m.height)), (x, y + 158 * n), m)
    # The Chinese name stands beside the first word.
    m = spaced(HAN, font("msyhbd.ttc", 108), 16)
    im.paste(ramp(m.width, m.height, [(0, GOLD), (1, (214, 142, 54))]), (x + lines[0].width + 62, y - 5), m)
    m = spaced(TAGLINE, font("bahnschrift.ttf", 48, "Regular"), 1.8)
    im.paste(DIM, (x + 9, y + 158 * len(lines) + 38), m)
    im.paste(ramp(w, 8, [(0, JADE), (1, GOLD)]), (0, h - 8))
    save(im.convert("RGB"), "banner.png", optimize=True)


# ---- docs/preview.gif: one round of the window, out of test/pictures/film/

DELAY = 30                                      # ms for each picture. A GIF only knows steps of 10
CALM = 4                                        # a pixel stays as it is while it is off by no more than this


# These have their own places, so that letters keep their color: the other colors of src/Ink.cs, and the ramps of the two large buttons.
RED, GREEN = ((210, 53, 73), (130, 37, 50)), ((52, 190, 138), (34, 119, 90))
FIXED = [BACK, LINE, TEXT, DIM, JADE, GOLD, (17, 24, 27), (79, 216, 255), (255, 112, 61), (140, 216, 92), (255, 62, 86), (255, 146, 72)]
FIXED += [tuple(round(a + (b - a) * n / 7) for a, b in zip(*ends)) for ends in (RED, GREEN) for n in range(8)]


def colors(films):
    """One palette for all pictures, so that what stands still does not flicker. It has 255 colors. The last place is for "as before"."""
    some = np.concatenate([f.reshape(-1, 3) for f in films[::6]])
    # The large button and the smooth light count more: they show stripes when they get too few colors.
    tone, count = np.unique(some @ [65536, 256, 1], return_counts=True)
    count = np.ceil(count ** .5 / 2).astype(int)
    tone = np.repeat(tone, count)
    tone = np.resize(tone, (math.ceil(len(tone) / 1000), 1000))
    sheet = Image.fromarray(np.stack([tone >> 16, tone >> 8 & 255, tone & 255], -1).astype(np.uint8), "RGB")
    free = 255 - len(FIXED)
    return np.concatenate([np.array(sheet.quantize(free, Image.Quantize.MEDIANCUT, kmeans=1).getpalette()[:3 * free]).reshape(-1, 3), FIXED])


WEIGHT = np.array([3, 4, 2]) ** .5              # how much the eye sees of red, green and blue
BUSY = .25                                      # a pixel moves when it changes in more than this share of the pictures
APART = 40                                      # two colors are mixed only when they are this close, so that nobody sees the dots
# Where each of 8 x 8 pixels changes to the second color. It depends only on the place, so what stands still does not flicker.
GRID = np.array([[0]])
for _ in range(3):
    GRID = np.block([[4 * GRID, 4 * GRID + 2], [4 * GRID + 3, 4 * GRID + 1]])
GRID = (GRID + .5) / 64


def mixed(tones, table):
    """For each color the nearest one in the table, a second one next to it, and how much of the second brings the mix closest."""
    out, places = np.empty((len(tones), 3), np.float32), table * WEIGHT
    for n in range(0, len(tones), 4000):
        t = tones[n:n + 4000] * WEIGHT
        one = ((t[:, None] - places[None]) ** 2).sum(-1).argmin(1)
        off, way = t - places[one], places[None] - places[one][:, None]
        long = (way ** 2).sum(-1)
        part = np.clip((way * off[:, None]).sum(-1) / np.maximum(long, 1e-9), 0, .5)
        part[long > APART ** 2] = 0
        rest = ((off[:, None] - part[..., None] * way) ** 2).sum(-1) + long * part * .02
        two = rest.argmin(1)
        out[n:n + 4000] = np.stack([one, two, part[np.arange(len(t)), two]], -1)
    return out


def preview():
    files = sorted((SHOTS / "film").glob("[0-9]*.png"))
    films = [np.asarray(Image.open(f).convert("RGB")) for f in files]

    table = colors(films)
    known = np.full(1 << 24, -1, np.int32)      # the row in `mix` for each color
    mix = np.empty((0, 3), np.float32)
    high, wide = films[0].shape[:2]
    # Nothing is mixed where the picture moves most of the time: nobody sees stripes there, and the dots would double the file.
    moves = sum((a != b).any(-1).astype(int) for a, b in zip(films[::3], films[1::3])) > len(films) / 3 * BUSY
    grid = np.where(moves, 1, np.tile(GRID, (high // 8 + 1, wide // 8 + 1))[:high, :wide])
    palette = table.astype(np.uint8).tobytes() + bytes(3)
    parts = [b"GIF89a", struct.pack("<HHBBB", wide, high, 0xF7, 0, 0), palette, b"!\xff\x0bNETSCAPE2.0\x03\x01\0\0\0"]
    last = None
    for f in films:
        code = f.astype(int) @ [65536, 256, 1]
        new = np.unique(code)
        new = new[known[new] < 0]
        known[new] = np.arange(len(new)) + len(mix)
        mix = np.concatenate([mix, mixed(np.stack([new >> 16, new >> 8 & 255, new & 255], -1), table)])
        one = mix[known[code]]
        now = np.where(grid < one[..., 2], one[..., 1], one[..., 0]).astype(np.uint8)
        x = y = 0
        draw = now
        if last is not None:
            # Only what changed is drawn, inside the smallest box around it.
            other = (now != last) & (np.abs(table[last] - f).max(-1) > CALM)
            now = np.where(other, now, last)
            down, across = np.flatnonzero(other.any(1)), np.flatnonzero(other.any(0))
            y, x = down[0], across[0]
            draw = np.where(other, now, 255).astype(np.uint8)[y:down[-1] + 1, x:across[-1] + 1]
        last = now
        parts += GifImagePlugin.getdata(Image.fromarray(draw, "P"), (int(x), int(y)), duration=DELAY, transparency=255, disposal=1)
    (DOCS / "preview.gif").write_bytes(b"".join(parts) + b";")
    size = (DOCS / "preview.gif").stat().st_size
    print(f"docs/preview.gif: {wide} x {high}, {len(films)} frames, {len(films) * DELAY / 1000:.2f} s, {size / 1024:.0f} KB")


# ---- docs/log.png: the page of the log, out of the picture of the whole window at 200 %

def log():
    save(Image.open(SHOTS / "log-200.png").convert("RGB").crop((0, 984, 880, 1352)), "log.png", optimize=True)


# ---- docs/pages.png: the pages Watch, Auto and Totals, out of the pictures of the whole window at 200 %

def pages():
    shots = [Image.open(SHOTS / f"watch-{n}-200.png").convert("RGB").crop((0, 984, 880, 1352)) for n in ("signs", "auto", "totals")]
    out = Image.new("RGB", (880 * 3 + 48, 368), BACK)
    for n, shot in enumerate(shots):
        out.paste(shot, (n * 904, 0))
    save(out.resize((out.width * 2 // 3, out.height * 2 // 3), Image.LANCZOS), "pages.png", optimize=True)


# ---- docs/pillpage.png: the page of Auto Pills, out of the picture of the whole window at 200 %

def pillpage():
    save(Image.open(SHOTS / "watch-pills-boosts-200.png").convert("RGB").crop((0, 984, 880, 1352)), "pillpage.png", optimize=True)


# ---- docs/macro.png: a macro that plays, and the settings

def macro():
    shots = [Image.open(SHOTS / (n + "-200.png")).convert("RGB") for n in ("macro-play", "settings")]
    sheet = Image.new("RGB", (shots[0].width * 2 + 32, shots[0].height), BACK)
    for n, shot in enumerate(shots):
        sheet.paste(shot, (n * (shot.width + 32), 0))
    save(sheet.resize((sheet.width * 3 // 4, sheet.height * 3 // 4), Image.LANCZOS), "macro.png", optimize=True)


# ---- docs/small.png: the small window in the three parts

def small():
    shots = [Image.open(SHOTS / ("small-" + n + "-200.png")).convert("RGB") for n in ("watch-qi", "grade-perfect", "macro-play")]
    sheet = Image.new("RGB", (shots[0].width, shots[0].height * 3 + 32), (30, 33, 36))
    for n, shot in enumerate(shots):
        sheet.paste(shot, (0, n * (shot.height + 16)))
    save(sheet, "small.png", optimize=True)


# ---- docs/alerts.png and docs/pills.png: the messages as Discord shows them in dark mode

S = 2                                           # twice as large as it is shown
PAGE, EMBED, CODE, EDGE = (49, 51, 56), (43, 45, 49), (30, 31, 34), (63, 65, 71)
WHITE, BODY, GREY, BLURPLE = (242, 243, 245), (219, 222, 225), (148, 155, 164), (88, 101, 242)


def wrap(text, f, width):
    lines = [""]
    for word in text.split(" "):
        longer = (lines[-1] + " " + word).strip()
        if lines[-1] and f.getlength(longer) > width:
            lines.append(word)
        else:
            lines[-1] = longer
    return lines


def clock(text):
    """The times of Discord in the zone of the reader, here with the made-up day of the tests."""
    def one(m):
        at = datetime.datetime.fromtimestamp(int(m.group(1)))
        if m.group(2) == "t":
            return at.strftime("%I:%M %p").lstrip("0")
        minutes = round((at - datetime.datetime(2026, 1, 1, 14, 35, 10)).total_seconds() / 60)
        return f"in {round(minutes / 60)} hours" if minutes >= 90 else f"in {minutes} minutes"
    return re.sub(r"<t:(\d+):([tR])>", one, text)


SIGN = re.compile("[\U0001F300-\U0001FAFF\u2300-\u27BF\u2B00-\u2BFF]\ufe0f?")


def message(body, time):
    """One message with its card. 480 wide, as high as it needs."""
    card = body["embeds"][0]
    fields, ping = card.get("fields", []), "content" in body
    plain, strong, mono = font("segoeui.ttf", 14 * S), font("seguisb.ttf", 14 * S), font("consola.ttf", 13.5 * S)
    title, small, tag = font("seguisb.ttf", 16 * S), font("segoeui.ttf", 12 * S), font("seguisb.ttf", 10 * S)
    im = Image.new("RGB", (480 * S, 1600 * S), PAGE)
    d = ImageDraw.Draw(im)
    left, right = 56, 470                       # the card
    x, inner = left + 16, right - left - 32

    def write(at, words, f, color):
        d.text((at[0] * S, at[1] * S), words, color, font=f, anchor="ls")

    def rich(at, words, f, color, size):
        """Words with signs and **bold** parts."""
        tx, bold = at[0], False
        for part in re.split(r"(\*\*)", words):
            if part == "**":
                bold = not bold
                continue
            last = 0
            for m in list(SIGN.finditer(part)) + [None]:
                text = part[last:m.start() if m else len(part)]
                use = strong if bold else f
                write((tx, at[1]), text, use, WHITE if bold else color)
                tx += use.getlength(text) / S
                if m:
                    e = font("seguiemj.ttf", size * S)
                    d.text((tx * S, at[1] * S), m.group(0)[0], WHITE, font=e, anchor="ls", embedded_color=True)
                    tx += e.getlength(m.group(0)[0]) / S
                    last = m.end()

    def lines(text, width):
        return [w for part in clock(text).split("\n") for w in wrap(part, plain, width * S)]

    def height(field):
        if field["value"].startswith("```"):
            return 24 + 14 + 18 * len(field["value"].strip("`\n").split("\n")) + 6
        return 24 + 20 * len(lines(field["value"], inner))

    # First how high it is, then the card, then the words.
    rows, line = [], []
    for field in fields:
        if field["inline"] and line and line[0]["inline"] and len(line) < 3:
            line.append(field)
        else:
            line = [field]
            rows.append(line)
    about = lines(card["description"], inner)
    foot, view = card.get("footer"), 116 if "image" in card else 0
    high = 16 + 28 + 20 * len(about) + 6 + sum(max(map(height, row)) + 8 for row in rows) + 10
    high += (view + 8 if view else 0) + (20 if foot else 0)
    top = 52 if ping else 28
    color = card["color"]
    d.rounded_rectangle([left * S, top * S, right * S, (top + high) * S], 4 * S, (color >> 16, color >> 8 & 255, color & 255))
    d.rounded_rectangle([(left + 4) * S, top * S, right * S, (top + high) * S], 4 * S, EMBED)
    d.rectangle([(left + 4) * S, top * S, (left + 8) * S, (top + high) * S], EMBED)

    d.ellipse([0, 4 * S, 40 * S, 44 * S], (16, 27, 30))
    face = emblem(36 * S)
    im.paste(face, (2 * S, 5 * S), face)
    name = body.get("username", APP)
    write((left, 18), name, title, WHITE)
    at = left + title.getlength(name) / S + 6
    d.rounded_rectangle([at * S, 5 * S, (at + 28) * S, 20 * S], 3 * S, BLURPLE)
    d.text(((at + 14) * S, 12.5 * S), "APP", (255, 255, 255), font=tag, anchor="mm")
    write((at + 35, 18), time, small, GREY)
    if ping:
        d.rounded_rectangle([left * S, 25 * S, left * S + plain.getlength("@you") + 6 * S, 46 * S], 3 * S, (60, 66, 112))
        write((left + 3, 40), "@you", plain, (201, 205, 251))

    y = top + 16
    rich((x, y + 18), card["title"], title, WHITE, 15)
    y += 28
    for words in about:
        rich((x, y + 14), words, plain, BODY, 13)
        y += 20
    y += 6
    for row in rows:
        for n, field in enumerate(row):
            fx = x + n * inner / 3
            write((fx, y + 16), field["name"], strong, WHITE)
            if field["value"].startswith("```"):
                code = field["value"].strip("`\n").split("\n")
                d.rounded_rectangle([fx * S, (y + 24) * S, (x + inner) * S, (y + 38 + 18 * len(code)) * S], 4 * S, CODE, EDGE, S)
                for i, words in enumerate(code):
                    write((fx + 9, y + 24 + 20 + 18 * i), words, mono, BODY)
            else:
                for i, words in enumerate(lines(field["value"], inner / (3 if field["inline"] else 1))):
                    rich((fx, y + 24 + 13 + 20 * i), words, plain, BODY, 13)
        y += max(map(height, row)) + 8
    if view:
        im.paste(ramp(inner * S, view * S, [(0, (24, 44, 50)), (1, (52, 42, 26))]), (x * S, y * S))
        d.text(((x + inner / 2) * S, (y + view / 2) * S), "Picture of your stats" if "fields" in card else "Picture of your game", GREY, font=plain, anchor="mm")
        y += view + 8
    if foot:
        write((x, y + 10), foot["text"], small, GREY)
    return im.crop((0, 0, im.width, (top + high) * S + 1))


def page(name, cells, columns=2):
    """Messages in columns. cells: (heading, file in test/pictures without its ending, time)."""
    made = [(head, message(json.loads((SHOTS / f"{file}.json").read_text(encoding="utf-8-sig")), time)) for head, file, time in cells]
    rows = [made[n:n + columns] for n in range(0, len(made), columns)]
    highs = [max(m.height for _, m in row) + 68 * S for row in rows]
    im = Image.new("RGB", ((24 + 504 * columns) * S, sum(highs) + 4 * S), PAGE)
    d, y = ImageDraw.Draw(im), 0
    for row, high in zip(rows, highs):
        for n, (head, m) in enumerate(row):
            x = (24 + 504 * n) * S
            d.text((x, y + 20 * S), head, GREY, font=font("segoeui.ttf", 12 * S))
            im.paste(m, (x, y + 48 * S))
        y += high
    save(im, name, optimize=True)


def alerts():
    page("alerts.png", [("NO GAIN FOR THE TIME YOU CHOSE", "alert-stopped", "2:36 PM"), ("ROBLOX IS MINIMIZED", "alert-minimized", "2:36 PM"),
                        ("THE GAME LOST ITS CONNECTION", "alert-lost", "2:36 PM"), ("YOUR GAINS ARE BACK", "alert-back", "2:41 PM")])


def cards():
    page("status.png", [("STATUS CARD", "card-status", "2:36 PM")], 1)
    page("autopills.png", [("AFTER IT TOOK PILLS", "card-taken", "2:36 PM"), ("AFTER THE STRONGEST ONE", "card-topped", "2:58 PM"), ("AFTER YOU SWITCHED TO QI", "card-rested", "2:36 PM"), ("NO PILLS LEFT", "card-empty", "2:36 PM"), ("THE GAME DID NOT TAKE IT", "card-refused", "2:36 PM")])
    page("choices.png", [("A BOOST IS MISSING", "card-held", "2:36 PM"), ("THE BOOSTS ARE BACK", "card-back", "2:51 PM"), ("NO QI PILL RUNS", "card-fortune", "2:36 PM")])
    page("herbs.png", [("AFTER YOU PLANTED", "card-planted", "2:36 PM"), ("READY TO HARVEST", "card-ripe", "9:47 PM")])


def pills():
    # One message, changed later: the time stays.
    page("pills.png", [("WHILE IT BREWS", "card-refining", "2:36 PM"), ("AFTER THE RUN", "card-finished", "2:36 PM")])


if __name__ == "__main__":
    every = {"banner": banner, "preview": preview, "log": log, "pages": pages, "pillpage": pillpage, "macro": macro, "small": small, "alerts": alerts, "cards": cards, "pills": pills}
    for name in sys.argv[1:] or every:
        every[name]()
