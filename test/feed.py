"""Feeds pictures to PlayerTest.exe through a pipe. Nothing is written to disk.

  python test\\feed.py stills     | test\\PlayerTest.exe stills
  python test\\feed.py video 1    | test\\PlayerTest.exe replay      (1 or 2)
  python test\\feed.py samples    | test\\PlayerTest.exe samples     (private live pictures, skipped when they are gone;
                                                                 a name after it, such as 0512*, takes only those)

(from cmd or bash: a pipe of Windows PowerShell 5 breaks raw bytes)
Each picture: length of the name, name (UTF-8), time (float64), width, height (int32), raw BGR rows. A picture of 0 x 0
carries only text: the reference of a video.
"""
import glob
import os
import struct
import sys
import zipfile

import cv2
import numpy as np

sys.dont_write_bytecode = True
cv2.setNumThreads(1)                       # the PC may be running the game
MACRO = os.environ.get("ALCHEMY_MACRO", "")      # the folder of the older Python macro, which holds the test pictures
VIDEOS = os.path.join(os.path.expanduser("~"), "Videos", "Roblox")
NAMES = ["Roblox-2026-12-21T08_49_23", "Roblox-2026-12-21T09_54_57"]
SIZE = float(os.environ.get("ALCHEMY_SIZE", "1"))     # the video as it would look at another UI Scale of the game: 0.6 to 1.2
SAMPLES = [os.path.join(os.environ.get("TEMP", ""), "alchold"), os.path.join(MACRO, "alchemy_rec")]
out = sys.stdout.buffer


def send(name, t=0.0, img=None):
    n = name.encode("utf-8")
    h, w = (0, 0) if img is None else img.shape[:2]
    out.write(struct.pack("<i", len(n)) + n + struct.pack("<dii", t, w, h))
    if img is not None:
        out.write(memoryview(np.ascontiguousarray(img)).cast("B"))


def resized(img):
    """The windows of the game stand where they are fastened: the bottom line below, the title above, the panels at the right, the rest in the middle."""
    if SIZE == 1:
        return img
    h, w = img.shape[:2]
    out_ = np.full_like(img, (60, 50, 40))

    def put(x0, y0, x1, y1, ax, ay):
        part = img[int(y0 * h):int(y1 * h), int(x0 * w):int(x1 * w)]
        part = cv2.resize(part, None, fx=SIZE, fy=SIZE, interpolation=cv2.INTER_AREA if SIZE < 1 else cv2.INTER_CUBIC)
        x, y = round((ax + (x0 - ax) * SIZE) * w), round((ay + (y0 - ay) * SIZE) * h)
        cx, cy = max(0, -x), max(0, -y)
        part = part[cy:cy + h - max(0, y), cx:cx + w - max(0, x)]
        out_[max(0, y):max(0, y) + part.shape[0], max(0, x):max(0, x) + part.shape[1]] = part

    put(0, 0, 1, 1, .5, .5)
    put(.25, .92, .75, 1, .5, 1)
    put(.36, 0, .64, .16, .5, 0)
    put(.77, 0, 1, .22, 1, 0)
    if SIZE < 1:  # larger, it would cover the fire bar
        put(.77, .40, 1, .95, 1, .5)
    return out_


def stills():
    for p in sorted(glob.glob(os.path.join(MACRO, "macrotoc", "References", "Files", "alch-*.webp"))):
        send(os.path.basename(p)[5:-16], 0.0, cv2.imread(p))


def video(which):
    name = NAMES[which - 1]
    paths = glob.glob(os.path.join(VIDEOS, name + "*.mp4"))
    if not paths:
        return
    with open(os.path.join(MACRO, "tests", "ref", "alchemy_" + name + ".json"), encoding="utf-8") as f:
        send("ref " + f.read())
    v = cv2.VideoCapture(paths[0])
    while v.grab():
        t = v.get(cv2.CAP_PROP_POS_MSEC) / 1000     # the real time of each picture: they are uneven, 10 to 300 ms apart
        send("video%d" % which, t, resized(v.retrieve()[1]))


def samples():
    """Half-size pictures round one ring, from 0.7 s before to 0.9 s after a real press: put back at their place, full size."""
    for p in [p for d in SAMPLES for p in sorted(glob.glob(os.path.join(d, (sys.argv[2:] or ["*"])[0] + ".npz")))]:
        try:
            z = np.load(p)
        except (OSError, ValueError, EOFError, zipfile.BadZipFile):
            continue                       # just being written: the macro may still add some
        with z:
            if not all(k in z.files for k in ("t", "img", "info")):
                continue
            cx, cy, rout = z["info"][0], z["info"][1], z["info"][3]
            half = int(2.8 * rout)
            x0, y0 = max(0, int(cx) - half), max(0, int(cy) - half)
            for k in np.argsort(z["t"]):
                small = z["img"][k]
                img = cv2.resize(small, None, fx=2, fy=2, interpolation=cv2.INTER_CUBIC)
                f = np.zeros((1008, 1920, 3), np.uint8)
                img = img[:1008 - y0, :1920 - x0]
                f[y0:y0 + img.shape[0], x0:x0 + img.shape[1]] = img
                send(os.path.basename(p)[:-4], float(z["t"][k]), f)


try:
    {"stills": stills, "video": lambda: video(int(sys.argv[2])), "samples": samples}[sys.argv[1]]()
    out.flush()
except (BrokenPipeError, OSError):
    pass                                   # the test ended first
