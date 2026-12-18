"""Finish Blender mesh with edge breaks, bent-light cavity colour and material masks."""
import bpy,bmesh
from mathutils.bvhtree import BVHTree
from mathutils import Vector
from math import sin,cos,sqrt

def age(ob):
    m=ob.data
    if ob.name.startswith(('Gate','Panel')):
        bm=bmesh.new()
        bm.from_mesh(m)
        edges=[e for e in bm.edges if len(e.link_faces)==2 and all(not f.smooth and len(f.verts)==4 for f in e.link_faces)]
        if edges:
            bmesh.ops.bevel(bm,geom=edges,offset=.004,segments=2,affect='EDGES',clamp_overlap=True)
        bm.to_mesh(m)
        bm.free()
        m.update()
    tree=BVHTree.FromPolygons([v.co for v in m.vertices],[p.vertices[:] for p in m.polygons])
    samples=[]
    for i in range(24):
        h=(i+.5)/12-1
        r=sqrt(1-h*h)
        samples.append(Vector((r*cos(i*2.39996),r*sin(i*2.39996),h)))
    baked=[]
    for v in m.vertices:
        p=v.co; n=v.normal; orig=p+n*.0012
        shadow=0
        for d in samples:
            w=d.dot(n)
            if w<.08:continue
            dist=tree.ray_cast(orig,d,.145)[3]
            if dist is not None:shadow+=w*(1-dist/.145)
        baked.append((1-min(shadow*.103,.57))*(.98+.026*sin(p.x*29+p.y*47+2*sin(p.z*17))))
    layer=m.color_attributes['Patina']
    for l in m.loops:
        a=layer.data[l.index]
        r,g,b,k=a.color_srgb
        if k>.01:
            f=baked[l.vertex_index]
            # Broad, soft occlusion on the three painted faces. Keep eyelid
            # lines and skin transitions free of speckles from nearby hair.
            if ob.name in ('Fox','Kappa','Parasol') and (.65<k<.69 or .23<k<.25 or .39<k<.40):
                f=.76+.24*f
            a.color_srgb=(r*f,g*f,b*f,k)
    material=bpy.data.materials.get('Aged surface')
    if not material:
        material=bpy.data.materials.new('Aged surface')
        material.use_nodes=True
        nt=material.node_tree
        col=nt.nodes.new('ShaderNodeVertexColor')
        col.layer_name='Patina'
        col.location=(-540,130)
        bs=nt.nodes.get('Principled BSDF')
        nt.links.new(col.outputs['Color'],bs.inputs['Base Color'])
        nt.links.new(col.outputs['Alpha'],bs.inputs['Roughness'])
    m.materials.append(material)

