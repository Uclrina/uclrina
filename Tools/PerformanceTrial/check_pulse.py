"""Validate the stereo Unity mixer recording and heartbeat control trace."""
from array import array
from pathlib import Path
import csv
import math
import re
import sys


def verify(path):
    log = path.read_text(encoding="utf-8-sig")
    match = re.search(r"PULSE PASS samples=(\d+) rate=(\d+)", log)
    if not match or "Exception:" in log:
        raise ValueError("Mixer capture incomplete")
    count, rate = map(int, match.groups())
    pcm = array("f")
    pcm.frombytes(path.with_suffix(".pcm").read_bytes())
    if abs(count - rate * 16) > 2048 or len(pcm) != count * 2:
        raise ValueError("Incomplete stereo capture")
    if not all(math.isfinite(v) and abs(v) < 1 for v in pcm):
        raise ValueError("Clipped or invalid audio")
    with path.with_suffix(".csv").open(encoding="utf-8-sig") as f:
        rows = [tuple(map(float, row)) for row in csv.reader(f)]
    if len(rows) != 480 or any(row[0] != i or abs(row[1]-i*rate/30) > 2048 or
                               not all(map(math.isfinite, row)) for i, row in enumerate(rows)):
        raise ValueError("Invalid audio timeline")
    segments = [("hold", .2, 1.2), ("advance", 1.4, 2.5), ("retreat", 2.7, 3.9),
                ("corridor", 4.2, 5), ("drain", 6, 9), ("release", 14, 16)]
    for name, start, end in segments:
        part = pcm[int(start*rate)*2:int(end*rate)*2]
        peak = max(map(abs, part))
        rms = math.sqrt(sum(x*x for x in part)/len(part))
        if peak < .005 or rms < .0005:
            raise ValueError(f"{name} inaudible")
        print(f"{name} peak={peak:.4f} rms={rms:.4f}")
    if not (rows[240][2] > .1 and rows[328][3] > rows[240][3] and
            rows[283][2] < .4 * rows[275][2] and rows[337][2] < .4 * rows[328][2] and
            max(r[2] for r in rows[389:]) < .001):
        raise ValueError("Incorrect stress, ducking or release")
    print(f"PASS {count} stereo samples at {rate} Hz")


if __name__ == "__main__":
    verify(Path(sys.argv[1]))
