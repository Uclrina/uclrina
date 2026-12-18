"""Append the field technician reach to an unmodified 441-frame source.
blender -b old.blend --python-exit-code 1 -P append_service.py -- new.blend
The panel key is on the user's right. World axes here are Blender XYZ.
"""
from pathlib import Path
import bpy, sys
from mathutils import Vector, Quaternion
from math import radians,sqrt
s=bpy.context.scene
dest=Path(sys.argv[sys.argv.index('--')+1]).resolve()
if dest.exists() or s.frame_end!=441: raise RuntimeError('Use the 441-frame source and a fresh destination')
rig=s.objects['InspectorRig']
bones=rig.pose.bones
arm=bones['UpperArm.R']
fore=bones['Forearm.R']
hand=bones['Hand.R']
s.frame_set(1)
rest={b.name:b.rotation_quaternion.copy() for b in bones}
p0=bones['Pelvis'].location.copy()
axis={b.name:b.matrix.to_quaternion().inverted() for b in bones}
original={b.name:b.head.copy() for b in bones}
def refresh():bpy.context.view_layer.update()
def point(b,target):
    # Shortest swing to the target, preserving the forearm roll and neutral wrist.
    delta=(b.tail-b.head).rotation_difference(target-b.head)
    local=b.matrix.to_quaternion()
    b.rotation_quaternion=b.rotation_quaternion @ local.inverted() @ delta @ local
    refresh()
def reach(goal):
    shoulder=arm.head.copy()
    line=goal-shoulder
    axis=line.normalized()
    pole=Vector((-.48,0,-1))
    elbow=(pole-axis*pole.dot(axis)).normalized()
    a,b=arm.length,fore.length
    d=line.length
    if d>a+b-.001:raise ValueError((shoulder,goal,d,a+b))
    u=(a*a-b*b+d*d)/(2*d)
    point(arm,shoulder+axis*u+elbow*sqrt(a*a-u*u))
    point(fore,goal)
    assert (hand.head-goal).length<.0005
s.frame_end=476
s.frame_set(441)
for b in bones:b.keyframe_insert('rotation_quaternion',frame=441,group=b.name)
bones['Pelvis'].keyframe_insert('location',frame=441,group='Pelvis')
for f,w,target in [(448,0,None),(454,.23,(-.31,-.167,.989)),(461,.72,(-.302,-.361,1.121)),
                    (470,1,(-.276,-.474,1.172)),(476,1,(-.276,-.495,1.172))]:
    s.frame_set(f)
    bones['Pelvis'].location=p0
    bones['Pelvis'].keyframe_insert('location',frame=f,group='Pelvis')
    for b in bones:b.rotation_quaternion=rest[b.name]
    for name,degrees in [('Spine',11),('Chest',10),('Neck',1),('Head',-4),('UpperArm.L',-20)]:
        q=Quaternion((1,0,0),radians(w*degrees))
        bones[name].rotation_quaternion=rest[name] @ axis[name] @ q @ axis[name].inverted()
    refresh()
    if target:reach(Vector(target))
    for b in bones:
        b.rotation_quaternion.make_compatible(rest[b.name])
        b.keyframe_insert('rotation_quaternion',frame=f,group=b.name)
    print('REACH',f,'elbow',fore.head,'wrist',hand.head,'index',bones['Index02.R'].head)
    for foot in ('Foot.R','Foot.L'):
        assert (bones[foot].head-original[foot]).length<.0001
    # Measure the actual leading surface of the unchanged glove.
    mesh=s.objects['Inspector_Arms'].evaluated_get(bpy.context.evaluated_depsgraph_get())
    points=[mesh.matrix_world@v.co for v in mesh.data.vertices if (mesh.matrix_world@v.co).x<-.12]
    print('GLOVE',f,min(points,key=lambda v:v.y))
for frame,label in ((448,'Service / neutral'),(470,'Service / contact'),(476,'Service / press')):
    s.timeline_markers.new(label,frame=frame)
s.frame_set(1)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(dest))
