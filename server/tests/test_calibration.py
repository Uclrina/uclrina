"""Independent console and field clients using the normal TCP protocol."""
import unittest
import test_protocol as wire


class CalibrationChecks(unittest.TestCase):
    setUp = wire.ServerChecks.setUp
    start_server = wire.ServerChecks.start_server
    stop_server = staticmethod(wire.ServerChecks.stop_server)
    connect = wire.ServerChecks.connect
    join = wire.ServerChecks.join
    player = wire.ServerChecks.player
    walk = wire.ServerChecks.walk
    open_round = wire.ServerChecks.open_round

    def test_link_requires_both_ends_and_clears(self):
        a,b,start=self.open_round()
        m=self.walk(a,start,wire.CONSOLE)
        a.send("link",link=1,tile=wire.CONSOLE)
        b.send("panel",tile=wire.RELAYS[0],panel=1,reading=6)
        b.send("link",tile=wire.CONSOLE,link=1)
        late=self.join("丙")
        fresh=late.wait("start")
        self.assertTrue(all(not p["panel"] and not p["link"] for p in fresh["players"]))
        here=self.walk(b,m,wire.RELAYS[0])
        for panel,reading in [(0,65),(1,1029),(1,-1),(2,110),(4,0)]:
            b.send("panel",tile=wire.RELAYS[0],panel=panel,reading=reading)
        b.send("equipment",lamp=False,radio=False)
        clean=b.wait("state",lambda p:not self.player(p,b)["lamp"])
        self.assertEqual(self.player(clean,b)["panel"],0)
        b.send("panel",tile=wire.RELAYS[0],panel=1,reading=326)
        online=a.wait("state",lambda p:self.player(p,b)["panel"]==1)
        self.assertEqual(self.player(online,b)["reading"],326)
        a.send("link",link=2,tile=wire.CONSOLE)
        a.send("link",link=1,tile=wire.CONSOLE)
        paired=a.wait("state",lambda p:self.player(p,a)["link"]>0)
        self.assertEqual(self.player(paired,a)["link"],1)
        self.assertEqual(paired,late.wait("state",lambda p:p["revision"]==paired["revision"]))
        self.assertEqual(paired["records"],0)
        b.send("panel",panel=0,reading=0)
        gone=a.wait("state",lambda p:not self.player(p,b)["panel"])
        self.assertEqual(self.player(gone,a)["link"],0)
        b.send("panel",tile=wire.RELAYS[0],panel=1,reading=1)
        again=a.wait("state",lambda p:self.player(p,b)["panel"]==1)
        self.assertEqual(self.player(again,a)["link"],0)
        a.send("link",link=1,tile=wire.CONSOLE)
        a.wait("state",lambda p:self.player(p,a)["link"]==1)
        b.close()
        after=a.wait("state",lambda p:len(p["players"])==2)
        self.assertEqual(self.player(after,a)["link"],0)
        self.assertEqual(after["records"],0)
