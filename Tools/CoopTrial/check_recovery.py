"""Check ShiftRun recovery evidence from a fixed-seed loopback room.

Supply a directory for each run, all with -homeTrial -wayfinding and seed 317493.
pair and watch use -wireTest with seats A,B and A,B,C respectively.
shift uses -cutShift -lobbyPractice with seats A,B.
"""
import argparse
from pathlib import Path
import re


def require(ok, detail):
    if not ok:
        raise ValueError(detail)


def verify(folder, role, mode):
    log = (folder / (role + '.log')).read_text('utf-8-sig')
    require(not re.search(r'Exception:|QA timeout|QA disconnected|Shader error|GUI Error|Crash!!!', log),
            (folder, role, 'player error'))
    full = mode == 'shift'
    passes = 2 if mode == 'pair' else 1
    lines = re.findall(r'^RESTORE PASS (\w) pass=(\d+) cut=(\w+) seed=(\d+) tile=(\d+) '
                       r'badge=(\d+) records=(\d+) attempts=(\d+)$', log, re.M)
    require(len(lines) == passes, (role, 'incomplete', lines))
    for index, (seat, lap, cut, seed, tile, badge, records, tries) in enumerate(lines):
        interrupted = role == 'AB'[index]
        require((seat, int(lap), cut, int(seed), int(records)) ==
                (role, index, str(interrupted), 317493, int(full)), (mode, lines))
        if interrupted:
            require(int(tries) >= (2 if index == 0 else 1), (role, tries))
        if full:
            require(int(tile) == (538 if role == 'A' else 40), (role, tile))
        watching = mode == 'watch' and not interrupted
        if watching:
            require('CARRIER PASS ' + role + ' monitor=' + str(role == 'C') in log, role)
        for event in ('absent' if watching else 'reconnect', 'resumed'):
            shot = folder / f'{role}-{int(full)}-{event}{index}-ui.jpg'
            require(shot.stat().st_size > 12000, shot)
    if full:
        events = ['REPORT 0 failed=True rescues=1 voice=0', 'reset0', 'start1',
                  'box0' if role == 'A' else 'check0', 'RESTORE PASS',
                  'box1' if role == 'A' else 'check1', 'box2' if role == 'A' else 'check2',
                  'REPORT 1 failed=False rescues=0 voice=0', 'reset1', 'QA COMPLETE']
        cursor = 0
        for event in events:
            cursor = log.index(event, cursor) + len(event)
        if role == 'B':
            require('TALLY 1 returned=2/2' in log, 'incomplete crew')
        if 'JOURNAL PASS' in log:
            require('JOURNAL PASS seats=2 records=0 assists=1 losses=2 links=0' in log,role)
            require('JOURNAL PASS seats=2 records=7 assists=0 losses=0 links=0' in log,role)
            for lap in range(2):
                frame=folder/f'{role}-{lap}-journal{lap}-ui.jpg'
                require(frame.stat().st_size>20000,frame)
    else:
        require('WIRE PASS ' + role in log, role)
    return int(badge)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    for key in ('pair', 'watch', 'shift'):
        parser.add_argument(key, type=Path)
    for mode, root in vars(parser.parse_args()).items():
        roles = 'ABC' if mode == 'watch' else 'AB'
        ids = {verify(root, role, mode) for role in roles}
        require(ids == set(range(1, len(roles)+1)), (mode, ids))
        print('PASS', mode, root.name, len(ids), 'seats')
