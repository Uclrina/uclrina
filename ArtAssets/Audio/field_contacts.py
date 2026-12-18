"""Original small mechanical and radio sounds for the silent signal loop.
Run with Python 3 and NumPy. No microphone capture or third-party samples.
"""
from pathlib import Path
from uuid import uuid5, NAMESPACE_URL
import wave
import numpy as np

out=Path(__file__).resolve().parents[2]/'ShiftInspection/Assets/Resources/NightAudio'
rate=24000
t=np.arange(int(.56*rate))/rate
freq=np.fft.rfftfreq(len(t),1/rate)
rng=np.random.default_rng(317493)
def air(centre,width):
    band=np.exp(-.5*((freq-centre)/width)**2)*np.minimum(1,freq/160)
    a=np.fft.irfft(np.fft.rfft(rng.standard_normal(t.size))*band)
    return a/a.std()
def env(at,tail,rise=.001):
    u=np.maximum(t-at,0)
    return (1-np.exp(-u/rise))*np.exp(-u/tail)
def strike(at,pitch,tail):
    x=.16*air(1450,900)*env(at,.009)
    for ratio,weight in [(1,.73),(1.82,.30),(3.46,.21),(5.3,.11)]:
        x+=weight*env(at,tail/ratio)*np.sin(2*np.pi*pitch*ratio*(t-at))
    return x
def write(name,x):
    x=x+.12*np.roll(x,393)+.07*np.roll(x,754)
    x*=np.minimum(1,t/.003)*np.minimum(1,(t[-1]-t)/.015)
    x=np.tanh(x*1.32)
    data=np.round(x*26400/np.max(abs(x))).astype('<i2')
    dest=out/('Foley'+name+'.wav')
    with wave.open(str(dest),'wb') as file:
        file.setparams((1,2,rate,0,'NONE','not compressed'))
        file.writeframes(data.tobytes())
    meta=Path(str(dest)+'.meta')
    if not meta.exists():
        lines=(out/'BootTile0.wav.meta').read_text(encoding='utf-8-sig').splitlines()
        lines[1]='guid: '+uuid5(NAMESPACE_URL,'shift/foley/'+name).hex
        meta.write_text('\n'.join(lines)+'\n',encoding='utf8')
# Rubber boot over the torch switch. The contacts make a second, sharper strike.
write('Snap',.13*air(700,360)*env(.004,.032,.009)+strike(.032,247,.036)+.72*strike(.068,879,.021))
write('Desk',strike(.012,387,.071)+.48*strike(.053,690,.039)+.29*strike(.069,196,.088))
# A single rough low buzz and two short higher pulses from the same tiny speaker.
for name,bursts in [('Wait',[(.054,.225,386)]),('Go',[(.054,.084,565),(.19,.098,690)])]:
    x=.43*strike(.007,513,.022)+.064*air(1700,590)*env(.018,.19)
    for at,length,hz in bursts:
        window=.5*(np.tanh((t-at)*190)-np.tanh((t-at-length)*125))
        phase=2*np.pi*hz*(t-at)+.49*np.sin(2*np.pi*19*t)
        x+=window*(.25*np.sin(phase)+.11*np.sin(2*phase)+.035*air(940,324))
    write(name,x+.064*air(2100,880)*env(.31,.043)+.29*strike(.359,699,.018))
for name,hz,tail in [('Throw',213,.071),('Valve',138,.12),('Latch',426,.045)]:
    x=.135*air(460,260)*env(.011,.036,.01)+strike(.036,hz,tail)+.48*strike(.097,1.67*hz,tail*.6)
    if name=='Valve':x+=.084*air(1230,760)*env(.08,.09,.024)
    if name=='Latch':x+=.44*strike(.125,787,.063)
    write(name,x)
# Damped time-clock stamp. The last return lets the two brass modes ring.
stamp=strike(.012,142,.053)+.53*strike(.084,268,.038)+.14*air(2800,850)*env(.037,.047)
write('Stamp',stamp+.22*strike(.113,789,.068))
bell=sum(a*env(.105,d,.002)*np.sin(2*np.pi*f*(t-.105))
         for f,a,d in [(824,.53,.32),(828,.21,.28),(1523,.24,.21),(2207,.085,.09)])
write('Bell',stamp*.68+bell)
write('Recall',.61*strike(.014,203,.063)+.12*air(1330,550)*env(.064,.076)
      +.51*strike(.117,604,.131)+.54*strike(.308,401,.164))
# Three falling, band-limited buzzer bursts. Short gaps keep it distinct
# from the two rising chirps for proceed and the longer end-of-shift bell.
x=.28*strike(.006,507,.025)+.036*air(1250,540)*env(.018,.31)
for at,hz in [(.042,746),(.174,583),(.306,452)]:
    u=t-at
    gate=.5*(np.tanh(366*u)-np.tanh(180*(u-.083)))
    phase=2*np.pi*hz*(u-.56*u*u)
    x+=gate*(.48*np.sin(phase)+.18*np.sin(phase*2)+.05*air(990,415))
write('Retreat',x+.29*strike(.431,342,.047))
# The player's own pulse. A cloth-muted double impact, with a weak
# second harmonic so small loudspeakers still carry the rhythm.
x=np.zeros_like(t)
for at,hz,amp,decay in [(.006,74,1,.055),(.142,92,.58,.042)]:
    u=t-at
    phase=2*np.pi*hz*(u-.91*u*u)
    x+=amp*env(at,decay,.008)*(np.sin(phase)+.32*np.sin(2*phase)+.17*air(175,82))
write('Heart',x)
# Captive ratchet, three advancing teeth, then a very different spring return.
# The success chord is still the shared crew signal.
for j in range(3):
    x=.41*strike(.004,346+48*j,.046)+.18*strike(.028,890+81*j,.064)
    x+=.026*air(720,415)*env(.008,.072)
    write('Tooth'+str(j),x)
x=.071*air(660,310)*env(.01,.11)
for at,pitch in zip((.005,.046,.075,.1,.125,.168),(760,648,530,450,362,213)):
    x+=.22*strike(at,pitch,.024 if at<.16 else .1)
write('Spring',x)
