"""Waxed canvas service pouch and a luminous crew tab. Chest mount, metres."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from meshkit import *

canvas='544737'
leather='332921'
tape='938366'
thread='c6aa7c'
metal='948570'
rubber='242722'

# Rounded rectangular sections with piping around each stitched flap.
def edge(x,y,z,w,d,h):
    row=[]
    for i in range(24):
        a=tau*i/24
        def squircle(v): return (1 if v>=0 else -1)*abs(v)**.32
        row.append((x+w*squircle(cos(a)),y+d,z+h*squircle(sin(a))))
    return row

def pocket(x,y,z,w,d,h,material,seam=False):
    rows=[edge(x,y,z,w*k,d*a,h*k) for a,k in ((0,.9),(.16,.99),(.62,1),(.93,.954),(1,.84))]
    rings(rows,material)
    if seam:
        rim=rows[3]
        tube(rim+rim[:2],.0021,tape,6)

pocket(0,-.026,0,.147,.086,.165,canvas,True)
# Padded shoulder harness returns, dull nickel loops, and compression tapes.
for s in (-1,1):
    x=.097*s
    pocket(x,-.04,.118,.026,.051,.078,leather)
    for dy in (-.014,.014):
        line((x+dy,.008,.152),(x+dy,.008,.186),.002,tape)
    pocket(x,.036,-.018,.017,.035,.141,leather)
    pocket(x,.069,-.029,.021,.012,.023,metal)
    pocket(x,.08,-.029,.013,.004,.015,rubber)
    line((x-.018,.088,-.026),(x+.018,.088,-.026),.003,metal)
    pocket(.144*s,.005,-.066,.021,.056,.074,leather)
    pocket(.144*s,.008,-.013,.024,.059,.023,canvas)
    ball(.144*s,.068,-.014,.006,.003,.006,metal,8)
pocket(0,.047,-.085,.071,.046,.059,canvas,True)
pocket(0,.076,-.051,.073,.021,.026,leather)
for x in (-.046,.046):ball(x,.098,-.061,.005,.003,.005,brass,8)
pocket(0,.042,.091,.132,.042,.061,leather,True)
for i in range(24):
    x=-.115+i*.0096
    line((x,.082,.13),(x+.005,.082,.13),.0011,thread)
pocket(0,.081,.087,.11,.012,.029,rubber)
# The game colours only the phosphor insert, keeping the hardware neutral.
pocket(0,.092,.087,.093,.005,.014,glow)
for x in (-.073,.073):
    pocket(x,.097,.087,.003,.002,.017,rubber)
for x in (-.099,.099): ball(x,.094,.087,.004,.002,.004,metal,8)
for i in range(6):
    x=-.05+.02*i
    line((x,.085,.036),(x+.013,.085,.036),.002,thread)
finish(4,'FieldPack')
bpy.context.scene.display.shading.color_type='VERTEX'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(home/'FieldPack.blend'))
