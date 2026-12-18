"""Verify both players after Reconnect.ps1 has finished. Python 3.10+, standard library only."""
import argparse
import csv
import math
import re
from pathlib import Path


def require(condition, reason):
    if not condition:
        raise ValueError(reason)


def check_frames(root, seat, log):
    profile = re.findall(r"^PROFILE samples=(\d+) eye=(\d+) monitor=(\d+) bytes=(\d+)$", log, re.M)
    require(len(profile) == 1, f"{seat}: missing or duplicate profile")
    count, eye, monitor, end_bytes = map(int, profile[0])
    with (root / f"{seat}-frames.csv").open(encoding="utf-8-sig", newline="") as stream:
        reader = csv.reader(stream)
        require(next(reader, []) == ["interval", "main", "render", "gpu"], "unknown frame format")
        frames = [tuple(map(float, row)) for row in reader]
    require(count > 0 and len(frames) == count, f"{seat}: truncated frame log")
    require(all(len(row) == 4 and all(math.isfinite(v) for v in row) for row in frames),
            f"{seat}: invalid frame data")
    # Shot() draws again on capture. One additional view per departure from a live round.
    require(count <= eye + monitor <= count + 3, f"{seat}: camera draw mismatch")
    print(f"{seat} samples={count} eye={eye} monitor={monitor} exitAllocatedMiB={end_bytes/2**20:.3f}")
    for label, values in zip(("interval", "main", "render", "gpu"), zip(*frames)):
        data = sorted(values)
        if data[-1] <= 0:
            require(label != "interval", "empty frame timings")
            print(label, "unavailable")
            continue
        def percentile(p):
            x = (count - 1) * p
            i = int(x)
            return data[i] + (x-i) * (data[math.ceil(x)] - data[i])
        stats = " ".join(f"{percentile(p):.3f}" for p in (.5, .95, .99, 1))
        print(f"{label} median/P95/P99/max ms {stats}")
        if label == "interval":
            print("intervals >50ms", sum(x > 50 for x in data), ">100ms", sum(x > 100 for x in data))
    return eye, monitor


def check_targets(seat, log, rows):
    # Old logs have no identities to justify a change in count.
    if "TARGETS " not in log:
        require(len({r[4] for r in rows}) == 1, f"{seat}: render target count changed")
        return
    for i in range(3):
        snapshots = re.findall(rf"^TARGETS {i} (leaving|out) (.*)$", log, re.M)
        require([k for k, _ in snapshots] == ["leaving", "out"], f"{seat}: missing teardown {i}")
        active, after = (set(v.split("|")) for _, v in snapshots)
        owned = ("Patrol depth#", "Inspection depth#", "Security feed#", "First-person feed#", "Lobby analogue feed#")
        require(not any(t.startswith(owned) for t in active & after), f"{seat}: retained target {i}")
        require(not any(t.startswith(("Patrol depth#", "Inspection depth#")) for t in after),
                f"{seat}: depth after exit {i}")
        if i == 0:
            leaving = active
    laps = [(int(n), v.split("|")) for n, v in re.findall(r"^TARGETS 0 lap-(\d+) (.*)$", log, re.M)]
    require(laps and laps[0][0] == 1 and laps[-1][0] <= rows[-1][1] and
            all(a[0] < b[0] for a, b in zip(laps, laps[1:])), f"{seat}: invalid lap snapshots")
    for row in rows:
        state = next(state for lap, state in reversed(laps) if lap <= row[1])
        require(len(state) == row[4], f"{seat}: inconsistent texture count")
    initial = set(laps[0][1])
    extra = None
    for lap, textures in laps:
        current = set(textures)
        require(len(current) == len(textures), f"{seat}: duplicate texture")
        if len(current) == len(initial) and not extra:
            continue
        # The field and CCTV cameras each allocate one partner shadow map on demand.
        added = current - initial
        require(seat == "owner" and initial < current and len(added) == 1 and
                sum(t.startswith("Patrol depth#") for t in initial) == 1 and
                re.fullmatch(r"Patrol depth#-?\d+@384x384", next(iter(added))) and
                (not extra or added == extra), f"{seat}: unexpected texture change at lap {lap}")
        extra = added
    if extra:
        require(leaving == initial | extra, f"{seat}: texture set changed before exit")
        print(f"{seat} second partner map allocated and released", *extra)


def check_soak(seat, log, seconds, renders):
    records = re.findall(
        r"^SOAK seconds=([\d.]+) cycles=(\d+) allocated=(\d+) mono=(\d+) targets=(\d+) eye=(\d+) monitor=(\d+)$",
        log, re.M)
    if not seconds and not records:
        return
    require(records and len(records) == log.count("SOAK seconds="), f"{seat}: missing or malformed soak")
    rows = [(float(time), *map(int, rest)) for time, *rest in records]
    camera = 6 if seat == "owner" else 5
    require(rows[-1][0] >= seconds, f"{seat}: only {rows[-1][0]} of {seconds}s")
    require(all(0 < row[camera] <= renders[camera-5] for row in rows), f"{seat}: camera count")
    require(rows[0][1] == 1 and all(a[0] < b[0] and a[1] < b[1] and a[camera] < b[camera]
                                    for a, b in zip(rows, rows[1:])), f"{seat}: stalled activity")
    check_targets(seat, log, rows)
    print(f"{seat} seconds={rows[-1][0]:.2f} cycles={rows[-1][1]} readings={len(rows)} targets={rows[-1][4]}")
    for col, name in ((2, "allocated"), (3, "mono")):
        data = [r[col]/2**20 for r in rows]
        print(f"{name} MiB first/min/max/last {data[0]:.3f} {min(data):.3f} {max(data):.3f} {data[-1]:.3f}")


def verify(root, seconds):
    require(seconds >= 0, "invalid requested duration")
    seeds = []
    for seat in ("owner", "guest"):
        log = (root / f"{seat}.log").read_text(encoding="utf-8-sig")
        failures = r"Exception:|QA timeout|QA disconnected|Shader error|GUI Error|Crash!!!|RenderTexture.Create failed"
        require(not re.search(failures, log) and log.count("QA COMPLETE reconnect") == 1,
                f"{seat}: player failed or still running")
        events = re.findall(r"^(REJOIN|LEFT) (\d+) ", log, re.M)
        require(events == [(op, str(i)) for i in range(3) for op in ("REJOIN", "LEFT")], f"{seat}: sequence")
        owner = seat == "owner"
        run = re.findall(rf"^REJOIN \d+ seed=(-?\d+) owner={owner} roster=2$", log, re.M)
        require(len(run) == len(set(run)) == 3, f"{seat}: roster or seeds")
        seeds.append(run)
        for i in range(3):
            state = "Lobby host=True" if owner and i == 0 else "Offline host=False"
            require(f"LEFT {i} phase={state} " in log, f"{seat}: teardown {i}")
        check_soak(seat, log, seconds, check_frames(root, seat, log))
    require(seeds[0] == seeds[1], "client seeds differ")
    print("PASS reconnect", *seeds[0])


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path)
    parser.add_argument("--seconds", type=int, required=True, help="Same duration as Reconnect.ps1 -Seconds")
    args = parser.parse_args()
    verify(args.directory, args.seconds)
