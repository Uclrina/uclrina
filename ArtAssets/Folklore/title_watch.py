"""Blender 4.5. Build the title set around the game's existing CeilingEye asset."""
import bpy as b, sys, math, random
from mathutils import Vector
from pathlib import Path
home=Path(__file__).resolve().parent
b.ops.wm.open_mainfile(filepath=str(home/'CeilingEye.blend'))
s=b.context.scene
rng=random.Random(317493)
def mat(name,color,metal=0,rough=.55,grain=None,glow=0):
    m=b.data.materials.new(name)
    m.use_nodes=True
    nt=m.node_tree
    bs=nt.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value=(*color,1)
    bs.inputs['Metallic'].default_value=metal
    bs.inputs['Roughness'].default_value=rough
    def link(a,x,c,y): nt.links.new(a.outputs[x],c.inputs[y])
    if glow:
        bs.inputs['Emission Color'].default_value=(*color,1)
        bs.inputs['Emission Strength'].default_value=glow
    if grain:
        coord=nt.nodes.new('ShaderNodeTexCoord')
        tex=nt.nodes.new('ShaderNodeTexNoise')
        link(coord,'Object',tex,'Vector')
        tex.inputs['Scale'].default_value=grain
        tex.inputs['Detail'].default_value=8
        tex.inputs['Roughness'].default_value=.76
        ramp=nt.nodes.new('ShaderNodeValToRGB')
        lo,hi=ramp.color_ramp.elements
        lo.position=.33;hi.position=.62
        lo.color=(.025,.017,.012,1);hi.color=(*color,1)
        link(tex,0,ramp,0)
        if name=='Eye':
            vertex=nt.nodes.new('ShaderNodeVertexColor')
            vertex.layer_name='Patina'
            mul=nt.nodes.new('ShaderNodeMixRGB')
            mul.blend_type='MULTIPLY';mul.inputs[0].default_value=1
            link(vertex,0,mul,1);link(ramp,0,mul,2);link(mul,0,bs,0)
        else:link(ramp,0,bs,0)
        bump=nt.nodes.new('ShaderNodeBump')
        bump.inputs['Strength'].default_value=.36
        bump.inputs['Distance'].default_value=.003 if grain>10 else .026
        link(tex,0,bump,'Height');link(bump,0,bs,'Normal')
    return m
def obj(o,m):
    o.data.materials.clear();o.data.materials.append(m)
    return o
def box(pos,size,m,bevel=0):
    b.ops.mesh.primitive_cube_add(size=1,location=pos)
    o=obj(b.context.object,m);o.dimensions=size
    b.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        mod=o.modifiers.new('Round','BEVEL');mod.width=bevel;mod.segments=3
    return o
def pipe(a,c,r,m,n=32):
    v=Vector(c)-Vector(a)
    b.ops.mesh.primitive_cylinder_add(vertices=n,radius=r,depth=v.length,location=Vector(a)+v/2)
    o=obj(b.context.object,m);o.rotation_euler=v.to_track_quat('Z','Y').to_euler()
    return o
def wire(points,r,m):
    data=b.data.curves.new('Conduit','CURVE');data.dimensions='3D'
    data.bevel_depth=r;data.bevel_resolution=3
    spline=data.splines.new('BEZIER');spline.bezier_points.add(len(points)-1)
    for p,co in zip(spline.bezier_points,points):
        p.co=co;p.handle_left_type=p.handle_right_type='AUTO'
    o=b.data.objects.new('Hanging cable',data);s.collection.objects.link(o);obj(o,m)
def light(pos,aim,w,col,size):
    b.ops.object.light_add(type='AREA',location=pos)
    o=b.context.object;o.data.energy=w;o.data.size=size;o.data.color=col
    o.rotation_euler=(Vector(aim)-o.location).to_track_quat('-Z','Y').to_euler()
    return o
for o in list(s.objects):
    if o.type in ('LIGHT','CAMERA'):b.data.objects.remove(o,do_unlink=True)
