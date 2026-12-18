"""Blender 4.5. Optical centre at zero, metres, lens faces -Y."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from meshkit import *

shell='b4b196'
rim='777966'
rubber='202527'
teal='36535a'
silver='c4bda9'

def cast(x,y,z,w,d,h,color,r=.006):
    shape=[]
    r=min(r,w*.45,h*.45)
    for sx,sz,a in [(1,1,0),(-1,1,1),(-1,-1,2),(1,-1,3)]:
        for k in range(4):
            t=pi*(a+k/3)/2
            shape.append((x+sx*(w*.5-r)+r*cos(t),z+sz*(h*.5-r)+r*sin(t)))
    rings([[(u,y+v,q) for u,q in shape] for v in [-d/2,d/2]],color,False)

def barrel(x,z,profile,color,n=28):
    rings([[(x+r*cos(tau*k/n),y,z+r*sin(tau*k/n)) for k in range(n)]
           for y,r in profile],color)

# Two-piece weather seal and folded sheet-metal cowl.
cast(0,.252,0,.226,.333,.185,shell,.03)
cast(0,.398,0,.231,.028,.190,rim,.028)
cast(0,.391,0,.235,.008,.194,rubber,.03)
cast(0,.113,0,.244,.019,.205,rubber,.027)
cast(0,.084,0,.238,.047,.199,rim,.028)
cast(0,.062,0,.219,.018,.184,rubber,.025)
cast(0,.218,.120,.297,.411,.019,shell,.008)
cast(0,.216,.109,.276,.399,.008,rim,.003)
for s in (-1,1):
    cast(s*.141,.217,.080,.016,.409,.080,shell,.006)
    cast(s*.143,.217,.042,.014,.407,.008,rim,.003)
    cast(s*.089,.429,0,.018,.019,.136,rubber)
    for a in (-1,1):
        barrel(s*.083,a*.066,[(.047,.007),(.049,.009),(.055,.009)],silver,8)
        cast(s*.083,.046,a*.066,.010,.002,.002,rubber,.0005)
    for j in range(8):
        cast(s*.113,.201+j*.020,-.003,.005,.009,.055,rubber,.001)
    for y in (.067,.361):
        tube([(s*.145,y,.073),(s*.154,y,.073)],.009,brass,6)
    for j in range(3):
        cast(s*.149,.054+.016*j,.080,.002,.009,.039,'bf7337',.0004)
    # Rubber leads return to the top junction, clear of the sight line.
    tube([(s*.055,.412,0),(s*.062,.464,-.015),(s*.066,.493,.018),
          (s*.06,.501,.087),(s*.041,.467,.146),(s*.021,.348,.169),
          (0,.270,.161)],.008 if s<0 else .006,rubber)
    barrel(s*.055,0,[(.412,.016),(.434,.014)],brass,8)
cast(0,.244,.143,.116,.140,.031,rubber)
loft(0,.244,[(.145,.061,.061),(.159,.052,.052),(.187,.037,.037)],rim,16)
# Recessed optical group, knurled focus wheel, blue coated glass.
barrel(0,0,[(.024,.075),(.034,.079),(.057,.079)],grey)
barrel(0,0,[(.015,.068),(.019,.074),(.043,.074)],black)
for k in range(24):
    a=tau*k/24
    barrel(.074*cos(a),.074*sin(a),[(.019,.0035),(.033,.0035)],rubber,5)
barrel(0,0,[(.013,.059),(.021,.064)],brass)
barrel(0,0,[(.010,.049),(.014,.056)],rubber)
barrel(0,0,[(.004,.008),(.006,.032),(.012,.044)],teal)
barrel(0,0,[(.003,.020),(.007,.025)],ink)
barrel(-.018,.019,[(.002,.006),(.006,.008)],'b2dce3',12)
cast(0,.229,-.100,.198,.241,.022,rubber)
cast(0,.224,-.113,.176,.190,.007,rim)
cast(0,.073,-.094,.239,.069,.031,rubber,.011)
cast(0,.416,-.067,.165,.013,.035,rubber,.008)
for s in (-1,1):
    cast(s*.04,.210,-.118,.053,.115,.006,silver)
    for j in range(5):
        cast(s*.04,.184+j*.011,-.122,.038,.005,.003,rubber,.001)
body=finish(4,'Weatherproof',False)

# The small pilot remains amber on standby. Two long bars show an actual link.
cast(0,.037,-.102,.048,.037,.028,yellow,.008)
cast(0,.424,-.067,.046,.016,.026,yellow)
pilot=finish(4,'Pilot',False)
for s in (-1,1):
    cast(s*.080,.049,-.099,.065,.043,.028,glow)
    cast(s*.116,.243,-.076,.012,.196,.029,glow)
    cast(s*.052,.424,-.067,.038,.016,.026,glow)
    cast(s*.078,.226,-.116,.015,.177,.014,glow)
strip=finish(4,'Tally',False)

for part in [body,pilot,strip]:
    part.location=(0,0,0)
    part.select_set(True)
    assert min(v.co.y for v in part.data.vertices)>0
bpy.ops.export_scene.fbx(filepath=str(out/'CeilingEye.fbx'),use_selection=True,
    bake_anim=False,colors_type='SRGB',apply_scale_options='FBX_SCALE_ALL')
scene=bpy.context.scene
scene.world=bpy.data.worlds.new('Repair bench')
scene.world.color=(.032,.042,.048)
scene.render.engine='CYCLES'
scene.cycles.samples=12
scene.cycles.use_denoising=True
scene.render.resolution_x=1200
scene.render.resolution_y=750
scene.render.resolution_percentage=100
scene.view_settings.look='AgX - Medium High Contrast'
for pos,tint,w,size in [((-.55,-.55,.85),(1,.82,.61),18,.52),
                         ((.38,.67,.43),(.49,.87,1),20,.45),
                         ((.44,-.49,-.38),(.84,.86,1),7,.6)]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    l=bpy.context.object
    l.rotation_euler=(Vector((0,.21,0))-l.location).to_track_quat('-Z','Y').to_euler()
    l.data.energy=w
    l.data.size=size
    l.data.color=tint
bpy.ops.object.camera_add(location=(.78,-.70,-.29))
scene.camera=bpy.context.object
scene.camera.rotation_euler=(Vector((0,.213,.02))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
scene.camera.data.lens=71
scene.render.filepath='//CeilingEye'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(home/'CeilingEye.blend'))
if '--proof' in sys.argv:
    scene.render.filepath=sys.argv[sys.argv.index('--proof')+1]
    bpy.ops.render.render(write_still=True)
