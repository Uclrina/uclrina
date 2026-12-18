"""A folding emergency lantern for a stranded inspector. Blender 4.5."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from meshkit import *

# Enamel base, recessed battery cap and vented Fresnel lens.
loft(0,0,[(.004,.111,.111),(.013,.124,.124),(.038,.124,.124),(.043,.113,.113),
          (.085,.105,.105),(.098,.115,.115),(.111,.104,.104)],'333f41',40)
for z,r,c in [(.018,.123,ink),(.054,.113,'bf7434'),(.096,.113,brass),(.114,.105,ink),(.291,.101,ink),(.311,.098,brass)]:
    hoop(0,0,z,r,r,.006,c)
loft(0,0,[(.111,.095,.095),(.134,.096,.096),(.274,.085,.085),(.296,.079,.079)],fire,40)
for j in range(9):
    r=.097-.00125*j
    hoop(0,0,.124+j*.019,r,r,.0033,'f3a444')
loft(0,0,[(.289,.099,.099),(.303,.104,.104),(.324,.085,.085),(.337,.051,.051)],'344246',40)
for j in range(8):
    a=j*pi/4
    x=cos(a);y=sin(a)
    line((x*.103,y*.103,.111),(x*.094,y*.094,.292),.0045,grey)
    ball(x*.109,y*.109,.073,.006,.006,.006,brass,8)
    if j%4==0:line((x*.083,y*.083,.305),(x*.116,y*.116,.305),.014,brass)
tube([(.112*cos(j*pi/24),0,.307+.155*sin(j*pi/24)) for j in range(25)],.0065,grey,8)
line((-.042,0,.457),(.042,0,.457),.012,'26252b')
finish(4,'Recall')
bpy.context.scene.display.shading.color_type='VERTEX'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(home/'Recall.blend'))
