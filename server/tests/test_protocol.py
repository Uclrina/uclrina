import base64
import struct
from frames import Frames
import collections
import json
from pathlib import Path
import socket
import subprocess
import threading
import time
import unittest


# Floor plans exported from the shared StationLayout.Generate(317493).
FLOORS = tuple(story.strip().splitlines() for story in (
    """
#############
#.....#.....#
#.#.........#
#.##........#
##.##......##
#........#..#
##..#....#..#
###.###..#..#
#############
""",
    """
#############
#...........#
##......#.###
#.......#...#
#########..##
#......###..#
####.######.#
#...........#
#############
""",
    """
#############
#.......#####
#.........###
#.......#...#
##.#######.##
#.####......#
#........#.##
#........#..#
#############
""",
    """
#############
##..........#
####.#.######
#...........#
####.##....##
#.....#...#.#
#.....##....#
#.....##....#
#############
""",
    """
#############
########....#
#...........#
#.#.#..#....#
##..#.#######
#.###.......#
#..........##
#..........##
#############
""",
    """
#############
#....##.#####
#...........#
#...###.###.#
##...#.....##
#..###......#
##....###.###
####........#
#############
""",
    """
#############
#.......#...#
####.##.#...#
#....####...#
##.........##
#...#.......#
#..#####.#..#
#..##.......#
#############
""",
))
WIDTH = 13
FLOOR_AREA = WIDTH * 9
STAIR_TRAVEL_SECONDS = 2.7
RELAYS = (538, 374, 717)
CONSOLE = 40
SHADOW = 18


def route(start, target, blocked=frozenset()):
    nodes = collections.deque([start])
    previous = {start: None}
    while nodes and target not in previous:
        tile = nodes.popleft()
        floor, local = divmod(tile, FLOOR_AREA)
        y, x = divmod(local, WIDTH)
        choices = [
            floor * FLOOR_AREA + ny * WIDTH + nx
            for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1))
            if FLOORS[floor][ny][nx] == "."
        ]
        if x in (1, 11):
            up_y = 3 if x == 1 else 5
            if y == up_y and floor < len(FLOORS) - 1:
                choices.append((floor + 1) * FLOOR_AREA + (8 - y) * WIDTH + x)
            elif y == 8 - up_y and floor > 0:
                choices.append((floor - 1) * FLOOR_AREA + (8 - y) * WIDTH + x)
        for other in choices:
            if other not in previous and other not in blocked:
                nodes.append(other)
                previous[other] = tile
    if target not in previous:
        return None
    path = []
    while target != start:
        path.append(target)
        target = previous[target]
    return reversed(path)


class Client:
    def __init__(self, port):
        self.socket = socket.create_connection(("127.0.0.1", port), timeout=12)
        self.stream = self.socket.makefile("rb")
        self.id = None
        self.frames = Frames()
        self.messages = self.frames.messages(self.stream)
        self.seq = 0
        self.stop_heartbeat = threading.Event()
        self.send_lock = threading.Lock()
        self.heartbeat = None

    def send(self, kind, **fields):
        with self.send_lock:
            if kind == "voice":
                audio = base64.b64decode(fields["audio"])
                self.seq += 1
                self.socket.sendall(struct.pack("<BHBBH",254,len(audio)+4,3,fields.get("badge",0),self.seq) + audio)
                return
            if kind == "hello":
                fields.setdefault("compact", True)
            self.socket.sendall((json.dumps(dict(type=kind, **fields)) + "\n").encode())

    def start_heartbeat(self):
        def ping():
            while not self.stop_heartbeat.wait(5):
                try:
                    self.send("ping")
                except OSError:
                    return

        self.heartbeat = threading.Thread(target=ping, daemon=True)
        self.heartbeat.start()

    def wait(self, kind, condition=lambda _: True):
        return self.wait_for(lambda packet: packet["type"] == kind and condition(packet))

    def wait_for(self, condition):
        deadline = time.monotonic() + 35
        for packet in self.messages:
            if time.monotonic() > deadline:
                raise AssertionError("Expected update did not arrive within 35 seconds")
            if condition(packet):
                return packet
        raise AssertionError("Disconnected while waiting for a packet")

    def close(self):
        self.stop_heartbeat.set()
        if self.heartbeat is not None:
            self.heartbeat.join()
        self.stream.close()
        self.socket.close()


