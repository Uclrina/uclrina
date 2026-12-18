"""Two instrumented Unity players and their bundled server on loopback, with delayed, split writes."""
import argparse
import asyncio
import json
import pathlib
import random
import re
import subprocess

HOST="127.0.0.1"

def audit_rounds(snapshots):
    # The bundled test server sends a common state to both QA players.
    # Keep aggregate counters only. Do not save names or message bodies.
    round_count=0
    for state in snapshots:
        if state["type"]=="start":
            round_count+=1
            floors=set()
            alerts=set()
            losses=[]
            missing={}
            work=[]
            aid=[]
            records=[state["records"]]
        if state["records"]!=records[-1]:
            records.append(state["records"])
        tick=state["watch"]["tick"]
        for p in state["players"]:
            floor=p["tile"]//117+1
            floors.add(floor)
            if p["condition"]["lost"]:
                if p["id"] not in missing:
                    losses.append((floor,tick))
                    missing[p["id"]]=tick
                if p["condition"]["aid"] and missing[p["id"]] is not None:
                    aid.append((floor,tick-missing[p["id"]]))
                    missing[p["id"]]=None
            else:
                missing.pop(p["id"],None)
                if state["watch"]["alerts"] & (1<<(floor-1)):
                    alerts.add(floor)
            if p["panel"] and p["panel"] not in work:
                work.append(p["panel"])
        if state["submitted"] or state["failed"]:
            print("round",round_count,"visited",sorted(floors),"alert floors",sorted(alerts),
                  "record masks",records,"panel telemetry",work,"losses (floor,tick)",losses,"first contact (floor,wait ticks)",aid)
            if round_count==1:
                assert state["failed"] and state["rescues"]>=1 and aid and len(losses)>=3
            else:
                # A fast solo adjustment may finish before the optional remote
                # gauge first transmits. Check the server's durable task bits.
                assert state["submitted"] and records==[0,1,3,7] and len(floors)==7
    assert round_count==2


async def trial(player, output, port, voice=False):
    bundle=player.parent/"Server"
    dll=player.parent/"LastShift_Data/Managed/Assembly-CSharp.dll"
    if b"ShiftRun" not in dll.read_bytes():
        raise ValueError("An isolated ShiftRun test build is required")
    output.mkdir(parents=True)
    clients=[]
    counts=[]
    snapshots=[]
    voice_frames=0
    flags=subprocess.CREATE_NO_WINDOW
    server=await asyncio.create_subprocess_exec(str(bundle/"Runtime/dotnet.exe"),str(bundle/"LastShift.Server.dll"),
        "--port",str(port),"--bind",HOST,"--seed","317493","--owner","stdin",
        stdin=asyncio.subprocess.PIPE,stdout=asyncio.subprocess.PIPE,creationflags=flags)
    async def forward(reader,writer,seat,direction):
        nonlocal voice_frames
        import sys
        from pathlib import Path
        sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"server/tests"))
        from frames import Frames
        frames=Frames()
        rand=random.Random(317493+seat*3+direction)
        chunks=splits=spikes=0
        try:
            while data:=await reader.read(16384):
                if seat==0 and direction==1:
                    for msg in frames.feed(data):
                        if msg["type"]=="voice":
                            voice_frames+=1
                        if msg["type"] in ("start","state"):
                            snapshots.append({k:msg[k] for k in ("type","failed","submitted","records","rescues","watch")})
                            snapshots[-1]["players"]=[{k:p[k] for k in ("id","tile","condition","panel")} for p in msg["players"]]
                chunks+=1
                delay=rand.uniform(.012,.045)
                if chunks%83==0:
                    delay+=.28
                    spikes+=1
                await asyncio.sleep(delay)
                if chunks%7==0 and len(data)>16:
                    cut=rand.randint(1,15)
                    writer.write(data[:cut])
                    await writer.drain()
                    await asyncio.sleep(.005)
                    data=data[cut:]
                    splits+=1
                writer.write(data)
                await writer.drain()
        except ConnectionError:
            pass
        finally:
            counts.append((seat,direction,chunks,splits,spikes))
            writer.close()
    peers=[]
    async def client(reader,writer):
        seat=len(peers)
        peers.append(asyncio.current_task())
        upstream,pipe=await asyncio.open_connection(HOST,port)
        await asyncio.gather(forward(reader,pipe,seat,0),forward(upstream,writer,seat,1))
    try:
        ready=(await asyncio.wait_for(server.stdout.readline(),10)).decode().strip()
        if ready!=f"LISTENING {HOST}:{port}":raise RuntimeError(ready)
        async with await asyncio.start_server(client,HOST,0) as listener:
            loopPort=listener.sockets[0].getsockname()[1]
            startup=subprocess.STARTUPINFO()
            startup.dwFlags|=subprocess.STARTF_USESHOWWINDOW
            startup.wShowWindow=subprocess.SW_HIDE
            for role in "AB":
                proc=await asyncio.create_subprocess_exec(str(player),"-batchmode","-force-d3d11","-wayfinding",
                    *(["-voiceCheck"] if voice else []),
                    "-screen-width","1280","-screen-height","720","-screen-fullscreen","0","-operator",role,
                    "-tcp",str(loopPort),"-evidence",str(output),"-logFile",str(output/f"{role}.log"),
                    startupinfo=startup,creationflags=flags)
                clients.append(proc)
                print(role,proc.pid,flush=True)
                await asyncio.sleep(.85)
            codes=await asyncio.wait_for(asyncio.gather(*(p.wait() for p in clients)),390)
            if any(codes):raise RuntimeError(codes)
            await asyncio.wait_for(asyncio.gather(*peers),5)
            for role in "AB":
                log=(output/f"{role}.log").read_text(encoding="utf8")
                events=re.findall(rf'^QA {role} (saved|loss|reset0|win|reset1) ',log,re.M)
                if events!=["saved","loss","reset0","win","reset1"] or "QA COMPLETE" not in log or "Exception:" in log:
                    raise RuntimeError((role,events))
                print(role,*events)
                if voice:
                    for lap in (0,1):
                        if f"VOICE {lap} seat={int(role=='B')} peers={int(role=='A')}" not in log or f"REPORT {lap} " not in log:
                            raise RuntimeError("voice state missing")
            if voice:
                print("synthetic blocks relayed to seat 0",voice_frames)
                if not 80<=voice_frames<=90:raise RuntimeError("voice delivery outside expected range")
            for line in sorted(counts):print("seat direction chunks splits spikes",*line)
            if len(counts)!=4 or not all(row[3] for row in counts) or not sum(row[4] for row in counts):
                raise RuntimeError("insufficient traffic")
            audit_rounds(snapshots)
            print("PASS")
    finally:
        for proc in clients:
            if proc.returncode is None:proc.terminate()
        await asyncio.gather(*(p.wait() for p in clients))
        server.stdin.close()
        try:await asyncio.wait_for(server.wait(),5)
        except asyncio.TimeoutError:
            server.terminate()
            await server.wait()


if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("player",type=pathlib.Path)
    parser.add_argument("output",type=pathlib.Path)
    parser.add_argument("--port",type=int,default=25380)
    parser.add_argument("--voice",action="store_true",help="Send synthetic team audio before both shifts")
    args=parser.parse_args()
    asyncio.run(trial(args.player.resolve(),args.output.resolve(),args.port,args.voice))
