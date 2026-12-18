"""Exercise a clean extracted Windows release. No QA scripts in the game.

Two TCP fixtures start a real match and collect A. Two unmodified players
then join by invitation. They stay at spawn while the fixtures finish.
"""
from pathlib import Path
import subprocess
import sys
import time
import unittest
from concurrent.futures import ThreadPoolExecutor
from threading import Event

sys.path.insert(0,str(Path(__file__).resolve().parents[2]/'server/tests'))
import test_protocol as wire

class InvitedPlayers(unittest.TestCase):
    connect=wire.ServerChecks.connect
    join=wire.ServerChecks.join
    player=wire.ServerChecks.player
    walk=wire.ServerChecks.walk
    open_round=wire.ServerChecks.open_round

    def launch(self,args):
        info=subprocess.STARTUPINFO()
        info.dwFlags|=subprocess.STARTF_USESHOWWINDOW
        info.wShowWindow=subprocess.SW_HIDE
        proc=subprocess.Popen(args,creationflags=subprocess.CREATE_NO_WINDOW,startupinfo=info,
                              stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,encoding='utf-8')
        self.addCleanup(wire.ServerChecks.stop_server,proc)
        return proc

    def test_packaged_shift(self):
        folder=game/'Server'
        srv=self.launch([folder/'Runtime/dotnet.exe',folder/'LastShift.Server.dll','--port','0','--seed','317493'])
        address=srv.stdout.readline().split()[-1]
        self.assertTrue(address.startswith('127.0.0.1:'))
        self.port=int(address.split(':')[1])
        field,desk,state=self.open_round()
        self.walk(desk,state,wire.CONSOLE)
        # Keep the second fixture reading while the field fixture is on the
        # stairs. A real Unity client drains snapshots on every Update.
        stop=Event()
        def read_desk():
            while not stop.is_set():
                packet=desk.wait_for(lambda p:True)
                if packet["type"]=="error":self.fail(packet["message"])
                if packet.get("submitted"):return packet
                if packet.get("failed"):self.fail("Crew lost")
        pool=ThreadPoolExecutor(max_workers=1)
        self.addCleanup(pool.shutdown)
        self.addCleanup(stop.set)
        reader=pool.submit(read_desk)
        self.walk(field,state,wire.RELAYS[0])
        field.send("record",tile=wire.RELAYS[0],task=0)
        state=field.wait("state",lambda s:s["records"]==1)
        guests=[]
        for seat in range(2):
            log=out/f'player{seat}.log'
            name=f'Night{seat}'
            proc=self.launch([game/'LastShift.exe','-batchmode','-force-d3d11','-screen-width','1280',
                              '-screen-height','720','-logFile',log,'-shiftJoin',address,'-shiftName',name])
            state=field.wait("state",lambda s:len(s["players"])==3+seat)
            entrant=next(p for p in state["players"] if p["name"]==name)
            self.assertIn(entrant["tile"],(14,27))
            self.assertFalse(entrant["ready"])
            guests.append((proc,log))
            print(name,'joined with',state['records'],'box, tile',entrant['tile'],flush=True)
        for index in (1,2):
            tile=wire.RELAYS[index]
            self.walk(field,state,tile)
            field.send("record",task=index,tile=tile)
            state=field.wait("state",lambda s:s["records"]&(1<<index))
        self.walk(field,state,wire.CONSOLE)
        desk.send("submit",tile=wire.CONSOLE,together=True)
        final=reader.result(timeout=10)
        self.assertEqual((final["checkedIn"],final["shiftSize"],final["records"]),(4,4,7))
        lobby=desk.wait("lobby",lambda s:"完成" in s.get("message",""))
        self.assertEqual(len(lobby["players"]),4)
        self.assertFalse(any(p["ready"] for p in lobby["players"]))
        for proc,log in guests:
            for _ in range(80):
                self.assertIsNone(proc.poll())
                text=log.read_text(encoding='utf-8',errors='replace')
                if 'Shift returned to lobby.' in text:break
                time.sleep(.1)
            self.assertRegex(text,r'Shift entered seed=317493 crew=[34] records=1')
            self.assertIn('Shift ended success=True records=7 home=4/4',text)
            self.assertIn('Shift returned to lobby.',text)
            self.assertNotRegex(text,'Exception:|Shader error|Crash!!!')
            print(log.name,'PASS late entry, result, lobby',flush=True)

if __name__=='__main__':
    game,out=map(lambda s:Path(s).resolve(),sys.argv[1:])
    out.mkdir()
    unittest.main(argv=[sys.argv[0]],verbosity=2)