class ServerChecks(unittest.TestCase):
    def setUp(self):
        self.start_server(317493)

    def start_server(self, seed):
        import os
        dll = Path(os.environ.get("LASTSHIFT_TEST_DLL") or Path(__file__).resolve().parents[1] / "bin/Release/net10.0/LastShift.Server.dll")
        if not dll.is_file():
            self.fail("Build LastShift.Server.csproj in Release before running the tests")
        args = ["dotnet", str(dll), "--port", "0"]
        if seed is not None:
            args.extend(("--seed", str(seed)))
        self.server = subprocess.Popen(
            args,
            stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8",
        )
        self.addCleanup(self.stop_server, self.server)
        line = self.server.stdout.readline()
        # A TCP ephemeral port can already be occupied on UDP. The server
        # announces its supported fallback on stderr before the TCP endpoint.
        if line.strip() == "UDP 不可用，语音使用 TCP。":
            line = self.server.stdout.readline()
        self.assertTrue(line.startswith("LISTENING 127.0.0.1:"), line)
        self.port = int(line.rsplit(":", 1)[1])

    @staticmethod
    def stop_server(server):
        if server.poll() is None:
            server.terminate()
            server.wait(timeout=8)
        server.stdout.close()

    def connect(self):
        client = Client(self.port)
        self.addCleanup(client.close)
        return client

    def join(self, name, fragmented=False):
        client = self.connect()
        if fragmented:
            frame = json.dumps({"type": "hello", "version": 4, "compact": True, "name": name}, ensure_ascii=False).encode()
            split = frame.index(name.encode()) + 1
            client.socket.sendall(frame[:split])
            client.socket.sendall(frame[split:] + b'\r\n{"type":"ping"}\n')
        else:
            client.send("hello", version=4, name=name)
        welcome = client.wait("welcome")
        client.id = welcome["id"]
        client.start_heartbeat()
        self.assertEqual(4, welcome["version"])
        self.assertIn(name, [player["name"] for player in welcome["players"]])
        return client

    def resilient(self, name, ticket="", shift=""):
        client = self.connect()
        client.send("hello", version=4, name=name, canResume=True, ticket=ticket, shift=shift)
        welcome = client.wait("welcome")
        client.id = welcome["id"]
        client.ticket = welcome["ticket"]
        self.assertEqual(len(client.ticket), 48)
        client.start_heartbeat()
        return client

    def resume_round(self, count=2):
        group = [self.resilient("crew" + str(i)) for i in range(count)]
        self.assertEqual(len(set(c.ticket for c in group)), count)
        for c in group:
            c.send("ready", ready=True)
        start = group[0].wait("start")
        for c in group[1:]:
            self.assertEqual(c.wait("start"), start)
        for c in group:
            self.assertNotIn(c.ticket, json.dumps(start))
        return group, start

    def test_rescued_crew_keeps_only_remaining_grace_after_room_hold(self):
        (a,b), state=self.resume_round()
        self.walk(a,state,192)
        lost=b.wait("state",lambda s:self.player(s,a)["condition"]["lost"])
        self.walk(b,lost,179)
        saved=b.wait("state",lambda s:s["rescues"]==1)
        self.assertEqual(self.player(saved,a)["condition"]["grace"],25)
        current=b.wait("state",lambda s:self.player(s,a)["condition"]["grace"]<=20)
        left=self.player(current,a)["condition"]["grace"]
        a.close()
        hold=b.wait("hold")
        b.wait("hold",lambda s:s["seconds"]<=hold["seconds"]-2)
        back=self.resilient("crew0",a.ticket,state["shift"])
        result=back.wait("start")
        remaining=self.player(result,back)["condition"]["grace"]
        self.assertTrue(left-2<=remaining<=left)
        self.assertEqual(self.player(result,b)["condition"]["grace"],0)
        spent=back.wait("state",lambda s:self.player(s,back)["condition"]["grace"]==0)
        self.assertTrue(self.player(spent,back)["condition"]["straining"])

    def test_reconnect_duo_keeps_round_and_inventory(self):
        (a,b), state = self.resume_round()
        state = self.walk(a, state, RELAYS[0])
        a.send("record", task=0, tile=RELAYS[0])
        state = a.wait("state", lambda s: s["records"] == 1)
        a.send("equipment", lamp=False, radio=True)
        state = a.wait("state", lambda s: self.player(s,a)["radio"])
        player = self.player(state,a)
        a.close()
        wait = b.wait("hold")
        self.assertEqual((wait["records"],wait["absent"]),(1,1<<player["badge"]))
        for kwargs in [dict(name="crew0"),dict(ticket="1"*48,shift=state["shift"]),
                       dict(ticket=a.ticket,shift="previous")]:
            impostor=self.connect()
            impostor.send("hello", version=4, **kwargs)
            self.assertTrue(impostor.wait("error")["message"])
        b.send("move",fromTile=27,tile=40)
        b.wait("hold",lambda s:s["seconds"]<=wait["seconds"]-2)
        back=self.resilient("new name",a.ticket,state["shift"])
        self.assertEqual(back.id,a.id)
        result=back.wait("start")
        self.assertEqual(result,b.wait("start"))
        self.assertEqual(result["absent"],0)
        self.assertEqual(result["records"],1)
        self.assertLessEqual(result["watch"]["tick"]-state["watch"]["tick"],2)
        self.assertEqual(self.player(result,b)["tile"],27)
        for key in ("id","name","tile","badge","lamp","heading"):
            self.assertEqual(self.player(result,back)[key],player[key])
        self.assertFalse(self.player(result,back)["radio"])
        back.send("leave")
        b.wait("lobby",lambda p:len(p["players"])==1)

    def test_reconnect_multi_slot_and_controls(self):
        (a,b,c), state=self.resume_round(3)
        a.send("listen",mode=2)
        a.wait("listeners")
        state=self.walk(a,state,CONSOLE)
        a.send("lens",floor=0,action=0)
        state=a.wait("state",lambda s:s["coverage"]!=0)
        badge=self.player(state,a)["badge"]
        a.close()
        live=b.wait("state",lambda s:s["absent"]!=0)
        self.assertEqual(live["coverage"],0)
        other=self.join("crew0")
        late=other.wait("start")
        self.assertNotEqual(other.id,a.id)
        self.assertNotEqual(self.player(late,other)["badge"],badge)
        b.send("listen",mode=2)
        mask=b.wait("listeners")["listeners"]
        self.assertEqual(mask,1<<self.player(late,b)["badge"])
        back=self.resilient("crew0",a.ticket,state["shift"])
        restored=back.wait("start")
        self.assertEqual((back.id,self.player(restored,back)["tile"]),(a.id,CONSOLE))
        self.assertEqual(len(restored["players"]),4)
        back.send("listen",mode=1)
        self.assertEqual(back.wait("listeners")["listeners"],mask|(1<<badge))

    def test_reconnect_stale_link_and_both_lost(self):
        (a,b), state=self.resume_round()
        replacement=self.resilient("other",a.ticket,state["shift"])
        self.assertEqual(replacement.id,a.id)
        self.assertEqual(len(replacement.wait("start")["players"]),2)
        a.close()
        replacement.close()
        b.wait("hold")
        b.close()
        time.sleep(.3)
        first=self.resilient("one",a.ticket,state["shift"])
        first.wait("hold")
        second=self.resilient("two",b.ticket,state["shift"])
        self.assertEqual(first.wait("start"),second.wait("start"))

    def test_reconnect_expiry_invalidates_seat(self):
        (a,b), state=self.resume_round()
        a.close()
        wait=b.wait("hold")
        self.assertIn(wait["seconds"],(19,20))
        lobby=b.wait("lobby")
        self.assertFalse(self.player(lobby,b)["ready"])
        stale=self.connect()
        stale.send("hello",version=4,ticket=a.ticket,shift=state["shift"])
        stale.wait("error")
        new=self.resilient("crew0")
        self.assertNotEqual(new.id,a.id)
        new.send("ready",ready=True)
        b.send("ready",ready=True)
        following=b.wait("start")
        self.assertNotEqual(state["shift"],following["shift"])
        self.assertEqual(following["records"],0)

    def open_round(self):
        first = self.join("甲号", fragmented=True)
        first.wait("pong")
        first.send("ready", ready=True)
        first.wait("lobby", lambda p: len(p["players"]) == 1 and p["players"][0]["ready"])
        first.send("move", fromTile=14, tile=15)
        self.assertIn("开局", first.wait("error")["message"])
        second = self.join("乙号")
        first.wait("lobby", lambda p: len(p["players"]) == 2)
        second.send("ready", ready=True)
        start = first.wait("start")
        self.assertEqual(start, second.wait("start"))
        self.assertEqual(317493, start["seed"])
        self.assertEqual(0, start["records"])
        self.assertEqual(2, len({p["tile"] for p in start["players"]}))
        return first, second, start

    def player(self, packet, client):
        return next(player for player in packet["players"] if player["id"] == client.id)

    def walk(self, client, snapshot, target):
        tile = self.player(snapshot, client)["tile"]
        while tile != target:
            shadow = snapshot["shadow"]
            path = route(tile, target, {shadow["tile"], shadow["fromTile"]})
            if path is None:
                snapshot = client.wait("state", lambda p: p["shadow"] != shadow)
                continue
            other = next(path)
            client.send("move", fromTile=tile, tile=other)
            result = client.wait_for(lambda p: p["type"] == "error" or
                                     (p["type"] == "state" and self.player(p, client)["tile"] == other))
            if result["type"] == "error":
                self.assertIn("影子挡住", result["message"])
                snapshot = client.wait("state", lambda p: p["shadow"] != shadow)
                continue
            snapshot = result
            if other // FLOOR_AREA != tile // FLOOR_AREA:
                time.sleep(STAIR_TRAVEL_SECONDS)
            tile = other
        return snapshot

    def test_team_audio_is_opt_in_and_does_not_set_radio_or_hearing(self):
        a, b, start = self.open_round()
        c = self.join("旁听")
        c.wait("start")
        block = base64.b64encode(bytes(60)).decode()
        badge = self.player(start, a)["badge"]
        mask = (1 << badge) | (1 << self.player(start, b)["badge"])
        def until(client, kind):
            frames = []
            def collect(msg):
                if msg["type"] == "voice":
                    frames.append(msg)
                return msg["type"] == kind
            client.wait_for(collect)
            return frames
        b.send("listen", mode=1)
        b.wait("listeners")
        a.send("voice", audio=block)
        a.send("listen", mode=1)
        self.assertEqual([], until(b, "listeners"))
        a.send("voice", audio=block)
        a.send("listen", mode=2)
        self.assertEqual([], until(b, "listeners"))
        a.wait("listeners", lambda p: p["listeners"] == mask)
        # Sender-supplied badge is overwritten even in binary mode.
        a.send("voice", audio=block, badge=8, level=3)
        a.send("equipment", lamp=False, radio=False)
        expected = [{"type":"voice", "badge":badge, "audio":block}]
        def barrier(client, light):
            heard = []
            def collect(p):
                if p["type"] in ("voice", "error"):
                    heard.append(p)
                return p["type"] == "state" and self.player(p,a)["lamp"] == light
            state = client.wait_for(collect)
            self.assertFalse(self.player(state,a)["radio"])
            self.assertEqual(state["watch"]["voices"], [0] * 7)
            return heard
        self.assertEqual(expected, barrier(b, False))
        self.assertEqual([], barrier(a, False))
        self.assertEqual([], barrier(c, False))
        b.send("listen", mode=0)
        a.wait("listeners", lambda p: p["listeners"] == 1 << badge)
        a.send("voice", audio=block)
        a.send("equipment", lamp=True, radio=False)
        self.assertEqual([], barrier(b, True))

    def test_silent_call_and_watched_floor_cues(self):
        field, desk, start = self.open_round()
        self.walk(desk, start, CONSOLE)
        self.walk(field, start, 15)
        def member(p):
            return self.player(p, field)
        field.send("turn", heading=0)
        field.send("equipment", lamp=False, radio=False)
        field.send("probe", tile=15, heading=0)
        field.send("equipment", lamp=True, radio=False)
        field.wait("state", lambda s:not member(s)["lamp"])
        ready=field.wait("state", lambda s:member(s)["lamp"])
        self.assertEqual(0,member(ready)["signal"])
        # Face the entrance wall. The call is useful even without an entity in the beam.
        field.send("probe",tile=15,heading=0)
        call=desk.wait("state",lambda s:member(s)["signal"]==1)
        self.assertEqual(call["watch"]["tick"]+25,member(call)["signalUntil"])
        self.assertFalse(any(call["watch"]["beams"]+call["watch"]["voices"]))
        field.send("cue",floor=0,action=3)
        desk.send("cue",floor=0,action=3)
        desk.send("lens",floor=1,action=0)
        desk.send("cue",floor=0,action=2)
        desk.send("lens",floor=0,action=0)
        tuned=desk.wait("state",lambda s:s["coverage"]==1)
        self.assertEqual(1,member(tuned)["signal"])
        desk.send("cue",floor=0,action=2)
        stop=field.wait("state",lambda s:member(s)["signal"]==2)
        expiry=member(stop)["signalUntil"]
        self.assertEqual(stop["watch"]["tick"]+15,expiry)
        self.assertEqual(0,self.player(stop,desk)["signal"])
        # The operator's advice must never disable player input.
        field.send("move",fromTile=15,tile=16)
        moved=field.wait("state",lambda s:member(s)["tile"]==16)
        self.assertEqual(2,member(moved)["signal"])
        field.wait("state",lambda s:s["watch"]["tick"]>=expiry-12)
        desk.send("cue",floor=0,action=3)
        go=field.wait("state",lambda s:member(s)["signal"]==3)
        self.assertFalse(member(go)["retreat"])
        field.wait("state",lambda s:s["watch"]["tick"]>=go["watch"]["tick"]+3)
        desk.send("cue",floor=0,action=4)
        back=field.wait("state",lambda s:member(s)["retreat"])
        self.assertEqual(2,member(back)["signal"])
        self.assertEqual(back["watch"]["tick"]+15,member(back)["signalUntil"])
        field.send("move",fromTile=16,tile=15)
        field.wait("state",lambda s:member(s)["tile"]==15 and member(s)["retreat"])
        desk.send("lens",floor=0,action=-1)
        clear=field.wait("state",lambda s:s["watch"]["tick"]>=member(back)["signalUntil"])
        self.assertFalse(member(clear)["retreat"])
        self.assertEqual((0,0),(member(clear)["signal"],member(clear)["signalUntil"]))
        self.assertEqual(0,clear["coverage"])

    def test_quiet_entry_and_shared_reveal(self):
        a,b,start=self.open_round()
        self.assertEqual(-1,start["shadow"]["tile"])
        self.assertEqual(0,start["watch"]["awake"])
        self.walk(a,start,71)
        a.send("speech",tile=71,level=3)
        a.send("turn",heading=1)
        a.send("probe",tile=71,heading=1)
        signs=a.wait("state",lambda p:p["watch"]["signs"]>0)
        self.assertEqual(signs["watch"]["signs"],1)
        self.assertFalse(any(signs["watch"]["voices"]+signs["watch"]["beams"]))
        self.assertEqual(signs["watch"]["awake"],0)
        awake=b.wait("state",lambda p:p["watch"]["awake"]>0)
        self.assertEqual(awake["watch"]["tick"]-signs["watch"]["tick"],15)
        self.assertEqual(awake["watch"]["hostile"],0)
        late=self.join("late")
        self.assertEqual(late.wait("start")["watch"]["awake"],1)
        danger=late.wait("state",lambda p:p["watch"]["hostile"]>0)
        self.assertEqual(danger["watch"]["tick"]-awake["watch"]["tick"],10)
        self.assertEqual(danger["watch"]["hostile"],1)

    def test_continuous_stair_stop_and_reverse(self):
        a,b,start=self.open_round()
        self.walk(a,start,40)
        a.send("pose",tile=40,ox=0,oz=-287,yaw=180)
        b.wait("state",lambda p:self.player(p,a)["oz"]==-287)
        a.send("walk",fromTile=40,tile=183,ox=0,oz=0,yaw=180)
        a.wait("error")
        a.send("walk",fromTile=40,tile=183,ox=0,oz=348,yaw=180)
        b.wait("state",lambda p:self.player(p,a)["tile"]==183)
        a.send("walk",fromTile=183,tile=40,ox=0,oz=-349,yaw=180)
        back=b.wait("state",lambda p:self.player(p,a)["tile"]==40)
        self.assertEqual(self.player(back,a)["oz"],-349)
        a.send("pose",tile=40,ox=99,oz=-320,yaw=180)
        a.send("turn",heading=3)
        state=b.wait("state",lambda p:self.player(p,a)["heading"]==3)
        self.assertEqual(self.player(state,a)["oz"],-349)

    def test_pose_cannot_change_occupancy(self):
        a,b,start=self.open_round()
        tile=self.player(start,a)["tile"]
        a.send("pose",tile=tile,ox=25,oz=-20,yaw=137)
        update=b.wait("state",lambda p:self.player(p,a)["analog"])
        a.send("pose",tile=tile,ox=999,oz=20,yaw=0)
        a.send("pose",tile=tile+1,ox=0,oz=20,yaw=0)
        a.send("turn",heading=3)
        state=b.wait("state",lambda p:self.player(p,a)["heading"]==3)
        self.assertEqual([self.player(state,a)[key] for key in ("tile","ox","oz","yaw")],[tile,25,-20,137])

    def test_field_beam_silent_radio_and_voice(self):
        first, second, start = self.open_round()
        self.walk(first, start, 71)
        first.wait("state",lambda p:p["watch"]["hostile"]&1)
        first.send("turn", heading=3)
        first.send("probe", tile=71, heading=3)
        first.send("equipment", lamp=False, radio=False)
        first.send("turn", heading=1)
        first.send("probe", tile=71, heading=1)
        first.send("equipment", lamp=True, radio=False)
        first.wait("state", lambda p: not self.player(p, first)["lamp"])
        state = first.wait("state", lambda p: self.player(p, first)["lamp"])
        self.assertEqual(0,state["watch"]["beams"][0])
        first.send("probe", tile=71, heading=1)
        lit = first.wait("state", lambda p: p["watch"]["beams"][0]>0)
        self.assertEqual(10,lit["watch"]["beams"][0]-lit["watch"]["tick"])
        first.send("equipment", lamp=True, radio=True)
        first.send("equipment", lamp=True, radio=False)
        on = first.wait("state", lambda p: self.player(p, first)["radio"])
        self.assertFalse(any(on["watch"]["voices"]))
        first.send("speech", tile=71, level=4)
        first.send("speech", tile=40, level=3)
        first.send("turn", heading=2)
        off = first.wait("state", lambda p: self.player(p, first)["heading"]==2)
        self.assertFalse(any(off["watch"]["voices"]))
        first.send("speech", tile=71, level=1)
        snap = first.wait("state", lambda p: p["watch"]["voices"][0]>0 and not self.player(p, first)["radio"])
        self.assertTrue(snap["watch"]["alerts"] & 1)
        peer = second.wait("state", lambda p: p["revision"] == snap["revision"])
        self.assertEqual(snap["watch"],peer["watch"])
        end = snap["watch"]["voices"][0]
        first.wait("state", lambda p: p["watch"]["tick"] >= end)

    def test_watch_coverage_follows_viewers(self):
        a,b,start=self.open_round()
        self.assertEqual(start["coverage"],0)
        b.send("lens",floor=6,action=0)
        b.send("turn",heading=3)
        self.assertEqual(b.wait("state",lambda p:self.player(p,b)["heading"]==3)["coverage"],0)
        self.walk(a,start,CONSOLE)
        a.send("lens",floor=6,action=0)
        seen=b.wait("state",lambda p:p["coverage"]==64)
        self.walk(b,seen,CONSOLE)
        b.send("lens",floor=3,action=0)
        a.wait("state",lambda p:p["coverage"]==72)
        a.send("lens",floor=3,action=0)
        a.wait("state",lambda p:p["coverage"]==8)
        a.send("lens",floor=3,action=-1)
        a.send("turn",heading=3)
        self.assertEqual(a.wait("state",lambda p:self.player(p,a)["heading"]==3)["coverage"],8)
        b.send("move",fromTile=CONSOLE,tile=27)
        a.wait("state",lambda p:p["coverage"]==0 and self.player(p,b)["tile"]==27)
        c=self.join("丙")
        self.walk(c,c.wait("start"),CONSOLE)
        c.send("lens",floor=0,action=0)
        a.wait("state",lambda p:p["coverage"]==1)
        c.close()
        a.wait("state",lambda p:p["coverage"]==0 and len(p["players"])==2)

    def test_floor_watch_all_seven_cameras(self):
        first, second, start = self.open_round()
        self.assertEqual({"tick","alerts","beams","voices","repeatUntil","phased","signs","awake","hostile"},set(start["watch"]))
        self.walk(first, start, CONSOLE)
        for floor in range(7):
            first.send("lens", floor=floor, action=0)
            snap = first.wait("state", lambda p: p["coverage"]==1<<floor)
            tick = snap["watch"]["tick"]
            # Legacy seal sequences must never create a suppression state.
            for action in [1,1,1,4,2,3]:
                first.send("lens", floor=floor, action=action)
            snap = first.wait("state", lambda p: p["watch"]["tick"] > tick)
            other = second.wait("state", lambda p: p["revision"] == snap["revision"])
            self.assertEqual(snap["watch"], other["watch"])
            self.assertEqual({"tick","alerts","beams","voices","repeatUntil","phased","signs","awake","hostile"},set(snap["watch"]))
            self.assertTrue(0 <= snap["watch"]["alerts"] < 128)
        first.send("lens", floor=6, action=-1)

    def test_caution_is_manual_scoped_and_never_blocks_a_step(self):
        desk,field,start=self.open_round()
        current=self.walk(desk,start,CONSOLE)
        self.walk(field,current,14)
        def flag(c,tile,channel=3,until=0):
            c.send("caution",tile=tile,channel=channel,cautionUntil=until)
        flag(desk,15)
        desk.send("lens",floor=0,action=0)
        state=desk.wait("state",lambda p:p["coverage"]==1)
        self.assertEqual(state["cautionUntil"],0)
        for tile,channel in [(14,3),(40,3),(0,3),(192,3),(192,4),(15,0),(15,-1),(15,11)]:
            flag(desk,tile,channel)
        flag(field,16)
        field.send("turn",heading=2)
        check=desk.wait("state",lambda p:self.player(p,field)["heading"]==2)
        self.assertEqual(check["cautionUntil"],0)
        flag(desk,15)
        warned=field.wait("state",lambda p:p["cautionUntil"]>0)
        end=warned["cautionUntil"]
        self.assertEqual(end-warned["watch"]["tick"],40)
        self.assertEqual(warned["cautionTile"],15)
        flag(desk,16,until=end)
        flag(desk,15,until=end-1)
        step=self.walk(field,warned,15)
        self.assertEqual(step["cautionUntil"],end)
        self.walk(field,step,14)
        flag(desk,15,until=end)
        cleared=field.wait("state",lambda p:p["cautionUntil"]==0)
        self.assertEqual(cleared["cautionTile"],-1)
        desk.wait("state",lambda p:p["watch"]["tick"]>=end-34)
        flag(desk,16)
        new=field.wait("state",lambda p:p["cautionTile"]==16)
        desk.send("mark",channel=3)
        desk.send("lens",floor=0,action=-1)
        away=field.wait("state",lambda p:p["coverage"]==0)
        self.assertGreater(away["markUntil"],0)
        self.assertEqual(new["cautionUntil"],away["cautionUntil"])
        late=self.join("丙")
        self.assertEqual(late.wait("start")["cautionTile"],16)
        expired=field.wait("state",lambda p:p["cautionUntil"]==0)
        self.assertEqual(expired["watch"]["tick"],new["cautionUntil"])
        self.assertEqual(expired["cautionTile"],-1)

    def test_console_marker_is_shared_and_expires(self):
        a,b,start=self.open_round()
        a.send("mark",channel=2)
        b.send("equipment",lamp=False,radio=False)
        state=a.wait("state",lambda p:not self.player(p,b)["lamp"])
        self.assertEqual(-1,state["markTile"])
        self.walk(a,state,CONSOLE)
        a.send("lens",floor=1,action=0)
        a.send("mark",channel=3) # a different floor
        a.send("mark",channel=4,tile=9999)
        marked=a.wait("state",lambda p:p["markTile"]!=-1)
        self.assertEqual(192,marked["markTile"])
        self.assertEqual(30,marked["markUntil"]-marked["watch"]["tick"])
        self.assertEqual(marked,b.wait("state",lambda p:p["revision"]==marked["revision"]))
        a.send("lens",floor=1,action=-1)
        a.send("mark",channel=2)
        done=a.wait("state",lambda p:p["watch"]["tick"]>=marked["markUntil"])
        self.assertEqual(-1,done["markTile"])
        a.send("mark",channel=2)
        self.assertEqual(RELAYS[2],b.wait("state",lambda p:p["markUntil"]>marked["markUntil"])["markTile"])

    def test_shadow_blocks_its_corridor_until_it_passes(self):
        first, second, start = self.open_round()
        self.assertEqual(-1,start["shadow"]["tile"])
        start=first.wait("state",lambda p:p["shadow"]["tile"]==SHADOW)
        self.assertGreaterEqual(start["watch"]["tick"],53)
        before = SHADOW - 1
        self.walk(first, start, before)
        first.send("move", fromTile=before, tile=SHADOW)
        self.assertIn("影子挡住", first.wait("error")["message"])

        moving = first.wait("state", lambda p: p["shadow"]["fromTile"] == SHADOW)
        peer_view = second.wait("state", lambda p: p["revision"] == moving["revision"])
        self.assertEqual(moving["shadow"], peer_view["shadow"])
        first.send("move", fromTile=before, tile=SHADOW)
        self.assertIn("影子挡住", first.wait("error")["message"])

        first.wait("state", lambda p: p["shadow"]["tile"] != SHADOW and p["shadow"]["fromTile"] == -1)
        first.send("move", fromTile=before, tile=SHADOW)
        first.wait("state", lambda p: self.player(p, first)["tile"] == SHADOW)

    def test_cornered_shadow_releases_the_corridor(self):
        first, second, start = self.open_round()
        start=first.wait("state",lambda p:p["shadow"]["tile"]==SHADOW)
        one_side, other_side = SHADOW - 1, SHADOW + WIDTH
        first_arrival = self.walk(first, start, one_side)
        peer_view = second.wait("state", lambda p: p["revision"] == first_arrival["revision"])
        self.walk(second, peer_view, other_side)
        first.wait("state", lambda p: p["shadow"]["tile"] == -1)
        first.send("move", fromTile=one_side, tile=SHADOW)
        first.wait("state", lambda p: self.player(p, first)["tile"] == SHADOW)
        revived = first.wait("state", lambda p: p["shadow"]["tile"] >= 0)
        self.assertNotIn(revived["shadow"]["tile"], {p["tile"] for p in revived["players"]})

    def test_sprint_cost_exhaustion_and_recovery(self):
        first, second, start = self.open_round()
        tile = self.player(start, first)["tile"]
        self.assertEqual(100, self.player(start, first)["condition"]["stamina"])
        first.send("move", fromTile=tile, tile=13, run=True)
        first.wait("error")
        for step in range(5):
            target = 27 if tile == 14 else 14
            first.send("move", fromTile=tile, tile=target, run=True)
            state = first.wait("state", lambda p: self.player(p, first)["tile"] == target)
            condition = self.player(state, first)["condition"]
            self.assertEqual(100 - 18 * (step + 1), condition["stamina"])
            self.assertTrue(condition["running"])
            tile = target
            if step == 0:
                other_view = second.wait("state", lambda p: p["revision"] == state["revision"])
                self.assertEqual(condition, self.player(other_view, first)["condition"])
                first.send("move", fromTile=tile, tile=14, run=True)
                self.assertIn("上一步冲刺", first.wait("error")["message"])
            time.sleep(.51)
        self.assertTrue(condition["exhausted"])
        first.send("move", fromTile=tile, tile=14, run=True)
        walked = first.wait("state", lambda p: self.player(p, first)["tile"] == 14)
        depleted = self.player(walked, first)["condition"]
        self.assertFalse(depleted["running"])
        self.assertEqual(10, depleted["stamina"])
        recovered = first.wait("state", lambda p: not self.player(p, first)["condition"]["exhausted"])
        self.assertGreaterEqual(self.player(recovered, first)["condition"]["stamina"], 35)
        first.send("move", fromTile=14, tile=27, run=True)
        resumed = first.wait("state", lambda p: self.player(p, first)["tile"] == 27)
        self.assertTrue(self.player(resumed, first)["condition"]["running"])

    def test_san_reacts_to_shadow_and_recovers_in_shelter(self):
        first, second, start = self.open_round()
        start=first.wait("state",lambda p:p["shadow"]["tile"]==SHADOW)
        self.walk(first, start, SHADOW-1)
        tense = first.wait("state", lambda p: self.player(p, first)["condition"]["san"] <= 83)
        observed = second.wait("state", lambda p: p["revision"] == tense["revision"])
        self.assertEqual(self.player(tense, first)["condition"], self.player(observed, first)["condition"])
        self.assertEqual(100, self.player(tense, second)["condition"]["san"])
        self.assertTrue(self.player(observed, first)["condition"]["straining"])
        self.assertFalse(self.player(observed, second)["condition"]["straining"])
        safe = self.walk(first, tense, CONSOLE)
        entry_san = self.player(safe, first)["condition"]["san"]
        recovered = first.wait("state", lambda p: self.player(p, first)["condition"]["san"] > entry_san)
        self.assertEqual(CONSOLE, self.player(recovered, first)["tile"])
        self.assertFalse(self.player(recovered, first)["condition"]["straining"])

    def test_contact_rescue_and_team_loss(self):
        first, second, start = self.open_round()
        self.assertEqual(27, self.player(start,second)["tile"])
        self.walk(first, start, 192)  # watcher, constant exposure
        lost = first.wait("state", lambda p: self.player(p,first)["condition"]["lost"])
        first.send("move", fromTile=192, tile=179)
        self.assertIn("失神", first.wait("error")["message"])
        self.walk(second, lost, 179)
        progress = second.wait("state",lambda p: self.player(p,first)["condition"]["aid"]>0)
        self.walk(second,progress,178)
        cancelled = second.wait("state",lambda p: self.player(p,first)["condition"]["aid"]==0)
        self.assertTrue(self.player(cancelled, first)["condition"]["lost"])
        self.walk(second,cancelled,179)
        saved=second.wait("state",lambda p:p["rescues"]==1)
        self.assertEqual(55,self.player(saved,first)["condition"]["san"])
        self.assertEqual(25,self.player(saved,first)["condition"]["grace"])
        self.assertEqual(0,self.player(saved,second)["condition"]["grace"])
        self.assertFalse(self.player(saved,first)["condition"]["lost"])
        self.assertEqual(saved,first.wait("state",lambda p:p["revision"]==saved["revision"]))
        # Two cells apart in the same hazard, outside rescue range.
        self.walk(second,saved,178)
        protected=second.wait("state",lambda p:0<self.player(p,first)["condition"]["grace"]<20)
        self.assertFalse(self.player(protected,first)["condition"]["straining"])
        self.assertEqual(55,self.player(protected,first)["condition"]["san"])
        spent=second.wait("state",lambda p:self.player(p,first)["condition"]["grace"]==0)
        self.assertTrue(self.player(spent,first)["condition"]["straining"])
        result=second.wait("state",lambda p:p["failed"])
        self.assertEqual(result,first.wait("state",lambda p:p["failed"]))
        self.assertFalse(result["submitted"])
        self.assertGreater(result["seconds"],0)
        self.assertTrue(all(p["condition"]["lost"] for p in result["players"]))
        lobby=first.wait("lobby",lambda p:"全员失神" in p.get("message",""))
        self.assertTrue(all(not p["ready"] for p in lobby["players"]))
        first.send("ready",ready=True)
        second.send("ready",ready=True)
        new=first.wait("start")
        self.assertEqual(new["rescues"],0)
        self.assertTrue(all(p["condition"]["san"]==100 for p in new["players"]))

    def test_volunteer_reserved_seat_and_frozen_ledger(self):
        desk,field,third=[self.resilient(s) for s in ("台","外","补")]
        desk.send("volunteer",volunteer=True)
        third.wait("lobby",lambda s:self.player(s,desk)["volunteer"])
        for c in (desk,field,third):
            c.send("ready",ready=True)
        state=desk.wait("start")
        self.assertIsNone(state["ledger"])
        self.walk(desk,state,CONSOLE)
        desk.send("volunteer",volunteer=False)
        for i,tile in enumerate(RELAYS):
            self.walk(field,state,tile)
            if i==0:
                field.send("panel",tile=tile,panel=1,reading=326)
                desk.wait("state",lambda s:self.player(s,field)["panel"]==1)
                desk.send("link",tile=CONSOLE,link=1)
                field.wait("state",lambda s:self.player(s,desk)["link"]==1)
            field.send("record",task=i,tile=tile)
            state=desk.wait("state",lambda s:s["records"]&(1<<i))
        self.assertTrue(self.player(state,desk)["volunteer"])
        third.close()
        desk.wait("state",lambda s:s["absent"])
        for args in ({},{"together":False},{"together":True}):
            desk.send("submit",tile=CONSOLE,**args)
            self.assertIn("未归",desk.wait("error")["message"])
        resumed=self.resilient("补",third.ticket,state["shift"])
        resumed.wait("start")
        desk.send("submit",tile=CONSOLE,together=False)
        result=desk.wait("state",lambda s:s["submitted"])
        ledger=result["ledger"]
        self.assertEqual([row["boxes"] for row in ledger],[0,7,0])
        self.assertEqual([row["bridges"] for row in ledger],[1,0,0])
        self.assertEqual(ledger[2]["id"],third.id)
        resumed.close()
        late=self.join("新")
        self.assertEqual(late.wait("start")["ledger"],ledger)
        lobby=desk.wait("lobby",lambda s:"完成" in s.get("message",""))
        self.assertFalse(any(p["volunteer"] for p in lobby["players"]))

    def test_shared_tasks_and_submission(self):
        first, second, start = self.open_round()
        tile = self.player(start, first)["tile"]
        self.assertEqual(14, tile)
        for source, target in ((15, 16), (14, 13), (14, 16), (14, 28), (14, 14 + FLOOR_AREA)):
            first.send("move", fromTile=source, tile=target)
            first.wait("error")
        first.send("turn", heading=4)
        first.wait("error")
        first.send("equipment", lamp="false", radio=False)
        first.wait("error")
        first.send("equipment", lamp=False, radio=True)
        equipped = second.wait("state", lambda p: self.player(p, first)["radio"])
        self.assertEqual(1, equipped["revision"])
        self.assertFalse(self.player(equipped, first)["lamp"])

        first.send("record", task=0, tile=RELAYS[0])
        first.wait("error")
        for index, target in enumerate(RELAYS):
            first.send("submit", tile=CONSOLE)
            first.wait("error")
            current = self.walk(first, equipped if index == 0 else recovered, target)
            first.send("record", task=index, tile=target)
            recovered = first.wait("state", lambda p: p["records"] == (1 << (index + 1)) - 1)
            self.assertEqual(current["revision"] + 1, recovered["revision"])
            self.assertEqual(recovered, second.wait("state", lambda p: p["revision"] == recovered["revision"]))
            first.send("record", task=index, tile=target)
            self.assertIn("已由队伍", first.wait("error")["message"])
        first.send("submit", tile=CONSOLE)
        first.wait("error")
        self.walk(first, recovered, CONSOLE)
        first.send("submit", tile=CONSOLE)
        self.assertEqual(first.wait("state", lambda p: p["submitted"]), second.wait("state", lambda p: p["submitted"]))
        lobby = first.wait("lobby", lambda p: "完成" in p.get("message", ""))
        self.assertTrue(all(not p["ready"] for p in lobby["players"]))

    def test_late_join_and_dropout(self):
        first, second, start = self.open_round()
        self.walk(first, start, RELAYS[0])
        first.send("record", task=0, tile=RELAYS[0])
        first.wait("state", lambda p: p["records"] == 1)
        third = self.join("丙号")
        joined = third.wait("start")
        self.assertEqual(start["seed"], joined["seed"])
        self.assertEqual(1, joined["records"])
        self.assertEqual(3, len(joined["players"]))
        first.wait("state", lambda p: len(p["players"]) == 3)
        third.close()
        first.wait("state", lambda p: len(p["players"]) == 2)
        second.close()
        lobby = first.wait("lobby", lambda p: len(p["players"]) == 1)
        self.assertFalse(lobby["players"][0]["ready"])
        first.send("equipment", lamp=True, radio=False)
        first.wait("error")

    def test_competing_record_requests_count_once(self):
        first, second, start = self.open_round()
        left = self.walk(first, start, RELAYS[0])
        synced = second.wait("state", lambda p: p["revision"] == left["revision"])
        right = self.walk(second, synced, RELAYS[0])
        first.wait("state", lambda p: p["revision"] == right["revision"])
        first.send("record", task=0, tile=RELAYS[0])
        second.send("record", task=0, tile=RELAYS[0])
        recorded = first.wait("state", lambda p: p["records"] == 1)
        self.assertEqual(recorded, second.wait("state", lambda p: p["records"] == 1))
        self.assertEqual(right["revision"] + 1, recorded["revision"])
        first.send("turn", heading=2)
        self.assertEqual(recorded["revision"] + 1, first.wait("state")["revision"])

    def test_bad_frames_do_not_stop_other_connections(self):
        cases = (
            (b'{"type":"hello","version":2}\n', "版本"),
            (b"x" * 32768 + b"\n", "大小"),
            (b'{"type":"hello","version":4,"name":"\x80"}\n', "UTF-8"),
        )
        for frame, expected in cases:
            with self.subTest(expected=expected):
                peer = self.connect()
                peer.socket.sendall(frame)
                try:
                    if expected == "大小":
                        line = peer.stream.readline()
                        if line:
                            self.assertIn(expected, json.loads(line)["message"])
                    else:
                        self.assertIn(expected, peer.wait("error")["message"])
                    self.assertEqual(b"", peer.stream.readline())
                except ConnectionResetError:
                    if expected != "大小":
                        raise
        self.join("正常连接")

    def test_normal_rounds_change_seed_and_share_it_with_the_team(self):
        self.stop_server(self.server)
        self.start_server(None)
        first = self.join("甲号")
        preview = first.wait("lobby")["nextSeed"]
        second = self.join("乙号")
        self.assertEqual(preview,second.wait("lobby")["nextSeed"])
        first.send("ready", ready=True)
        first.wait("lobby", lambda p: p["players"][0]["ready"])
        first.send("ready", ready=False)
        cancel = first.wait("lobby", lambda p: not p["players"][0]["ready"])
        self.assertEqual(preview,cancel["nextSeed"])
        first.send("ready", ready=True)
        second.send("ready", ready=True)
        original = first.wait("start")
        self.assertEqual(preview,original["seed"])
        self.assertEqual(original, second.wait("start"))

        second.close()
        upcoming=first.wait("lobby", lambda packet: len(packet["players"]) == 1)["nextSeed"]
        replacement = self.join("丙号")
        first.send("ready", ready=True)
        replacement.send("ready", ready=True)
        next_round = first.wait("start")
        self.assertEqual(upcoming,next_round["seed"])
        self.assertEqual(next_round, replacement.wait("start"))
        self.assertNotEqual(original["seed"], next_round["seed"])


if __name__ == "__main__":
    unittest.main()
