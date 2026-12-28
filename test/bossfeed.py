"""Feeds recordings of a boss fight to SightTest.exe, which starts this itself:

  test\\SightTest.exe <folder> [names, such as b-003,b-004] [looks a second] [height]

The recordings are private and are never in this folder. Nothing is written to disk.
Each picture: length of the name, name (UTF-8), time (float64), width, height (int32), raw BGR0 rows.
"""
import glob
import os
import struct
import subprocess
import sys

out = sys.stdout.buffer
folder, names, fps, height = sys.argv[1], sys.argv[2], float(sys.argv[3]), int(sys.argv[4])


def exactly(stream, n):
    parts = []
    while n:
        b = stream.read(n)
        if not b:
            return None
        parts.append(b)
        n -= len(b)
    return b"".join(parts)


def size(path):
    t = subprocess.run(["ffprobe", "-v", "error", "-select_streams", "v:0", "-show_entries", "stream=width,height", "-of", "csv=p=0", path], capture_output=True, text=True).stdout
    return [int(v) for v in t.strip().split(",")[:2]] if t.strip() else (0, 0)


def clip(path):
    w, h = size(path)
    if not w:
        return                             # still being written
    filters = "fps=%g" % fps
    if height and height != h:
        w, h = round(w * height / h), height
        filters += ",scale=%d:%d:flags=area" % (w, h)
    p = subprocess.Popen(["ffmpeg", "-v", "error", "-hwaccel", "cuda", "-i", path, "-vf", filters, "-pix_fmt", "bgr0", "-f", "rawvideo", "-"], stdout=subprocess.PIPE)
    name = os.path.splitext(os.path.basename(path))[0].encode("utf-8")
    n = 0
    while True:
        b = exactly(p.stdout, w * h * 4)
        if b is None:
            break
        out.write(struct.pack("<i", len(name)) + name + struct.pack("<dii", n / fps, w, h))
        out.write(b)
        n += 1


try:
    for f in sorted(glob.glob(os.path.join(folder, "*.mp4"))):
        if names == "all" or os.path.splitext(os.path.basename(f))[0] in names.split(","):
            clip(f)
    out.flush()
except (BrokenPipeError, OSError):
    pass                                   # the test ended first
