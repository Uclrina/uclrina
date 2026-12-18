"""A caged three-section lamp with a separate telltale. Blender 4.5, metres."""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from meshkit import *

paint='364d48'
rubber='201e21'
copper='ae713d'

def shell(profile, c):
    loft(0,0,[(h,r,r) for h,r in profile],c,36)

# Cast foot, vulcanised bumper, knurled battery door and lock pins.
shell([(.002,.134),(.009,.15),(.027,.15),(.033,.139)],rubber)
shell([(.028,.137),(.042,.145),(.077,.145),(.099,.13),(.115,.134)],paint)
shell([(.041,.146),(.055,.146)],copper)
shell([(.099,.133),(.107,.143),(.122,.143),(.128,.128)],ink)
for j in range(16):
    a=j*tau/16
    x,y=cos(a),sin(a)
    if j%4==0:
        ball(.146*x,.146*y,.068,.012,.012,.012,brass,8)
    else:
        line((.143*x,.143*y,.06),(.14*x,.14*y,.079),.004,grey)

# Three insulated glass drums. Unity addresses the glass by height relative
# to the floor, so the separators must stay aligned with the 100 mm pitch.
for j in range(3):
    h=.13+.1*j
    shell([(h,.111),(h+.01,.124),(h+.078,.124),(h+.088,.111)],fire)
    for z in (.017,.069):
        shell([(h+z-.004,.124),(h+z,.127),(h+z+.004,.124)],'f3a444')
    shell([(h+.087,.125),(h+.09,.133),(h+.098,.133),(h+.101,.125)],rubber)
    shell([(h+.093,.134),(h+.096,.134)],brass)
for i in range(6):
    a=tau*i/6
    x,y=cos(a),sin(a)
    tube([(.139*x,.139*y,.113),(.141*x,.141*y,.171),(.141*x,.141*y,.372),
          (.131*x,.131*y,.442)],.0065,grey,8)
    for z in (.115,.436):
        ball(.14*x,.14*y,z,.009,.009,.011,copper,8)

# The pilot remains red during contact. Only a confirmed rescue clears it.
shell([(.43,.131),(.434,.145),(.448,.145),(.463,.117),(.468,.068)],paint)
shell([(.438,.146),(.442,.146)],copper)
shell([(.465,.069),(.474,.072),(.482,.071)],brass)
shell([(.481,.061),(.497,.057),(.506,.047),(.511,.023)],yellow)
for side in (-1,1):
    line((.11*side,0,.445),(.16*side,0,.445),.015,brass)
    line((.148*side,0,.443),(.148*side,0,.51),.008,grey)
tube([(.148*cos(i*pi/22),0,.51+.095*sin(i*pi/22)) for i in range(23)],.008,grey,8)
line((-.054,0,.602),(.054,0,.602),.014,rubber)
lamp=finish(4,'ContactLamp')
assert min(v.co.z for v in lamp.data.vertices)>=0
assert max(v.co.z for v in lamp.data.vertices)<.62
bpy.context.scene.display.shading.color_type='VERTEX'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(home/'ContactLamp.blend'))
