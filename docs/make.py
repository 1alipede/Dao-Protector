"""Makes the pictures of the README. Run it from any folder:  python docs/make.py

It needs Python with Pillow and numpy, and the fonts of Windows. All numbers in the pictures are made up. What it draws comes from
test/pictures/, which the tests write. Run these first, from the folder of the project:
    test/EmblemTest.exe messages test/pictures
    test/WindowTest.exe art test/pictures/art
    test/WindowTest.exe film test/pictures/film
    for each theme, 0 to 5:  test/WindowTest.exe theme 0 200
Names after it, such as "banner alerts", make only those.
"""
import datetime
import json
import math
import re
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageOps

APP = "Dao Protector"

DOCS = Path(__file__).resolve().parent
SHOTS = DOCS.parent / "test" / "pictures"
THEME = DOCS.parent / "src" / "theme"
FONTS = Path("C:/Windows/Fonts")
LOOKS = ["Moon", "Ink", "Blade", "Incense", "Talisman", "Lilies"]
BACK, TEXT, DIM, RED = (10, 8, 8), (242, 232, 216), (160, 146, 134), (207, 66, 48)


# ---- Helpers

def font(name, size):
    return ImageFont.truetype(str(name if isinstance(name, Path) else FONTS / name), round(size))


def ramp(w, h, stops):
    """A straight color ramp. stops: (place 0 to 1, color)."""
    t = np.linspace(0, 1, w)
    row = np.stack([np.interp(t, [s[0] for s in stops], [s[1][c] for s in stops]) for c in range(3)], -1)
    return Image.fromarray(np.repeat(row[None], h, 0).round().astype(np.uint8), "RGB")


def spaced(text, f, gap):
    """Text with space between the letters, as a mask. Its height is the line height of the font."""
    m = Image.new("L", (math.ceil(sum(f.getlength(c) for c in text) + gap * (len(text) - 1)) + 4, sum(f.getmetrics())), 0)
    d, x = ImageDraw.Draw(m), 0
    for c in text:
        d.text((x, 0), c, 255, font=f)
        x += f.getlength(c) + gap
    return m


def emblem(size):
    """The icon of the app."""
    return Image.open(THEME / "icon-moon-256.png").convert("RGBA").resize((size, size), Image.LANCZOS)


def shot(theme, name):
    """One page of a theme, at 200 %."""
    return Image.open(next(SHOTS.glob(f"theme{theme}-*-{name}-200.png"))).convert("RGB")


def rounded(im, r):
    """With round corners, and nothing behind them."""
    m = Image.new("L", (im.width * 4, im.height * 4), 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, m.width - 1, m.height - 1], r * 4, 255)
    im = im.convert("RGBA")
    im.putalpha(m.resize(im.size, Image.LANCZOS))
    return im


