"""《回水》. Python 3 + numpy. Generate periodic mono PCM stems, no samples."""
from pathlib import Path
import wave
import numpy as np

out = Path(__file__).resolve().parents[2]/'ShiftInspection/Assets/Resources/NightAudio'
out.mkdir(exist_ok=True)
rate, seconds = 24000, 24
n = rate*seconds
rng = np.random.default_rng(317493)
t = np.arange(n)/rate
tau = 2*np.pi
def tone(hz, phase=0):
    return np.sin(tau*round(hz*seconds)/seconds*t + phase)

def air(center, width):
    freq = np.fft.rfftfreq(n,1/rate)
    spectrum = np.fft.rfft(rng.standard_normal(n))
    spectrum *= np.exp(-.5*((freq-center)/width)**2)*np.minimum(freq/80,1)
    noise = np.fft.irfft(spectrum)
    return noise/noise.std()

def strike(start,hz,attack,decay):
    age = (t-start)%seconds
    env = (1-np.exp(-age/attack))*np.exp(-age/decay)
    env *= np.minimum((seconds-age)*3,1)
    phase = tau*hz*age
    return env*(np.sin(phase)+.31*np.sin(2.013*phase)+.11*np.sin(4.12*phase))

def write(name,signal):
    signal -= signal.mean()
    signal *= .78/np.max(abs(signal))
    pcm = np.rint(signal*32767).astype('<i2')
    print(name, 'peak', abs(pcm).max(), 'wrap', abs(int(pcm[0])-int(pcm[-1])),
          'max step',np.max(abs(np.diff(pcm.astype(int)))))
    with wave.open(str(out/(name+'.wav')),'wb') as f:
        f.setparams((1,2,rate,n,'NONE','NONE'))
        f.writeframes(pcm.tobytes())

# Two breaths across a suspended D pedal. A displaced Eb returns as the last echo.
bed = (.21+.13*tone(1/12))*(tone(73.416,.23*tone(1/6))+.49*tone(110)+.26*tone(147))
for start,hz in [(1.2,293.66),(3.45,440),(5,329.63),(10,220),(13.1,311.13),(14.6,293.66),(19,146.83)]:
    bed += .39*strike(start,hz,.18,2.1)+.09*strike(start+.69,hz*.998,.3,3)
write('Return',bed)
strain = (.4+.17*tone(.5))*(tone(77.78)+.52*tone(146.83,.75*tone(.25))+.3*tone(155.56))
for start in [0,1.5,3,3.75,6,9,10.5,12,13.5,15,15.75,18,21]:
    strain += .64*strike(start,55,.039,.47)
write('Strain',strain+.12*air(286,14))
write('Motor',.46*tone(50)+tone(100,.11*tone(1/3))+.34*tone(201)+.42*air(370,215))
water = air(680,335)*(.32+.16*tone(.25))+.43*air(165,42)
for start,hz in [(2,785),(2.38,684),(8.15,918),(14,576),(19.7,714)]:
    water += 1.5*strike(start,hz,.007,.118)
write('ReturnPipe',water)
write('Gust',(.61+.24*tone(.125)+.17*tone(1/6))*air(195,95)+.14*air(720,360)+.11*air(480,8))
write('Monitor',.44*air(1600,860)+.6*tone(150)+.25*tone(300)+.2*tone(598,.1*tone(.5)))
