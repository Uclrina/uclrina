"""Original radio squelch transients. Regenerate with Python 3 and NumPy."""
from pathlib import Path
import uuid
import wave
import numpy as np

root = Path(__file__).resolve().parents[2] / 'ShiftInspection/Assets/Resources/NightAudio'
rate = 24000
rng = np.random.default_rng(317493)


def carrier(back):
    t = np.arange(round(rate * (.258 if back else .418))) / rate
    f = np.fft.rfftfreq(len(t), 1 / rate)
    noise = np.fft.rfft(rng.normal(size=t.size))
    # Ceramic speaker resonances. No pitched alarm or encoded player speech.
    window = 1 / (1 + (f / 2950)**10) - 1 / (1 + (f / 690)**8)
    hiss = np.fft.irfft(noise * window * (1 + np.exp(-((f-1240)/260)**2)))

    def contact(at, decay):
        u = np.maximum(0, t-at)
        return (1-np.exp(-2100*u)) * np.exp(-u/decay)

    if back:
        gate = .8*contact(.003,.032) + .22*contact(.049,.012)
        relay = contact(.072,.018) + .38*contact(.087,.012)
    else:
        gate = .65*contact(.019,.106) + .32*contact(.117,.051) + .24*contact(.245,.034)
        relay = contact(.002,.014) + .34*contact(.094,.009)
    body = np.sin(2*np.pi*t*468) + .52*np.sin(2*np.pi*t*941)
    x = hiss*gate + .55*relay*body
    x[-240:] *= np.linspace(1,0,240)
    path = root / ('FoleyCarrierBack.wav' if back else 'FoleyCarrierLost.wav')
    with wave.open(str(path), 'wb') as wav:
        wav.setparams((1,2,rate,0,'NONE','NONE'))
        wav.writeframes((x*(26214/np.max(abs(x)))).astype('<i2').tobytes())
    meta = path.with_suffix('.wav.meta')
    if not meta.exists():
        template = (root/'FoleySpring.wav.meta').read_text('utf8').splitlines()
        template[1] = 'guid: ' + uuid.uuid5(uuid.NAMESPACE_URL, 'lastshift/audio/'+path.name).hex
        meta.write_text('\n'.join(template)+'\n',encoding='utf8')


if __name__ == '__main__':
    carrier(False)
    carrier(True)
