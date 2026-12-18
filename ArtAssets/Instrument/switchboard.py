"""Three front elevations, orthographic 900 x 540 layout shared with StationDials."""
import bpy, math, random, pathlib
from math import sin,cos,pi
from mathutils import Vector
home=pathlib.Path(__file__).resolve().parent
out=home.parents[1]/'ShiftInspection/Assets/Resources/StationHud'
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
s.render.engine='CYCLES'
s.cycles.samples=8
s.cycles.max_bounces=4
s.cycles.use_denoising=True
s.render.resolution_x=1800
s.render.resolution_y=1080
s.render.resolution_percentage=100
s.render.film_transparent=True
s.render.image_settings.file_format='PNG'
s.world=bpy.data.worlds.new('Workshop')
s.world.color=(.22,.25,.28)
s.view_settings.view_transform='AgX'
s.view_settings.look='AgX - Medium High Contrast'
bpy.ops.object.camera_add(location=(0,0,10))
s.camera=bpy.context.object
s.camera.data.type='ORTHO'
s.camera.data.ortho_scale=9
def light(x,y,z,p,c,size):
    bpy.ops.object.light_add(type='AREA',location=(x,y,z))
    l=bpy.context.object
    l.rotation_euler=(-l.location).to_track_quat('-Z','Y').to_euler()
    l.data.energy=p
    l.data.color=c
    l.data.shape='RECTANGLE'
    l.data.size=size
    l.data.size_y=1.8
light(-4,5,6,630,(1,.82,.57),4.4)
light(4,1,5,330,(.64,.85,1),5)
light(1,-6,2,190,(.91,.47,.23),4)
def mat(name,c,metal=.2,rough=.48,aged=False):
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    nodes=m.node_tree.nodes
    link=m.node_tree.links.new
    p=nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=(*c,1)
    p.inputs['Roughness'].default_value=rough
    p.inputs['Metallic'].default_value=metal
    if aged:
        tex=nodes.new('ShaderNodeTexNoise')
        tex.inputs['Scale'].default_value=19
        tex.inputs['Detail'].default_value=6
        tex.inputs['Roughness'].default_value=.74
        space=nodes.new('ShaderNodeTexCoord')
        link(space.outputs['Object'],tex.inputs['Vector'])
        ramp=nodes.new('ShaderNodeValToRGB')
        r=ramp.color_ramp
        r.elements[0].position=.26
        r.elements[0].color=(.16,.046,.012,1)
        r.elements.new(.33).color=(.038,.024,.013,1)
        r.elements.new(.39).color=(*(v*.57 for v in c),1)
        r.elements[-1].position=.69
        r.elements[-1].color=(*c,1)
        link(tex.outputs['Fac'],ramp.inputs['Fac'])
        link(ramp.outputs[0],p.inputs['Base Color'])
        b=nodes.new('ShaderNodeBump')
        b.inputs['Strength'].default_value=.28
        b.inputs['Distance'].default_value=.006
        link(tex.outputs['Fac'],b.inputs['Height'])
        link(b.outputs['Normal'],p.inputs['Normal'])
    return m
paint=[mat('Breaker ochre',(.37,.207,.064),.36,.43,True),mat('Hydraulic green',(.063,.232,.214),.34,.44,True),mat('Relay vermilion',(.34,.063,.036),.32,.44,True)]
iron=mat('Graphite',(.055,.072,.072),.51,.45,True)
rubber=mat('Bakelite',(.012,.017,.018),.13,.34)
pitch=mat('Gap',(.003,.005,.006),0,.82)
steel=mat('Steel',(.44,.46,.41),.84,.28)
brass=mat('Brass',(.51,.31,.09),.74,.33)
white=mat('Porcelain',(.81,.72,.47),.09,.43)
cream=mat('Old paper',(.7,.62,.42),.13,.6,True)
objects=[]
def finish(name,m,b):
    o=bpy.context.object
    o.name=name
    o.data.materials.append(m)
    if b:
        mod=o.modifiers.new('Worn edge','BEVEL')
        mod.width=b/100
        mod.segments=4
        o.modifiers.new('Weighted','WEIGHTED_NORMAL')
    objects.append(o)
    return o
def block(x,y,w,h,z,d,m,b=1.4,angle=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=((x-450)/100,(270-y)/100,z/100))
    o=bpy.context.object
    o.dimensions=(w/100,h/100,d/100)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    o.rotation_euler.z=-angle
    return finish('Housing',m,b)
