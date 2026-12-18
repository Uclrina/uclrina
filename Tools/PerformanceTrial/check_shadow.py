"""Check the stereo Unity render from ShadowTrial. Requires Python 3 and NumPy."""
import argparse
from pathlib import Path
import re
import shutil
import wave
import numpy as np

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('root',type=Path)
parser.add_argument('--log',default='run.log')
parser.add_argument('--export',type=Path,help='Update the local FieldGuide examples')
args=parser.parse_args()
log=(args.root/args.log).read_text('utf8')
source=args.root/'Frames'

def check(value,message):
    if not value:
        raise ValueError(message)

check('ACOUSTICS PASS' in log and 'Exception:' not in log,'incomplete test')
check('VISIBILITY monitor=False diff=0' in log,'field saw the shadow')
check(int(re.search(r'VISIBILITY monitor=True diff=(\d+)',log)[1])>500,'empty monitor')
rate=int(re.search(r'AUDIO rate=(\d+) mode=Stereo',log)[1])
tracks={}

def power(data):
    return np.sqrt((data**2).mean(axis=0))

for name in ('wall','safe','front','behind','cornerL','cornerR','stairs','origin','turn','hall'):
    x=tracks[name]=np.fromfile(source/(name+'.pcm'),'<f4').reshape(-1,2)
    peak=float(abs(x).max())
    check(2.1*rate<len(x)<2.3*rate and peak<1,name+' length or clipping')
    if name in ('wall','safe'):
        check(peak<1e-5,name+' false positive')
    else:
        check(peak>.05,name+' silent')
    left,right=power(x)
    if name in ('cornerR','origin','stairs'):
        check(right>2.4*left,name+' should come from right')
    if name=='hall':
        # In the full mix the centred room loop returns after the warning.
        # Test its symmetry separately from the audible attack at 0.3 s.
        a,b=power(x[int(rate*.35):int(rate*.75)])
        tail=power(x[int(rate*1.5):int(rate*2.1)])
        check(b>2.4*a and b>2*max(tail),'stair cue masked by ambience')
        check(min(tail)>.001 and min(tail)>.95*max(tail),'ambient bed missing or panned')
        print('hall attack L/R %.5f %.5f tail %.5f %.5f'%(a,b,*tail))
    if name=='cornerL':
        check(left>2.4*right,'wrong left bearing')
    print(name,'peak %.5f stereo RMS %.5f %.5f'%(peak,left,right))

def high(name):
    data=tracks[name].mean(axis=1)
    return np.linalg.norm(np.fft.rfft(data)[np.fft.rfftfreq(len(data),1/rate)>3500])

check(high('behind')<high('front')*.65,'rear filtering missing')
check(high('front')>0,'empty upper spectrum')
turn=tracks['turn']
l1,r1=power(turn[int(.35*rate):int(.43*rate)])
l2,r2=power(turn[int(.76*rate):int(.93*rate)])
check(r1>2*l1 and l2>2*r2,'direction did not follow turn')
print('turn right/left %.2f -> %.2f'%(r1/l1,r2/l2))
print('PASS',rate,'Hz stereo')

if args.export:
    # Preserve channel balance and relative loudness. Never normalize ears separately.
    for key,label in [('cornerL','Left'),('cornerR','Right'),('turn','Turn'),('stairs','Stairs'),('hall','Hall')]:
        with wave.open(str(args.export/('Shadow'+label+'.wav')),'wb') as out:
            out.setparams((2,2,rate,0,'NONE','NONE'))
            out.writeframes((tracks[key]*32767).astype('<i2').tobytes())
    for name in ('desk','field'):
        shutil.copyfile(source/(name+'.jpg'),args.export/('Shadow'+name.title()+'.jpg'))
