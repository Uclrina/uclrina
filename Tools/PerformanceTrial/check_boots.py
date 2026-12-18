"""Validate stereo output and contact events from the BootTrial standalone player."""
import argparse
import csv
import re
import wave
from pathlib import Path
import numpy as np

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('log',type=Path)
parser.add_argument('--clips',type=Path,help='Export the nine listening exercises to a new directory')
args=parser.parse_args()
base=args.log.resolve()
log=base.read_text(encoding="utf-8")
if not __debug__:raise RuntimeError('Run without -O')
assert 'BOOTS DONE' in log and 'Exception:' not in log and 'rate=48000 mode=Stereo' in log
raw=np.fromfile(base.with_suffix('.pcm'),dtype='<f4').reshape(-1,2)
with base.with_suffix('.csv').open(encoding='utf-8-sig') as f:
    events=list(csv.reader(f))
rows=re.findall(r'^BOOTS (\d+) n=(\d+) samples=(\d+)',log,re.M)
assert [int(i) for i,_,_ in rows]==list(range(10))
assert np.isfinite(raw).all() and len(raw)==int(rows[-1][2]) and np.max(abs(raw))<.99
last=0
for i,count,end in rows:
    hits=[line for line in events if line[0]==i]
    assert len(hits)==int(count)
    audio=raw[last:int(end)]
    last=int(end)
    rms=np.sqrt((audio*audio).mean(axis=0))
    print(i,count,'RMS L R',*np.round(rms,7))
    assert abs(len(audio)-144000)<1100
    if i=='6':assert rms[0]>rms[1]*2
    if i=='7':assert rms[1]>rms[0]*2
    if i=='8':assert max(rms)<1e-5 and not hits
    else:assert max(rms)>.00001 and len(hits)>=2
    if i=='9':assert max(float(v[3]) for v in hits)<.06
    expected=['Tile','Boards','Water','Felt','Concrete','Concrete','Tile','Tile',None,'Tile'][int(i)]
    assert all(re.fullmatch(f'Boot{expected}[012]',e[2]) for e in hits)
    if int(i)<6:
        assert len({v[2] for v in hits})>=2
        assert {int(v[6]) for v in hits}=={-1,1}
        for e in hits:
            start=int(e[1])*1600
            assert np.max(abs(audio[max(0,start-1600):start+3200]))>.0001
def wav(path,frames):
    with wave.open(str(path),'wb') as f:
        f.setparams((2,2,48000,len(frames),'NONE','NONE'))
        f.writeframes(np.rint(frames*32767).astype('<i2').tobytes())

wav(base.with_suffix('.wav'),raw)
if args.clips:
    args.clips.mkdir(parents=True)
    gain=.83/np.max(abs(raw))
    start=0
    for i,_,end in rows:
        if i!='8':
            # Leave the silent CCTV control out and ease the return of the full mix.
            wav(args.clips/f'Boot{i}.wav',raw[start:int(end)]*(gain if i!='9' else gain*.60))
        start=int(end)
print('PASS 10 scenes',len(events),'contacts')
