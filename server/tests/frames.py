"""Independent v4 parser for diagnostics, fragmentation tests and traffic counts."""
import base64
import json
import struct

class Frames:
    def __init__(self):
        self.serial = None
        self.base = b""
        self.buffer = bytearray()
        self.full = self.patch = self.voice = self.total = 0

    def feed(self, data):
        self.total += len(data)
        self.buffer.extend(data)
        while self.buffer:
            if self.buffer[0] != 254:
                end = self.buffer.find(b"\n")
                if end < 0:
                    return
                msg = json.loads(self.buffer[:end])
                del self.buffer[:end+1]
                yield msg
                continue
            if len(self.buffer) < 3:
                return
            size = 3 + int.from_bytes(self.buffer[1:3],"little")
            assert 4 <= size <= 32768
            if len(self.buffer) < size:
                return
            b = bytes(self.buffer[:size])
            del self.buffer[:size]
            if b[3] == 3:
                self.voice += 1
                yield dict(type="voice", badge=b[4], audio=base64.b64encode(b[7:]).decode())
                continue
            seq = int.from_bytes(b[4:6],"little")
            if b[3] == 1:
                self.full += 1
                self.base = b[6:]
            else:
                assert b[3] == 2 and seq == (self.serial + 1) % 65536
                self.patch += 1
                at, src, dst = 6, 0, bytearray()
                while at < size:
                    take, skip, add = struct.unpack_from("<HBB", b, at)
                    at += 4
                    dst.extend(self.base[src:src+take])
                    dst.extend(b[at:at+add])
                    src += take + skip
                    at += add
                assert at == size and src == len(self.base)
                self.base = bytes(dst)
            self.serial = seq
            yield json.loads(self.base)

    def messages(self, stream):
        while data := stream.read1(8192):
            yield from self.feed(data)

