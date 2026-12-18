"""Join two -witness captures on the same host using the field player's mixer.
Run python witness.py DIRECTORY with ffmpeg on PATH.
"""
from bisect import bisect_left, bisect_right
from pathlib import Path
import argparse
import csv
import re
import subprocess
import tempfile


def frames(root, role):
    log = (root / (role + ".log")).read_text(encoding="utf-8-sig")
    result = re.search(r"WITNESS frames=(\d+) rate=(\d+)", log)
    passed = any(stage + " PASS " + role in log for stage in ("CUE", "RECOVERY", "WARNING"))
    if not result or not passed or "Exception:" in log:
        raise ValueError(f"{role} recording incomplete")
    count, rate = map(int, result.groups())
    with (root / (role + ".csv")).open(encoding="utf-8-sig") as f:
        rows = [tuple(map(int, row)) for row in csv.reader(f)]
    times = [row[1] for row in rows]
    if len(rows) != count or not rows or times != sorted(times):
        raise ValueError(f"{role} timestamps invalid")
    for i, (index, _, samples, _) in enumerate(rows):
        if i != index or abs(samples - rate * i / 30) > 2048:
            raise ValueError(f"{role} clock drift at {i}")
        if not (root / f"{role}_{i:04}.jpg").is_file():
            raise FileNotFoundError(f"{role} frame {i}")
    if abs((root / (role + ".pcm")).stat().st_size / 8 - count * rate / 30) > 2048:
        raise ValueError(f"{role} missing audio")
    return times, rate


def main(root):
    field, desk = ("walker","guide") if (root/"walker.csv").exists() else ("caller","lookout")
    a, rate = frames(root, field)
    b, _ = frames(root, desk)
    # Drop non-overlapping heads and tails together with their field audio.
    # Never stretch a single desk image across the start of a connection.
    first = bisect_left(a, b[0])
    last = bisect_right(a, b[-1])
    if last - first < 0.9 * max(len(a), len(b)):
        raise ValueError("insufficient recording overlap")
    print(f"trim field head={first} tail={len(a)-last}")
    a = a[first:last]
    pairs = []
    for now in a:
        k = bisect_left(b, now)
        pairs.append(min([max(0, k-1), min(len(b)-1, k)], key=lambda j: abs(b[j] - now)))
    delta = max(abs(t - b[j]) for t, j in zip(a, pairs)) / 10000
    if delta > 150:
        raise ValueError(f"unsynchronized recordings ({delta:.1f} ms)")
    print(f"{len(a)} field frames, {len(b)} desk frames, max offset {delta:.1f} ms")
    with tempfile.TemporaryDirectory(dir=root) as scratch:
        manifest = Path(scratch) / "desk.ffconcat"
        manifest.write_text("ffconcat version 1.0\n" + "".join(
            f"file ../{desk}_{j:04}.jpg\noption framerate 30\n" for j in pairs
        ), encoding="ascii")
        subprocess.run([
            "ffmpeg", "-nostdin", "-n", "-loglevel", "error",
            "-framerate", "30", "-start_number", str(first), "-i", f"{field}_%04d.jpg",
            "-f", "concat", "-safe", "0", "-i", str(manifest),
            "-f", "f32le", "-ar", str(rate), "-ac", "2", "-ss", str(first/30),
            "-t", str(len(a)/30), "-i", f"{field}.pcm",
            "-filter_complex", "[0:v][1:v]hstack=inputs=2:shortest=1,format=yuv420p[v]",
            "-map", "[v]", "-map", "2:a", "-c:v", "libx264", "-crf", "16",
            "-af", f"volume=6dB,afade=t=in:d=0.07,afade=t=out:st={len(a)/30-0.22:.4f}:d=0.2",
            "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", "Team.mp4"
        ], cwd=root, check=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path)
    main(parser.parse_args().directory.resolve())
