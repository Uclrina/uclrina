"""Inspect Unity's unmodified PNG readbacks for BeamTrial. Requires NumPy and Pillow."""
import sys
import re
import numpy as np
from PIL import Image
from pathlib import Path
root=Path(sys.argv[1])
log=(root/'run.log').read_text(encoding='utf8')
assert 'BEAM COMPLETE maps=0 renders=17' in log
assert 'PARTNER field=1 monitor=1' in log
assert not re.search('Exception:|Shader error|unsupported|Using local unshadowed|RenderTexture.Create failed',log)
def load(name):
    img=np.asarray(Image.open(root/'Frames'/(name+'.png')).convert('RGB'),dtype=float)
    assert img.shape in ((720,1280,3),(540,960,3))
    return img
def luma(name):
    return load(name)@np.array([.26,.62,.12])
def probe(name,x,y):
    return np.mean(luma(name)[y-8:y+9,x-8:x+9])
def report(kind):
    a,b=load('partner'+kind),load('solo'+kind)
    delta=np.max(abs(a-b),axis=2)
    print(kind,'pixels changed > 8',np.count_nonzero(delta>8),'peak',delta.max())
    assert np.count_nonzero(delta>8)>300
for kind in ('Field','Monitor'):report(kind)
for x,y,shadow in [(491,308,'blocked'),(615,308,'moved')]:
    dark=probe('unlit',x,y)
    bright=probe('clear',x,y)
    value=probe(shadow,x,y)
    print(shadow,'unlit / lit / shadow',*[round(v,2) for v in (dark,bright,value)])
    assert bright-dark>30 and abs(value-dark)<4 and abs(probe('hidden',x,y)-bright)<1
assert abs(probe('blocked',491,434)-probe('clear',491,434))<2
# The repositioned post projects over the centre of its old shadow. Test the exposed right strip.
assert abs(probe('blocked',522,308)-probe('unlit',522,308))<3
assert abs(probe('moved',522,308)-probe('clear',522,308))<2
# Receiver spans x=0..1110. The procedural sky at right scrolls between frames.
assert np.array_equal(load('clear')[:,:1111],load('hidden')[:,:1111])
for f in range(1,8):
    normal,off,boost=(load(str(f)+kind) for kind in ('field','dark','boost'))
    crop=np.s_[235:490,565:715,:]
    diff=np.abs(normal-off)[crop]
    strong=np.abs(boost-normal)[crop]
    print(f,'centre mean channel change',np.round([diff.mean(),strong.mean()],2))
    if f!=6:assert diff.mean()>1 and strong.mean()>1
    else:assert np.array_equal(normal,off) and np.array_equal(normal,boost)
    assert load(str(f)+'feed').std()>8
print('PASS')



