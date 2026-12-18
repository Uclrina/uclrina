"""Original brief encounter sounds. Python + numpy, deterministic PCM, no samples."""
from pathlib import Path
import wave
from uuid import uuid5,NAMESPACE_URL
import numpy as np

out=Path(__file__).resolve().parents[2]/'ShiftInspection/Assets/Resources/NightAudio'
rate=24000
N=rate*3
rng=np.random.default_rng(901734)
t=np.arange(N)/rate
phase=2*np.pi

def air(center,width):
    spec=np.fft.rfft(rng.normal(size=N))
    spec*=np.exp(-.5*((np.fft.rfftfreq(N,1/rate)-center)/width)**2)
    x=np.fft.irfft(spec)
    return x/x.std()

def env(at,attack,decay):
    u=np.maximum(t-at,0)
    return (1-np.exp(-u/attack))*np.exp(-u/decay)

def sweep(frequency):
    return np.sin(phase*np.cumsum(frequency)/rate)

def knock(at,pitch,tail):
    u=np.maximum(t-at,0)
    body=np.sin(phase*(pitch*u+2.4*(1-np.exp(-63*u))))
    ring=.41*np.sin(phase*pitch*u*2.62)+.24*np.sin(phase*pitch*u*4.73)
    return (body+ring)*env(at,.002,tail)+.57*air(1750,1120)*env(at,.0006,.014)

def partials(at,hz,decay,ratios):
    return sum((k+1)**(-.86)*env(at,.003,decay/(1+k*.41))*np.sin(phase*hz*m*(t-at))
               for k,m in enumerate(ratios))

def render(floor,x):
    # Early reflections at the floor surfaces followed by a diffused tail.
    impulse=np.zeros(N)
    for at,level in ((.031,.25),(.052,.19),(.087,.13),(.135,.093)):
        impulse[int(rate*at)]=level
    impulse+=rng.normal(size=N)*env(.061,.045,.28)*.009
    reflected=np.fft.irfft(np.fft.rfft(x,2*N)*np.fft.rfft(impulse,2*N))[:N]
    mix=x+reflected
    mix-=np.mean(mix)
    mix*=np.clip((3-t)*5,0,1)*np.clip(t*520,0,1)
    mix=np.tanh(mix*(.134/max(1e-6,np.sqrt(np.mean(mix**2)))))
    mix*=min(1,.86/max(abs(mix)))
    path=out/f'Encounter{floor}.wav'
    with wave.open(str(path),'wb') as wav:
        wav.setparams((1,2,rate,N,'NONE','NONE'))
        wav.writeframes((mix*32767).astype('<i2').tobytes())
    meta=path.with_suffix('.wav.meta')
    if not meta.exists():
        src=(out/'Monitor.wav.meta').read_text(encoding='utf-8-sig')
        guid=uuid5(NAMESPACE_URL,'lastshift/sound/'+path.stem).hex
        src=src.replace(src.split('guid: ')[1][:32],guid)
        meta.write_text(src,encoding='utf8')
    print(floor,round(max(abs(mix)),3),round(float(np.mean(mix**2)**.5),4))

# The clerk's soles and a dry paper flutter.
render(1,knock(.09,61,.16)+.84*knock(.28,49,.28)+.12*air(2380,1470)*
    (1+.73*np.sin(phase*17*t))*env(.02,.045,.37)+.35*partials(.29,216,.55,[1,2.6,4.07]))
# Focus motor straining against the stop, followed by a closing relay.
motor=sweep(214+305*np.exp(-((t-.26)/.2)**2)+5*np.sin(phase*t*26))
render(2,.51*motor*env(.05,.07,.35)+.19*air(1340,337)*env(.01,.043,.42)+
    knock(.48,340,.028)+.79*knock(.548,132,.039)+.2*partials(.56,573,.37,[1,1.012,3.4]))
# A breath passing through the lattice, and two pendants answering.
breath=air(729,185)*.23+air(2400,610)*.1
render(3,breath*(.8+.23*np.sin(phase*5*t))*env(.03,.26,.44)+
    .32*partials(.32,1091,.5,[1,1.87,2.61,4.4])+.19*partials(.71,823,.69,[1,2.4,3.5]))
# Several skids across the wet grate and a resonant pipe.
render(4,sum((.54+i*.072)*knock(x,186+i*16,.05) for i,x in enumerate([.036,.14,.202,.34,.43,.55]))+
    .67*knock(.594,52,.21)+.22*air(380,202)*env(.24,.16,.55)+.28*partials(.61,131,.51,[1,1.5,3.1]))
# A decelerating, off-key music box.
render(5,sum(.7**i*partials(at,hz,.66,[1,2.01,3.98,5.76]) for i,(at,hz) in
    enumerate([(.024,658),(.264,492),(.65,587),(1.12,315)]))+
    .37*knock(.03,92,.088)+.42*air(187,45)*env(.56,.24,.53))
# Three irregular impacts in the frame and a shifting timber.
render(6,knock(.044,119,.088)+.68*knock(.21,113,.104)+1.26*knock(.74,96,.24)+
    .19*sweep(219+38*np.sin(phase*t*.8)+air(34,17)*5)*env(.52,.22,.39))
# Bowed bronze bends down a fraction under the impact. Soft silk before it.
render(7,.17*air(1800,980)*env(.006,.084,.163)+
    sum(.74**k*sweep(hz*(1+.017*np.exp(-np.maximum(t-.17,0)*11)+.001*np.sin(phase*t*4.15)))*
        env(.17,.013,.93/(1+.19*k)) for k,hz in enumerate([176,178.5,311,531,814,1160]))+
    .49*knock(.158,60,.15))
