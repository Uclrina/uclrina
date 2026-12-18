"""Loopback application downlink. No IP/TCP/TLS headers. Optional psutil for RSS."""
from pathlib import Path
import argparse
import socket
import struct
import subprocess
import threading
import time
from test_protocol import Client
try:
    import psutil
except ImportError:
    psutil=None

def measure(dll,n,seconds):
    proc=subprocess.Popen(["dotnet",str(dll),"--port","0","--udp","off","--seed","317493","--owner","stdin"],
        stdin=subprocess.PIPE,stdout=subprocess.PIPE)
    clients=[]
    readers=[]
    try:
        port=int(proc.stdout.readline().rsplit(b":",1)[1])
        for i in range(n):
            c=Client(port)
            clients.append(c)
            c.socket.setsockopt(socket.IPPROTO_TCP,socket.TCP_NODELAY,1)
            c.send("hello",version=4,name="Player"+str(i))
            c.wait("welcome")
        for c in clients: c.send("ready",ready=True)
        def drain(c):
            for msg in c.messages:
                if msg["type"]=="error": raise AssertionError(msg)
        for c in clients:
            c.wait("start")
            worker=threading.Thread(target=drain,args=(c,),daemon=True)
            readers.append(worker)
            worker.start()
            c.send("listen",mode=2)
            c.start_heartbeat()
        time.sleep(.5)
        def totals():
            return [sum(getattr(c.frames,k) for c in clients) for k in ("total","voice","full","patch")]
        monitor=psutil.Process(proc.pid) if psutil else None
        for talk in (0,2,n):
            before=totals()
            if monitor: monitor.cpu_percent()
            start=time.perf_counter()
            for step in range(25*seconds):
                for j,c in enumerate(clients):
                    if step%10==j: c.send("turn",heading=(step//10)%4)
                    if j<talk:
                        # A fixed-size 12 kbit/s Opus payload surrogate, never played.
                        c.seq+=1
                        with c.send_lock:
                            c.socket.sendall(struct.pack("<BHBBH",254,64,3,0,c.seq & 65535)+bytes(60))
                time.sleep(max(0,start+(step+1)*.04-time.perf_counter()))
            total,voice,full,patch=[a-b for a,b in zip(totals(),before)]
            expected=talk*(n-1)*seconds*25
            assert all(r.is_alive() for r in readers) and patch and voice>=expected*.95
            usage=f"RSS {monitor.memory_info().rss/1048576:.1f} MiB, CPU {monitor.cpu_percent()}%" if monitor else ""
            print(f"{n} seats {talk} talk: {total*8/seconds/1e6:.3f} Mbps, {voice}/{expected} voice, {full} full, {patch} patch. {usage}",flush=True)
    finally:
        proc.stdin.close()
        try: proc.wait(5)
        except subprocess.TimeoutExpired:
            proc.kill()
            proc.wait()
        for t in readers: t.join(2)
        for c in clients: c.close()
        proc.stdout.close()

if __name__=="__main__":
    p=argparse.ArgumentParser()
    p.add_argument("--dll",type=Path,default=Path(__file__).resolve().parents[1]/"bin/Release/net10.0/LastShift.Server.dll")
    p.add_argument("--seconds",type=int,default=6)
    args=p.parse_args()
    for size in [4,8]: measure(args.dll,size,args.seconds)

