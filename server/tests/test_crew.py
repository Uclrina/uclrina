"""Rotating field, relief and console roles. Run from unittest discovery."""
import concurrent.futures
import threading
import time
import queue
import json
import socket
import unittest
import test_protocol as protocol


class LiveClient(protocol.Client):
    """Keep reading even when another seat is walking or doing a task."""
    def __init__(self, port):
        super().__init__(port)
        self.inbox = queue.Queue()
        self.reader = threading.Thread(target=self.receive, daemon=True)
        self.reader.start()

    def receive(self):
        try:
            for msg in self.messages:
                self.inbox.put(msg)
        except OSError:
            pass
        finally:
            self.inbox.put(None)

    def wait_for(self, condition):
        deadline = time.monotonic() + 40
        while (remaining := deadline - time.monotonic()) > 0:
            message = self.inbox.get(timeout=remaining)
            if message is None:
                raise AssertionError(f"{self.id} disconnected")
            if condition(message):
                return message
        raise AssertionError(f"{self.id} timed out")

    def close(self):
        self.stop_heartbeat.set()
        try:
            self.socket.shutdown(socket.SHUT_RDWR)
        except OSError:
            pass
        self.reader.join(timeout=3)
        super().close()


class CrewChecks(unittest.TestCase):
    setUp = protocol.ServerChecks.setUp
    start_server = protocol.ServerChecks.start_server
    stop_server = staticmethod(protocol.ServerChecks.stop_server)
    def connect(self):
        client = LiveClient(self.port)
        self.addCleanup(client.close)
        return client

    join = protocol.ServerChecks.join
    player = protocol.ServerChecks.player
    walk = protocol.ServerChecks.walk

    def test_badge_reuse_after_leave(self):
        clients = [self.join(str(i)) for i in range(4)]
        def badges(n):
            state = clients[0].wait("lobby", lambda packet: len(packet["players"]) == n)
            return {p["id"]: p["badge"] for p in state["players"]}
        original = badges(4)
        gone = clients[1]
        gone.socket.shutdown(socket.SHUT_RDWR)
        old = original.pop(gone.id)
        self.assertEqual(original, badges(3))
        replacement = self.join("替班")
        original[replacement.id] = old
        self.assertEqual(original, badges(4))

    def test_three_full_shifts(self):
        clients = [self.join(f"夜班{i}") for i in range(8)]
        for index in range(3):
            duty = clients[index:] + clients[:index]
            operator, relief, *crew = duty
            for client in clients:
                client.send("ready", ready=True)
            start = operator.wait("start")
            self.assertEqual(len({p["tile"] for p in start["players"]}), 8)
            self.assertEqual(sorted(p["badge"] for p in start["players"]), list(range(1, 9)))
            self.assertEqual((start["rescues"], start["records"], start["markUntil"]), (0, 0, 0))
            for client in clients:
                if client != operator:
                    self.assertEqual(start, client.wait("start"))
            self.walk(operator, start, protocol.CONSOLE)
            operator.send("lens", floor=1, action=0)
            operator.send("mark", channel=4)
            packet = operator.wait("state", lambda s: s["markTile"] == 192)
            for client in duty[1:]:
                self.assertEqual(packet, client.wait("state", lambda s: s["revision"] == packet["revision"]))
            operator.send("lens", floor=1, action=-1)
            with concurrent.futures.ThreadPoolExecutor(max_workers=6) as pool:
                barrier = threading.Barrier(len(crew), timeout=25)
                def approach(client):
                    stair = self.walk(client, packet, 183)
                    barrier.wait()
                    return self.walk(client, stair, 192)
                jobs = [pool.submit(approach, client) for client in crew]
                for job in jobs:
                    job.result(timeout=35)
            def lost(state):
                return sum(p["condition"]["lost"] for p in state["players"])
            collapse = relief.wait("state", lambda s: lost(s) == 6)
            self.assertFalse(collapse["failed"])
            self.walk(relief, collapse, 179)
            saved = relief.wait("state", lambda s: s["rescues"] == 6)
            self.assertEqual(lost(saved), 0)
            self.assertEqual(saved["markUntil"], 0)
            with concurrent.futures.ThreadPoolExecutor(max_workers=3) as pool:
                def repair(task):
                    client = crew[task]
                    destination = protocol.RELAYS[task]
                    self.walk(client, saved, destination)
                    client.send("record", task=task, tile=destination)
                list(pool.map(repair, range(3)))
            operator.wait("state", lambda s: s["records"] == 7)
            operator.send("submit", tile=protocol.CONSOLE, together=True)
            self.assertIn("未归",operator.wait("error")["message"])
            operator.send("submit", tile=protocol.CONSOLE)
            final = operator.wait("state", lambda s: s["submitted"])
            self.assertEqual((final["checkedIn"],final["shiftSize"]), (1,8))
            rows={p["id"]:p for p in final["ledger"]}
            self.assertEqual(len(rows),8)
            self.assertEqual([rows[c.id]["watched"] for c in duty],[2]+[0]*7)
            self.assertEqual([rows[c.id]["boxes"] for c in duty],[0,0,1,2,4,0,0,0])
            self.assertEqual(rows[relief.id]["assists"],6)
            self.assertTrue(all(rows[c.id]["lastLoss"] in (2,-1) for c in crew))
            self.assertTrue(final["missing"])
            self.assertFalse(final["failed"])
            for client in clients:
                if client != operator:
                    self.assertEqual(final, client.wait("state", lambda s: s["submitted"]))
                lobby = client.wait("lobby")
                self.assertEqual(len(lobby["players"]), 8)
                self.assertFalse(any(p["ready"] for p in lobby["players"]))
            print(f'8 seats round {index+1} operator={operator.id} rescued={final["rescues"]} '
                  f'records={final["records"]} seconds={final["seconds"]} lobby=8', flush=True)

