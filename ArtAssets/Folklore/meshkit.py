"""Blender 4.5 background build. Coordinates in metres, facing -Y."""
from surface import age
from motion import tag,bind
def rough(c):
    if c in (fire,glow,yellow,"ce2718","f3a444","f7c270"):return 0
    if c in (gold,brass,grey,black,"202932","c4bda9","c55626","c88c48","948570","3b4245"):return .31
    if c in (bone,white,jade,"ae9b7f","88867d","b2ae9c","cebbad","6c4141","da2936"):return .56
    return .87
import bpy, random, sys
from math import sin, cos, pi, tau
from mathutils import Vector
from pathlib import Path
home=Path(__file__).resolve().parent
out=home.parents[1]/'ShiftInspection/Assets/Resources/Folklore'
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(317493)
rng=random.uniform
ink='191725'; black='0e1019'; gold='d9a355'; brass='816043'; red='ac3432'; wine='581e2c'
bone='ead9b5'; white='eee7d6'; jade='569787'; green='71834c'; blue='303951'; grey='6c7681'
fire='ff6434'; glow='85ffdf'; yellow='ffcb54'
verts=[]; faces=[]; colors=[]
# Optional linear transitions in the exported Patina attribute (sRGB and roughness).
pigment={}
def add(points,polys,c,smooth=True):
    offset=len(verts)
    verts.extend(points)
    for face in polys:
        faces.append(tuple(offset+i for i in face))
        colors.append((c,smooth))
def rings(rows,c,smooth=True):
    n=len(rows[0])
    polys=[tuple(reversed(range(n)))]
    for j in range(len(rows)-1):
        for i in range(n):
            a=j*n+i;b=j*n+(i+1)%n
            polys.append((a,b,b+n,a+n))
    polys.append(tuple(range((len(rows)-1)*n,len(rows)*n)))
    add([p for row in rows for p in row],polys,c,smooth)
def loft(x,y,profile,c,n=28,fold=0):
    rows=[]
    for z,w,d,*shift in profile:
        row=[]
        for i in range(n):
            a=tau*i/n
            k=1+fold*cos(10*a+.8*z)
            row.append((x+w*k*cos(a),y+d*k*sin(a)+(shift[0] if shift else 0),z))
        rows.append(row)
    rings(rows,c)
def ball(x,y,z,w,d,h,c,n=16):
    loft(x,y,[(z+h*sin(a),w*cos(a),d*cos(a)) for a in [-1.56,-1.23,-.87,-.43,0,.43,.87,1.23,1.56]],c,n)
def tube(path,r,c,n=10):
    rows=[]; side=Vector((0,1,0))
    for i,p in enumerate(path):
        axis=(Vector(path[min(i+1,len(path)-1)])-Vector(path[max(i-1,0)])).normalized()
        if abs(side.dot(axis))>.97:side=Vector((1,0,0))
        u=axis.cross(side).normalized()
        side=u.cross(axis).normalized()
        width=r[i] if isinstance(r,list) else r
        rows.append([Vector(p)+width*(cos(tau*j/n)*side+sin(tau*j/n)*u) for j in range(n)])
    rings(rows,c)
def line(a,b,r,c):tube([a,b],r,c)
def plate(points,c):
    add(points,[tuple(range(len(points)))],c,False)
def hoop(x,y,z,w,d,r,c):
    tube([(x+w*cos(tau*i/40),y+d*sin(tau*i/40),z) for i in range(41)],r,c,7)
def claws(x,y,z,s,c,length=.14):
    ball(x,y,z,.074,.064,.087,c)
    for i in range(4):
        u=x+s*(i-1.5)*.033
        tip=z-length*(1-.08*abs(i-1))
        tube([(u,y,z),(u+s*.013,y-.04,tip+.05),(u,y-.067,tip),(u-s*.01,y-.11,tip-.032)],[.021,.018,.012,.002],c,7)
def eye(x,y,z,s,size=1,c=fire):
    ball(x,y,z,.06*size,.035*size,.04*size,black)
    ball(x,y-.027*size,z,.031*size,.019*size,.025*size,c)
    line((x-s*.048*size,y-.036*size,z+.017*size),(x+s*.065*size,y-.023*size,z+.058*size),.014*size,ink)
def robe(c,trim,hem=.16):
    loft(0,0,[(hem,.33,.23),(hem+.07,.32,.22),(.95,.193,.14),(1.27,.245,.164),(1.42,.26,.14),(1.5,.11,.11)],c,60,.061)
    hoop(0,0,hem+.055,.33,.235,.012,trim)
    for s in [-1,1]:
        line((s*.125,-.09,1.48),(-s*.11,-.175,1.18),.024,trim)
    loft(0,0,[(1.01,.218,.164),(1.105,.224,.168)],trim)
    hoop(0,0,1.09,.227,.169,.009,gold)
    for j in range(12):
        a=j*tau/12
        ball(.225*cos(a),.165*sin(a),1.053,.016,.016,.016,gold,8)
def boots(c):
    for s in [-1,1]:
        line((s*.127,0,.113),(s*.127,0,.64),.086,c)
        ball(s*.127,-.06,.087,.105,.183,.085,ink)
        ball(s*.127,-.067,.041,.108,.184,.031,brass)
def joint(name,pivot,start):
    tag(name,pivot,start,len(verts))

def finish(index,title,export=True):
    m=bpy.data.meshes.new(title)
    m.from_pydata(verts,[],faces)
    m.update()
    layer=m.color_attributes.new(name='Patina',type='BYTE_COLOR',domain='CORNER')
    for face,(c,smooth) in zip(m.polygons,colors):
        face.use_smooth=smooth
        rgb=[v/255 for v in bytes.fromhex(c)]
        for i in face.loop_indices:
            layer.data[i].color_srgb=pigment.get(m.loops[i].vertex_index,(*rgb,rough(c)))
    ob=bpy.data.objects.new(title,m)
    bpy.context.collection.objects.link(ob)
    ob.select_set(True)
    bpy.context.view_layer.objects.active=ob
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    age(ob)
    actor=bind(ob)
    if export and ("--bride-only" not in sys.argv or title=="Parasol"):
        bpy.ops.export_scene.fbx(filepath=str(out/(title+'.fbx')),use_selection=True,bake_anim=bool(actor),
            bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,
            add_leaf_bones=False,colors_type='SRGB',apply_scale_options='FBX_SCALE_ALL')
    print(title,len(verts),len(faces))
    (actor or ob).location.x=(index-4)*2.9 if title[:4] not in ("Gate","Pane") else (index-4)*4
    if title.startswith("Panel"): ob.location.y=3
    if actor:actor.select_set(False)
    ob.select_set(False)
    verts.clear();faces.clear();colors.clear();pigment.clear()
    return ob
