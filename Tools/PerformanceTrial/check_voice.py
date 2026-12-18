"""Check digital mixer output through two loopback sessions. No hardware capture."""
from pathlib import Path
import re
import sys
import numpy as np

if not __debug__:
    raise RuntimeError("Run without -O")
path=Path(sys.argv[1])
log=path.read_text(encoding="utf-8")
assert "VOICE PASS" in log and "Exception:" not in log
rate=int(re.search(r"STREAM rate=(\d+) channels=Stereo",log)[1])
data=np.fromfile(path.with_suffix(".pcm"),dtype="<f4").reshape(-1,2)
assert len(data)==int(re.search(r"VOICE MIX samples=(\d+)",log)[1])
assert np.isfinite(data).all() and 5.6<len(data)/rate<5.95
assert abs(data).max()<.7
for start,end,expected in [(0,.54,0),(.84,1.64,220),(2.05,2.85,330),(3.1,3.5,440),
                           (3.79,3.90,0),(4.05,4.17,440),(4.48,5.70,0)]:
    y=data[round(start*rate):round(end*rate)]
    rms=np.sqrt((y*y).mean(axis=0))
    peak=np.abs(np.fft.rfft(y.mean(axis=1)*np.hanning(len(y)),rate)).argmax()
    print(f"t={start:.2f}..{end:.2f} s rms={rms} frequency={peak} Hz")
    if expected:
        assert abs(int(peak)-expected)<=3 and np.all(rms>.03), expected
    else:
        assert abs(y).max()<.0001
# A 950 Hz signal occupies the pre-roll, release gap and re-key boundary.
# Check every 40 ms for an accidental packet of that signal.
n=round(rate*.04)
guard=np.exp(-2j*np.pi*950*np.arange(n)/rate)
leak=max(abs(guard @ data[i:i+n,0])*2/n for i in range(0,len(data)-n,n//2))
print("950 Hz guard peak",round(float(leak),6))
assert leak<.018
print("PASS channel delivery, release, re-key and unsubscribe")
