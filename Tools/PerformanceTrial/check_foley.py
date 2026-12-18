"""Inspect the Unity offline renderer output. Python 3 + NumPy."""
from pathlib import Path
import sys,wave
import numpy as np
stem=Path(sys.argv[1])
log=stem.with_suffix('.log').read_text(encoding='utf8')
assert 'FOLEY START 48000 Stereo' in log and 'FOLEY PASS' in log
data=np.fromfile(stem.with_suffix('.pcm'),np.float32).reshape(-1,2)
assert np.isfinite(data).all() and abs(data).max()<.99
segments=[]
for i,start,end in np.loadtxt(stem.with_suffix('.csv'),delimiter=',',dtype=int):
    x=data[start:end]
    assert len(x)>44000 and i==len(segments)
    peak=np.max(np.abs(x))
    energy=np.sqrt(np.mean(x*x,axis=0))
    pitch=np.argmax(abs(np.fft.rfft(x.mean(axis=1))))*48000/len(x)
    print(i,round(float(peak),5),energy.round(5),round(float(pitch),1))
    if i<7:
        assert peak>.05 and abs(pitch-[247,387,386,690,213,138,426][i])<14
    if i==0:assert energy[0]>1.2*energy[1]
    if i in (2,3):assert energy[1]>1.2*energy[0]
    if i==7:assert peak<.0001
    segments.append(x)
assert len(segments)==10
ratio=abs(segments[8]).max()/abs(segments[2]).max()
assert .16<ratio<.2
print('Reduced gain',ratio,'PASS')
def save(name,x):
    with wave.open(str(stem.parent/name),'wb') as f:
        f.setparams((2,2,48000,0,'NONE','not compressed'))
        f.writeframes(np.round(x*32767).astype('<i2').tobytes())
save('Equipment.wav',np.concatenate(segments[:7]))
for name,part in [('Hold.wav',2),('Advance.wav',3)]:
    save(name,segments[part])
