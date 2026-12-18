"""Run in Blender background once on the field rig and standalone props.
All details in object space. Base vertices and the action stacks are left intact.
"""
import bpy, bmesh
from pathlib import Path
from math import sin,cos,tau
from mathutils import Matrix, Vector
home=Path(__file__).resolve().parents[1]

def detail(part):
    ob=bpy.data.objects.get(part)
    if not ob or ob.get('bench_v2'):return
    ob['bench_v2']=True
    bm=bmesh.new()
    bm.from_mesh(ob.data)
    def pin(x,y,z,r,h,sides=8):
        bmesh.ops.create_cone(bm,cap_ends=True,cap_tris=False,segments=sides,radius1=r,radius2=r,depth=h,matrix=Matrix.Translation((x,y,z)))
    def grip(r,z,count,w,h):
        for j in range(count):
            a=tau*j/count
            pin(r*cos(a),r*sin(a),z,w,h,6)
    if part=='Knurled channel knob':
        grip(.00748,0,26,.00049,.00691)
        pin(0,0,.0042,.0056,.00057,32)
    if part=='Short antenna':
        for j in range(7):pin(0,0,-.014+.00146*j,.00471,.00069,28)
    if part=='Torch Head Housing':
        for j in [-1,1]:
            grip(.02664,.0056*j,64,.00064,.0047)
    if part=='Torch Lamp Bezel':
        grip(.02884,0,48,.00049,.0051)
        pin(0,0,.003,.0254,.0007,64)
    if part=='Torch Tail Cap':grip(.01494,0,32,.00058,.0083)
    if part=='Torch Lens':
        for j in range(6):
            pin(0,0,.00094+j*.00012,.0207-j*.00291,.00024,64)
    if part.startswith('Speaker slot'):
        half=max(v.co.x for v in ob.data.vertices)
        for j in range(-int(half/.002),int(half/.002)+1):
            bmesh.ops.create_cone(bm,cap_ends=True,cap_tris=False,segments=8,radius1=.00068,radius2=.00068,depth=.00048,
                matrix=Matrix.Translation((j*.002,.00041,0))@Matrix.Rotation(tau/4,4,'X'))
    if part=='Brass front face':
        for s in [-1,1]:
            for k in range(2):
                pin(s*(.0301-k*.0017),.00153,0,.00042,.084)
            for k in range(16):
                pin(s*.0267,.00154,.041-k*.0054,.00052,.0022)
    bm.to_mesh(ob.data);bm.free()
    if part.startswith('Torch'):
        m=ob.modifiers.new('Rolled edges','BEVEL')
        m.width=.00018;m.segments=2;m.limit_method='ANGLE';m.angle_limit=.83
        ob.modifiers.new('Machined normals','WEIGHTED_NORMAL')

def cloth(ob):
    if ob.modifiers.get('Tailored folds'):return
    # Preserve the helmet, face, boots, hands and the original joint envelope.
    group=ob.vertex_groups.new(name='Cloth relief')
    for v in ob.data.vertices:
        x,y,z=v.co
        lo,hi={'Inspector_Arms':(1.042,1.392),'Inspector_Torso':(.976,1.412),'Inspector_Legs':(.185,.877)}[ob.name]
        mask=max(0,min(1,(z-lo)*21,(hi-z)*21))
        w=(.5+.33*sin(79*z+14*y+sin(36*x))+.17*sin(151*z+25*x-36*y))
        group.add([v.index],mask*w,'REPLACE')
    sub=ob.modifiers.new('Garment finish','SUBSURF')
    sub.levels=sub.render_levels=1
    sub.uv_smooth='NONE'
    sub.boundary_smooth='PRESERVE_CORNERS'
    sub.use_creases=True
    # Hold edge loops at open seams, retain every original vertex and morph.
    edge=ob.data.attributes.get('crease_edge') or ob.data.attributes.new('crease_edge','FLOAT','EDGE')
    for e in ob.data.edges:
        z=sum(ob.data.vertices[v].co.z for v in e.vertices)/2
        edge.data[e.index].value=.83 if (ob.name=='Inspector_Arms' and z<1.06) or z>1.41 else .37
    relief=ob.modifiers.new('Tailored folds','DISPLACE')
    relief.vertex_group=group.name;relief.mid_level=0;relief.strength=.0033
    # Keep the authored glove weights. Smoothing across finger joints produces
    # spikes when Unity skins the resulting vertices around the radio.
    if ob.name=='Inspector_Arms':
        ob.modifiers.remove(sub)
    for name in ['Garment finish','Tailored folds']:
        if not ob.modifiers.get(name):continue
        bpy.context.view_layer.objects.active=ob
        bpy.ops.object.modifier_move_up(modifier=name)

for file in ('Inspector/Inspector-FieldActions','Flashlight/Inspector-Flashlight','Radio/Inspector-Radio'):
    path=home/(file+'.blend')
    bpy.ops.wm.open_mainfile(filepath=str(path))
    bpy.context.preferences.filepaths.save_version=0
    for part in ['Knurled channel knob','Short antenna','Torch Head Housing','Torch Lamp Bezel','Torch Tail Cap','Torch Lens','Brass front face']+['Speaker slot %02d'%j for j in range(1,6)]:
        detail(part)
    if file.startswith('Inspector/'):
        for key in ['Inspector_Torso','Inspector_Arms','Inspector_Legs']:cloth(bpy.data.objects[key])
    bpy.ops.wm.save_as_mainfile(filepath=str(path))

