"""Compare the two Unity players by server tick and optionally export the field manual."""
from pathlib import Path
import argparse, wave, shutil
parser=argparse.ArgumentParser()
parser.add_argument("source",type=Path)
parser.add_argument("--export",type=Path)
args=parser.parse_args()
def read(role):
    text=(args.source/(role+".log")).read_text("utf-8")
    assert "QA WATCH PASS" in text and "Exception:" not in text
    rows={}
    for line in text.splitlines():
        if not line.startswith("SIGNAL "):continue
        _,floor,run,tick,offset,stage,chime,lamp,san,danger,mask,shadow=line.split()
        rows[int(floor),int(run),int(offset)]=(int(tick),int(stage),int(chime),lamp=="True",int(san),danger=="True",int(mask))
    return rows
a,b=read("desk"),read("field")
shared=0
files=[]
for number,(floor,cycle) in enumerate([(6,0),(6,1),(3,0),(0,0)]):
    onset=b[floor,cycle,0][0]
    duration=8 if floor==6 else 7
    for delta in range(-6,duration+1):
        x=a[floor,cycle,delta]
        y=b[floor,cycle,delta]
        expected=(-delta+1)//2 if delta<0 else 4 if delta<duration else 0
        assert x[:2]==y[:2]==(onset+delta,expected),(floor,delta,x,y)
        assert x[2]==0 and y[2]==onset
        # Lamp packets can arrive within a tick. Compare danger on the timed strike.
        if delta>=0:
            assert x[3:]==y[3:],(x,y)
            assert y[3]==(cycle==0) and y[5]==(cycle==0 and delta<duration)
        assert x[6]==y[6]==1<<floor
        shared+=1
    start=b[floor,cycle,-1][4]
    end=b[floor,cycle,duration-1][4]
    assert (start>end)==(cycle==0)
    print(f"{floor+1}F tick {onset} lamp={cycle==0} SAN {start}->{end} active {duration} ticks")
    for j,offset in enumerate([-4,-1,5]):
        for role in ["desk","field"]:
            shot=args.source/f"{role}-0-F{floor+1}-{onset+offset}-ui.jpg"
            assert shot.stat().st_size>15000
            files.append((shot,f"watch{number}-{j}-{role}.jpg"))
raw=(args.source/"chime.pcm").read_bytes()
assert len(raw)==13440 and any(raw)
if args.export:
    for src,dst in files:shutil.copyfile(src,args.export/dst)
    with wave.open(str(args.export/"Chime.wav"),"wb") as out:
        out.setparams((1,2,24000,0,"NONE",""))
        out.writeframes(raw)
print(f"PASS {shared} matched ticks, {len(files)//2} paired views")