steel=mat('Enamel',(.11,.15,.135),.72,.36,7)
cable=mat('Braid',(.009,.012,.011),.3,.38)
wall=mat('Damp',(.32,.29,.235),0,.8,2.1)
green=mat('Oil paint',(.042,.126,.101),.16,.33,3.5)
red=mat('Vermilion',(.26,.021,.007),.29,.36,4)
lamp=mat('Fluorescent',(.55,1,.85),glow=6)
lens=mat('Infrared',(1,.012,.001),glow=10)
for o in list(s.objects):
    if o.type!='MESH':continue
    if o.name=='Weatherproof':obj(o,mat('Eye',(.92,.95,.89),.36,.35,26))
    elif o.name=='Pilot':obj(o,lens)
    else:obj(o,mat('Standby',(.06,.015,.009),.45,.35))
    o.location=(.287,0,1.85);o.rotation_euler=(.255,0,-.79)
    o.scale=(1.43,)*3
# Stained service shaft, painted pipework and a shower of loose cables.
box((.997,1.35,1.45),(.14,7.2,3.5),wall)
box((.914,1.35,.53),(.04,7.2,1.1),green)
box((.904,1.35,1.12),(.05,7.2,.032),steel)
box((-.4,1,2.75),(3.3,9,.24),wall)
box((-.4,1,-.11),(3.3,9,.22),steel)
box((-1.45,1,1.32),(.23,9,3),green)
box((0,4.8,1.3),(4,.1,3),wall)
for x,y,r,m in [(.802,.84,.072,red),(.84,1.04,.04,steel),(.84,1.18,.042,steel),(.85,-.48,.034,cable)]:
    pipe((x,y,0),(x,y,2.67),r,m)
    for z in [.38,.44,1.32,1.92,2.3]:
        pipe((x,y,z),(x,y,z+.044),r*1.27,steel)
for i in range(7):
    x=-1.25+i*.174
    pipe((x,-2,2.49),(x,4.9,2.49),.059,steel)
for i in range(6):
    m=steel if i%2 else cable
    wire([(.73,.41,2.06),(.756,.52,1.49),(.68,.73,1.18-i*.062),(.76,1.34,1.49),(.75,1.87,2.65)],.011,m)
for i in range(4):
    wire([(-1.3,.52+i*.2,2.56),(-.44,1.1+i*.17,2.17-i*.05),(.21,1.63,2.28),(.9,1.45,2.58)],.013,cable)
box((.887,.42,1.96),(.08,.42,.61),steel,.015)
pipe((.64,.38,1.94),(.93,.38,1.94),.07,steel)
for i in range(12):
    box((-.36,2.25+.24*i,.077*i),(1.8,.25,.158*i+.1),wall,.009)
    box((-.36,2.127+.24*i,.154*i+.05),(1.8,.034,.026),steel)
    pipe((.45,2.2+.24*i,.154*i),(.45,2.2+.24*i,.154*i+.91),.014,steel)
pipe((.45,2.2,.91),(.45,4.84,2.60),.047,red)
box((-.25,1.74,2.48),(1.11,.16,.08),steel,.01)
pipe((-.76,1.70,2.42),(.26,1.70,2.42),.026,lamp)
light((-.25,1.65,2.36),(-.4,2.8,0),56,(.36,.86,.84),.95)
light((-.05,-.45,2.49),(.4,.1,1.8),15,(.58,.84,.79),.67)
light((.9,-.06,1.1),(.57,.27,1.8),7,(1,.094,.016),.18)
light((.55,1.46,1.8),(.6,.06,1.9),30,(.44,.75,1),.38)
light((-.3,4.1,2.45),(-.1,4.8,1.7),65,(1,.12,.024),.39)
s.world.color=(.008,.012,.013)
b.ops.object.camera_add(location=(0,-1.24,1.29))
cam=b.context.object;s.camera=cam
cam.rotation_euler=(Vector((.03,0,1.71))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.lens=34;cam.data.dof.use_dof=True;cam.data.dof.focus_distance=1.42;cam.data.dof.aperture_fstop=1.95
s.render.resolution_x=1920;s.render.resolution_y=1080
s.render.resolution_percentage=100 if '--final' in sys.argv else 45
s.cycles.samples=28 if '--final' in sys.argv else 5
s.cycles.max_bounces=4;s.cycles.use_denoising=True
s.render.image_settings.file_format='JPEG';s.render.image_settings.quality=97
s.render.filepath=sys.argv[sys.argv.index('--out')+1]
b.ops.render.render(write_still=True)