def beside(shots, columns, gap):
    """Pictures of the same size next to each other, and in rows below."""
    w, h = shots[0].size
    out = Image.new("RGBA", (columns * (w + gap) - gap, math.ceil(len(shots) / columns) * (h + gap) - gap))
    for n, s in enumerate(shots):
        out.paste(s, (n % columns * (w + gap), n // columns * (h + gap)))
    return out


def save(im, name, **how):
    im.save(DOCS / name, **how)
    print(f"docs/{name}: {im.width} x {im.height}, {(DOCS / name).stat().st_size / 1024:.0f} KB")


# ---- docs/banner.png, twice as large as it is shown: the name, and a strip of each theme

# The picture, its scale, the place in it that comes to the middle of the strip, and how wide the strip is.
STRIPS = [("0-red", 1, 730, 668, 490), ("1-red", .98, 1010, 700, 232), ("2-blue", .8, 930, 650, 265), ("3-red", .92, 1112, 690, 205),
          ("4-red", .8, 250, 560, 213), ("5-red", .88, 620, 1690, 400)]
LEAN = 150


def banner():
    w, h, x = 2560, 800, 935
    im = Image.new("RGB", (w, h), BACK)
    for name, k, cx, cy, wide in STRIPS:
        a = Image.open(SHOTS / "art" / f"art{name}.png").convert("RGB")
        if name[0] == "3":
            # The seconds beside the stick go: the same place on its other side is put over them, with soft edges.
            y, box = 730, (1118, 640, 1300, 820)
            ember = 1080 + int(np.asarray(a)[y - 10:y + 10, 1060:1100].sum((0, 2)).argmax()) - 20
            soft = Image.new("L", (box[2] - box[0], box[3] - box[1]), 0)
            fade = np.minimum(1, np.minimum(np.arange(soft.width), np.arange(soft.width)[::-1]) / 25) * np.minimum(1, np.minimum(np.arange(soft.height), np.arange(soft.height)[::-1]) / 25)[:, None]
            a.paste(ImageOps.mirror(a.crop((2 * ember - box[2], box[1], 2 * ember - box[0], box[3]))), box[:2], Image.fromarray((fade * 255).astype(np.uint8), "L"))
        a = a.resize((round(a.width * k), round(a.height * k)), Image.LANCZOS)
        at = (round(x + wide / 2 - LEAN / 2 - cx * k), round(h / 2 - cy * k))
        strip = Image.new("RGB", (w, h), BACK)
        strip.paste(a, at)
        if at[0] + a.width < w:
            strip.paste(a.crop((a.width - 1, 0, a.width, a.height)).resize((w - at[0] - a.width, a.height)), (at[0] + a.width, at[1]))
        mask = Image.new("L", (w * 2, h * 2), 0)
        ImageDraw.Draw(mask).polygon([(2 * x, 0), (2 * (x + wide - 9), 0), (2 * (x + wide - 9 - LEAN), 2 * h), (2 * (x - LEAN), 2 * h)], 255)
        im.paste(strip, (0, 0), mask.resize((w, h), Image.LANCZOS))
        x += wide

    left = 100
    han = Image.open(DOCS / "art" / "name.png")         # the Chinese name, written with a brush
    han = han.resize((round(han.width * .46), round(han.height * .46)), Image.LANCZOS)
    im.paste(RED, (left - 6, 122), han)
    for n, word in enumerate(APP.upper().split()):
        im.paste(TEXT, (left, 286 + 124 * n), spaced(word, font(THEME / "font-moon.ttf", 108), 8))
    for n, line in enumerate(["Watches your training.", "Tends your cauldron."]):
        im.paste(DIM, (left + 2, 578 + 56 * n), spaced(line, font(THEME / "font-moon.ttf", 42), 1.5))
    save(im, "banner.png", optimize=True)


# ---- docs/preview.webp: some moments of each theme, out of test/pictures/film/

BEAT, FADE = 66, 6                              # ms for each picture, and for how many of them two themes mix


def preview():
    films = [[Image.open(f).convert("RGB") for f in sorted((SHOTS / "film").glob(f"{n}-*.png"))] for n in range(len(LOOKS))]
    out = []
    for n, film in enumerate(films):
        after = films[(n + 1) % len(films)]
        out += film[FADE:-FADE]
        for i in range(FADE):
            t = (i + 1) / (FADE + 1)
            out.append(Image.blend(film[i - FADE], after[i], t * t * (3 - 2 * t)))
    save(out[0], "preview.webp", save_all=True, append_images=out[1:], duration=BEAT, loop=0, quality=82, method=4, kmin=3, kmax=8)   # whole pictures often, or the last theme shines through
    print(f"{len(out)} pictures, {len(out) * BEAT / 1000:.1f} s")


# ---- Parts of the window

def themes():
    save(beside([rounded(shot(n, "watch").resize((560, 939), Image.LANCZOS), 14) for n in range(len(LOOKS))], 3, 24), "themes.webp", quality=88, method=6)


def part(theme, name):
    """Only the open page, with the names of the pages above it."""
    return shot(theme, name).crop((0, 954, 880, 1322))


def log():
    save(part(0, "log"), "log.png", optimize=True)


def pillpage():
    save(part(0, "pills"), "pillpage.png", optimize=True)


def pages():
    out = beside([rounded(part(0, n), 16) for n in ("watch", "auto", "totals")], 3, 24)
    save(out.resize((out.width * 2 // 3, out.height * 2 // 3), Image.LANCZOS), "pages.png", optimize=True)


def macro():
    save(beside([rounded(shot(0, n).resize((660, 1107), Image.LANCZOS), 16) for n in ("macro", "settings")], 2, 24), "macro.png", optimize=True)


def lite():
    """Of the build without alchemy: build WindowTest with -Lite, and let that one write the pictures of the themes first."""
    save(beside([rounded(shot(n, "watch").resize((400, 671), Image.LANCZOS), 10) for n in range(len(LOOKS))], 6, 16), "lite.png", optimize=True)


def small():
    save(beside([rounded(shot(t, n), 12) for t, n in ((0, "small-watch"), (2, "small-ring"), (4, "small-macro"))], 1, 16), "small.png", optimize=True)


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

    d.ellipse([0, 4 * S, 40 * S, 44 * S], (14, 12, 16))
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
    every = {"banner": banner, "preview": preview, "themes": themes, "log": log, "pages": pages, "pillpage": pillpage, "macro": macro, "small": small, "alerts": alerts, "cards": cards, "pills": pills}
    every["lite"] = lite
    for name in sys.argv[1:] or [e for e in every if e != "lite"]:
        every[name]()
