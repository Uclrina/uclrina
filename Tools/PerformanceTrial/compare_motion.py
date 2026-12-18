from pathlib import Path
import numpy as np
import re,sys
if len(sys.argv)!=3 or not __debug__:
    raise SystemExit('python compare_motion.py <before trial folder> <after trial folder>')
def capture(directory):
    text=(directory/'run.log').read_text('utf-8',errors='replace')
    assert 'MOTION COMPLETE' in text and 'Exception:' not in text
    count,weights=map(int,re.search('PATROL rigs=8 transforms=(\\d+) skins=24 shapes=(\\d+)',text).groups())
    data=np.fromfile(directory/'Frames/poses.bin',dtype='<f4').reshape(11,31,count*8+weights)
    assert np.isfinite(data).all()
    times={}
    for cycle,name,med,tail,alloc in re.findall(r'COST (\d+) (\w+) median=([\d.]+) p95=([\d.]+) alloc=(\d+)',text):
        times.setdefault(name,[]).append([float(med),float(tail),float(alloc)])
    assert len(times)==11 and all(len(t)==3 for t in times.values())
    return data[:,:,:-weights].reshape(11,31,count,8).astype('f8'),data[:,:,-weights:],times
def norm(a):return np.linalg.norm(a,axis=-1)
a,w,x=capture(Path(sys.argv[1]))
b,z,y=capture(Path(sys.argv[2]))
assert np.array_equal(w,z) and np.array_equal(a[:,:,:,7],b[:,:,:,7])
p=norm(a[:,:,:,:3]-b[:,:,:,:3])*1000
u,v=a[:,:,:,3:7],b[:,:,:,3:7]
u/=norm(u)[...,None];v/=norm(v)[...,None]
q=4*np.degrees(np.arcsin(np.minimum(norm(u-v),norm(u+v))/2))
print(a.shape,'max mm',p.max(),'max angle (deg)',q.max(),'active flags and shapes identical')
print('Stage        median ms      P95 ms        max mm      deg       alloc/loop before after')
for i,name in enumerate(x):
    m,t,k=np.median(x[name],axis=0);n,r,l=np.median(y[name],axis=0)
    print(f'{name:<10} {m:6.3f} {n:6.3f}   {t:6.3f} {r:6.3f}   {p[i].max():8.5f} {q[i].max():8.5f}  {k:.0f}  {l:.0f}')
assert p.max()<.02 and q.max()<.01
print('PASS')

