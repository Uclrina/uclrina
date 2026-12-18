"""Two dry, original uniform and breath cues. No microphone or speech samples."""
from pathlib import Path
from uuid import uuid5, NAMESPACE_URL
import wave
import numpy as np

out=Path(__file__).resolve().parents[2]/'ShiftInspection/Assets/Resources/NightAudio'
rng=np.random.default_rng(317493)
rate=24000
t=np.arange(rate*2)/rate
freq=np.fft.rfftfreq(t.size,1/rate)

def hiss(hz,width):
    spectrum=np.fft.rfft(rng.normal(size=t.size))
    spectrum*=np.exp(-.5*((freq-hz)/width)**2)*np.minimum(1,freq/135)**2
    x=np.fft.irfft(spectrum)
    return x/x.std()

def puff(start,rise,fall):
    u=np.maximum(0,t-start)
    return (1-np.exp(-u/rise))**2*np.exp(-u/fall)

def write(name,x):
    x*=np.clip((2-t)/.21,0,1)
    x*=.78/np.max(np.abs(x))
    path=out/('Foley'+name+'.wav')
    with wave.open(str(path),'wb') as f:
        f.setparams((1,2,rate,len(t),'NONE','NONE'))
        f.writeframes(np.rint(x*32767).astype('<i2').tobytes())
    meta=path.with_suffix('.wav.meta')
    if not meta.exists():
        src=(out/'FoleyHeart.wav.meta').read_text(encoding='utf-8-sig')
        meta.write_text(src.replace(src.split('guid: ')[1][:32],uuid5(NAMESPACE_URL,'lastshift/sound/'+path.stem).hex),encoding='utf8')
    print(name,'rms',np.sqrt(np.mean(x*x)))

cloth=(hiss(420,220)+.36*hiss(1800,1300))*(.72+.2*hiss(52,27))
air=(hiss(690,193)+.35*hiss(1360,190)+.27*hiss(2530,525))*(.89+.07*hiss(16,8))
# Coat brushing the pack strap, then the weight settling into the soles.
fold=cloth*(.67*puff(.08,.036,.12)+.94*puff(.32,.05,.2))
thud=(hiss(114,48)+.38*hiss(292,102))*puff(.61,.006,.078)
write('Brace',fold+.55*thud+.41*air*puff(.56,.1,.25))
# A broken intake, slow release of air, webbing sliding back over the shoulder.
gasp=air*(1.17*puff(.03,.051,.096)+.72*puff(.195,.039,.14))
release=(.68*hiss(523,127)+.21*hiss(1264,442))*puff(.63,.146,.45)
write('Rise',gasp+release+.58*cloth*puff(.275,.049,.19))
