"""Two hand-drawn strokes for the desk's shared warning."""
from pathlib import Path
from uuid import uuid5, NAMESPACE_URL
import wave
import numpy as np

path = Path(__file__).resolve().parents[2]/'ShiftInspection/Assets/Resources/NightAudio/FoleyChalk.wav'
rng = np.random.default_rng(317493)
rate = 24000
t = np.arange(12000)/rate
freq = np.fft.rfftfreq(t.size, 1/rate)
def chalk(center, spread):
    spectrum = np.fft.rfft(rng.normal(size=t.size))
    x = np.fft.irfft(spectrum*np.exp(-.5*((freq-center)/spread)**2))
    return x/x.std()

x = np.zeros_like(t)
for start, duration, tone in ((.015,.154,1430), (.215,.225,935)):
    u = np.clip((t-start)/duration,0,1)
    grit = chalk(tone,315)+.32*chalk(3100,860)
    drag = np.sin(np.pi*u)**.74*(1+.16*chalk(52,23))
    x += grit*drag+.63*chalk(455,88)*(1-np.exp(-u*85))*np.exp(-u*13)
x *= .8/np.max(np.abs(x))
with wave.open(str(path),'wb') as f:
    f.setparams((1,2,rate,len(t),'NONE','NONE'))
    f.writeframes(np.rint(x*32767).astype('<i2').tobytes())
meta = path.with_suffix('.wav.meta')
if not meta.exists():
    src = path.with_name('FoleyHeart.wav.meta').read_text(encoding='utf-8-sig')
    meta.write_text(src.replace(src.split('guid: ')[1][:32],uuid5(NAMESPACE_URL,'lastshift/sound/'+path.stem).hex),encoding='utf8')
