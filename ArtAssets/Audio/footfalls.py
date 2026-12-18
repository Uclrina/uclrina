"""Render short original boot foley for five walking surfaces. Python 3 + NumPy."""
from pathlib import Path
from uuid import NAMESPACE_URL,uuid5
import numpy as np
import wave

out=Path(__file__).resolve().parents[2]/'ShiftInspection/Assets/Resources/NightAudio'
rate=24000
t=np.arange(round(.32*rate))/rate
freq=np.fft.rfftfreq(len(t),1/rate)
rng=np.random.default_rng(317493)

def envelope(start,attack,decay):
    u=np.maximum(0,t-start)
    return (1-np.exp(-u/attack))*np.exp(-u/decay)

def grain(hz,width):
    fft=np.fft.rfft(rng.standard_normal(len(t)))
    fft*=np.exp(-.5*((freq-hz)/width)**2)*np.minimum(1,freq/95)
    noise=np.fft.irfft(fft)
    return noise/noise.std()

def mode(start,hz,decay,bend=0):
    u=np.maximum(t-start,0)
    return envelope(start,.0016,decay)*np.sin(2*np.pi*hz*(u+bend*.009*(1-np.exp(-u/.009))))

def print_step(kind,key):
    pitch=rng.uniform(.93,1.07)
    slap=rng.uniform(.029,.054)
    # Leather heel, then a softer roll onto the front of the sole.
    x=.31*mode(0,91*pitch,.026,.71)+.17*mode(slap,74*pitch,.036,.57)
    x+=.39*grain(194,85)*envelope(.001,.003,.041)
    x+=.21*grain(362,145)*envelope(slap,.004,.031)
    x+=.12*grain(815,429)*envelope(slap,.002,.021)
    # Independent lining rustle and irregular tread scuffs, with a short diffuse tail.
    cloth=grain(918,587)*(.62+.36*grain(30,14))
    x+=.061*cloth*envelope(.014,.035,.102)
    grit=grain(2150,855)*(.68+.30*grain(152,47))
    x+=.074*grit*envelope(slap+.016,.009,.042)
    for _ in range(6):
        x+=rng.uniform(.03,.08)*grain(1670,1203)*envelope(slap+rng.uniform(.012,.098),.0006,.006)
    if kind=='Tile':
        x+=.22*grain(2200,1490)*envelope(0,.0004,.009)
        for k,hz in enumerate([507,832,1849]):
            x+=.074*mode(.002,hz,.036/(1+k))
    if kind=='Boards':
        for k,hz in enumerate([156,283,474]):
            x+=.213*mode(.004,hz*pitch,.072/(1+k))
        x+=.105*grain(613,52)*envelope(.029,.027,.066)
        x+=.054*grain(880,28)*envelope(.058,.008,.048)
    if kind=='Water':
        x+=.21*grain(1292,820)*envelope(.015,.013,.049)
        x+=.13*grain(2900,1320)*envelope(slap,.009,.052)
        for j in range(18):
            x+=.096*mode(rng.uniform(.017,.189),rng.uniform(630,3820),rng.uniform(.004,.017),-.54)
    if kind=='Felt':
        x*=.63
        x+=.23*grain(352,221)*envelope(.01,.011,.048)
        x+=.041*grain(1560,938)*envelope(.039,.012,.033)
    if kind=='Concrete':
        x+=.19*grain(640,460)*envelope(.002,.002,.025)
        for j in range(14):
            x+=.09*grain(1720,950)*envelope(rng.uniform(.01,.085),.001,.005)
    for delay,gain in [(.021,.14),(.042,.08),(.071,.059),(.102,.026)]:
        n=int(delay*rate)
        x[n:]+=x[:-n]*gain
    room=rng.normal(size=len(t))*np.exp(-t/.062)*(t>.012)
    room*=.26/np.sqrt(np.sum(room*room))
    x+=np.fft.irfft(np.fft.rfft(x,len(x)*2)*np.fft.rfft(room,len(x)*2))[:len(t)]
    x-=x.mean()
    x=np.tanh(.132*x/np.sqrt(np.mean(x*x)))
    x*=np.minimum(1,.81/np.abs(x).max())*np.clip((.32-t)/.042,0,1)*np.minimum(1,t*3300)
    if kind=='Felt':x*=.69
    dst=out/f'Boot{kind}{key}.wav'
    with wave.open(str(dst),'wb') as f:
        f.setparams((1,2,rate,len(t),'NONE','NONE'))
        f.writeframes(np.rint(x*32767).astype('<i2').tobytes())
    meta=dst.with_suffix('.wav.meta')
    if not meta.exists():
        template=(out/'Encounter1.wav.meta').read_text(encoding='utf-8-sig')
        meta.write_text(template.replace(template.split('guid: ')[1][:32],uuid5(NAMESPACE_URL,'lastshift/sound/'+dst.stem).hex),encoding='utf8')
    print(dst.stem,'rms %.4f peak %.4f'%(np.sqrt(np.mean(x*x)),np.max(np.abs(x))))

for floor in ('Tile','Boards','Water','Felt','Concrete'):
    for variation in range(3):print_step(floor,variation)
