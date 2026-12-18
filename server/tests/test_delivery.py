"""Transport regression tests with an isolated server on loopback only."""
import base64
import os
from pathlib import Path
import secrets
import shutil
import socket
import ssl
import struct
import subprocess
import tempfile
import unittest
from test_protocol import Client
import test_protocol

class Delivery(unittest.TestCase):
    def launch(self, *args, port=0, secret=None):
        dll=Path(os.environ.get("LASTSHIFT_TEST_DLL") or Path(__file__).resolve().parents[1]/"bin/Release/net10.0/LastShift.Server.dll")
        server=subprocess.Popen(["dotnet",str(dll),"--port",str(port),"--seed","317493",*args],
            stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,encoding="utf-8",
            env=dict(os.environ, LASTSHIFT_ACCESS=secret or ""))
        self.addCleanup(test_protocol.ServerChecks.stop_server,server)
        line=server.stdout.readline()
        if secret:
            self.assertTrue(line.startswith("TLS SHA256 "),line)
            line=server.stdout.readline()
        self.assertTrue(line.startswith("LISTENING 127.0.0.1:"),line)
        if "--rooms" in args:
            self.assertEqual(server.stdout.readline().strip(),f"LISTENING 127.0.0.1:{port+1}")
        return int(line.split(":")[-1])

    def join(self, port, **options):
        c=Client(port)
        self.addCleanup(c.close)
        c.send("hello",version=4,name="夜班",**options)
        hello=c.wait("welcome")
        self.assertTrue(hello["compact"])
        c.id=hello["id"]
        return c, hello.get("udp")

    def test_separate_rooms(self):
        # Avoid adjacent OS ephemeral ports being allocated by other tests.
        for _ in range(64):
            port=15000+secrets.randbelow(18000)
            try:
                with socket.socket() as a, socket.socket() as b:
                    a.bind(("127.0.0.1",port))
                    b.bind(("127.0.0.1",port+1))
                    break
            except OSError:
                continue
        else:
            self.fail("No consecutive loopback ports")
        self.launch("--rooms","2","--udp","off",port=port)
        first,key=self.join(port,datagrams=True)
        self.assertFalse(key)
        other,_=self.join(port+1)
        last,_=self.join(port)
        for c in [first,other,last]:
            c.send("ready",ready=True)
        self.assertEqual(first.wait("start"),last.wait("start"))
        other.send("ping")
        msgs=[]
        other.wait_for(lambda m:msgs.append(m) or m["type"]=="pong")
        self.assertTrue(all(m["type"]!="start" and len(m.get("players",[]))<=1 for m in msgs))

    def test_route_and_tcp_fallback(self):
        port=self.launch()
        a,key=self.join(port,datagrams=True)
        b,_=self.join(port)
        udp=socket.socket(socket.AF_INET,socket.SOCK_DGRAM)
        self.addCleanup(udp.close)
        udp.connect(("127.0.0.1",port))
        udp.settimeout(2)
        token=base64.b64decode(key)
        for i in [0,1]:
            hello=token+bytes([i])
            udp.send(hello)
            self.assertEqual(hello,udp.recv(128))
        for c in [a,b]: c.send("ready",ready=True)
        for c in [a,b]:
            c.wait("start")
            c.send("listen",mode=2)
        for c in [a,b]: c.wait("listeners",lambda m:m["listeners"]==6)
        raw=bytes(range(60))
        msg=struct.pack("<BHBBH",254,64,3,8,1)+raw
        udp.send(bytes(16)+msg)
        udp.send(token+msg)
        udp.send(token+msg)
        self.assertEqual(b.wait("voice")["badge"],1)
        b.send("voice",audio=base64.b64encode(raw))
        frame=udp.recv(128)
        self.assertEqual(frame[:16],token)
        self.assertEqual(frame[20],2)
        self.assertEqual(frame[23:],raw)
        b.send("ping")
        self.assertEqual(b.wait_for(lambda m:m["type"] in ("pong","voice"))["type"],"pong")
        # Expired route must switch back without a reconnect.
        import time
        time.sleep(3.4)
        b.send("voice",audio=base64.b64encode(raw))
        self.assertEqual(a.wait("voice")["badge"],2)

    def test_delta_matches_json_and_resets(self):
        import time
        port=self.launch()
        compact,_=self.join(port)
        raw=Client(port)
        self.addCleanup(raw.close)
        raw.send("hello",version=4,name="旧街👻",compact=False)
        self.assertFalse(raw.wait("welcome")["compact"])
        for c in (compact,raw): c.send("ready",ready=True)
        self.assertEqual(raw.wait("start"),compact.wait("start"))
        end=time.monotonic()+5.7
        i=0
        while time.monotonic()<end:
            compact.send("turn",heading=i%4)
            state=compact.wait("state")
            self.assertEqual(state,raw.wait("state"))
            i+=1
            time.sleep(.04)
        self.assertGreaterEqual(compact.frames.full,2)
        self.assertGreater(compact.frames.patch,30)
        self.assertLess(compact.frames.total,raw.frames.total/4)
        before=compact.frames.full
        newcomer,_=self.join(port)
        newcomer.wait("start")
        self.assertEqual(compact.wait("state",lambda m:len(m["players"])==3),newcomer.wait("state"))
        self.assertGreater(compact.frames.full,before)

    def test_reject_legacy_and_malformed_voice(self):
        port=self.launch()
        c=Client(port)
        self.addCleanup(c.close)
        c.send("hello",version=3)
        self.assertIn("版本",c.wait("error")["message"])
        d,_=self.join(port)
        d.socket.sendall(bytes((254,101,0)))
        self.assertIn("长度",d.wait("error")["message"])

    def test_tls_access(self):
        tool=shutil.which("openssl") or "C:/Program Files/Git/usr/bin/openssl.exe"
        if not Path(tool).is_file(): self.skipTest("OpenSSL required")
        tmp=tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        def run(*args):
            subprocess.run([tool,*args],check=True,cwd=tmp.name,stderr=subprocess.PIPE)
        run("req","-new","-newkey","rsa:2048","-nodes","-x509","-days","1","-subj","/CN=localhost",
            "-addext","subjectAltName=DNS:localhost","-out","cert.pem","-keyout","key.pem")
        run("pkcs12","-export","-inkey","key.pem","-in","cert.pem","-out","server.pfx","-passout","pass:")
        secret=secrets.token_hex(16)
        port=self.launch("--tls",str(Path(tmp.name)/"server.pfx"),secret=secret)
        ctx=ssl.create_default_context(cafile=str(Path(tmp.name)/"cert.pem"))
        for password in ["wrong",secret]:
            with socket.create_connection(("127.0.0.1",port),timeout=4) as tcp:
                with ctx.wrap_socket(tcp,server_hostname="localhost") as tls:
                    import json
                    tls.sendall(json.dumps(dict(type="hello",version=4,access=password,datagrams=True)).encode()+b"\n")
                    with tls.makefile("rb") as stream:
                        msg=json.loads(stream.readline())
                    self.assertEqual(msg["type"],"welcome" if password==secret else "error")
                    self.assertFalse(msg.get("udp"))