def disk(x,y,r,z,d,m,b=1.5,n=64):
    bpy.ops.mesh.primitive_cylinder_add(vertices=n,radius=r/100,depth=d/100,location=((x-450)/100,(270-y)/100,z/100))
    return finish('Turned part',m,b)
def screw(x,y,z=15):
    disk(x,y,10,z,4,rubber,1)
    disk(x,y,8,z+2,5,steel,1,8)
    block(x,y,11,2.4,z+4.6,.7,pitch,.2,random.random()*pi)
def bezel(x,y,r,z=15):
    disk(x,y,r,z,8,rubber,3)
    disk(x,y,r-4,z+4,8,steel,2)
    disk(x,y,r-9,z+7,6,brass,2)
    disk(x,y,r-13,z+9,5,pitch,1)
def key(x,y,w,h,face):
    block(x,y,w+13,h+13,17,10,pitch,5)
    block(x,y,w+7,h+7,21,9,steel,4)
    block(x,y,w,h,26,13,face,6)
def plus(x,y,sign):
    block(x,y,23,5,33,1,white,.4)
    if sign:block(x,y,5,23,33,1,white,.4)
def gauge(x,y):
    bezel(x,y,153)
    disk(x,y,135,27,3,cream,1,128)
    for i in range(51):
        t=(i/50-.5)*4.18879
        h=18 if i%5==0 else 9
        r=127-h*.5
        block(x+sin(t)*r,y-cos(t)*r,3 if h==18 else 1.7,h,29,1,rubber,.4,t)
    for dx in [-39,39]:screw(x+dx,y+66,29)
def build(i):
    random.seed(73+i)
    objects.clear()
    block(450,270,890,530,-8,35,rubber,17)
    block(450,270,880,520,2,21,steel,10)
    block(450,270,868,508,6,18,paint[i],9)
    block(450,294,806,410,14,10,iron,5)
    for x in (40,860):
        for y in (40,270,500):screw(x,y,16)
    for x in (68,832):
        for y in (110,478):screw(x,y,19)
    for x in (202,668):
        for j in range(11):
            block(x+j*9,55,5,30,15,3,pitch,1,.23)
    bezel(94,55,30,16)
    key(805,55,48,36,rubber)
    for rot in [-pi/4,pi/4]:block(805,55,23,4,33,1,white,.4,rot)
    block(450,55,220,39,16,7,rubber,3)
    for x in (354,546):disk(x,55,4,20,4,brass)
    if i==0:
        for x in (184,388,592):
            block(x,270,162,321,20,8,brass,4)
            block(x,270,152,311,24,8,rubber,4)
            key(x,145,87,37,paint[0]);plus(x,145,True)
            key(x,395,87,37,iron);plus(x,395,False)
            block(x,270,13,189,29,4,pitch)
            for j in range(7):
                for side in [-1,1]:block(x+side*36,351-27*j,16,2.3,29,2,white,.5)
        block(750,270,97,316,21,11,rubber,5)
        key(388,462,192,41,paint[1])
    if i==1:
        gauge(450,264)
        for x in (180,720):
            bezel(x,277,94,20)
            for j in range(12):
                t=j*pi/6
                disk(x+78*cos(t),277+78*sin(t),5,33,5,brass)
            disk(x,277,62,29,12,paint[2 if x==180 else 1],5)
            block(x,277,64,11,36,2,white,.8)
            if x==720:block(x,277,11,64,36,2,white,.8)
        block(450,453,345,36,21,9,rubber,4)
    if i==2:
        for j in range(5):bezel(290+j*80,152,33,21)
        for j in range(4):
            x=177+j*182
            bezel(x,286,84,22)
            disk(x,286,62,35,11,iron,4)
            block(x,383,116,25,21,7,rubber,3)
        key(450,449,151,51,paint[1])
    col=bpy.data.collections.new(['Load','Pressure','Sequence'][i])
    s.collection.children.link(col)
    for o in objects:
        col.objects.link(o)
        s.collection.objects.unlink(o)
    s.render.filepath=str(out/f'Dial{i}.png')
    bpy.ops.render.render(write_still=True)
    col.hide_render=True
    for o in objects:o.location.x+=(i-1)*9.3
    print('PANEL DONE',i,len(objects))
for i in range(3):build(i)
for col in s.collection.children:col.hide_render=False
bpy.context.preferences.filepaths.save_version=0
s.render.filepath='//Switchboard'
bpy.ops.wm.save_as_mainfile(filepath=str(home/'Switchboard.blend'))
