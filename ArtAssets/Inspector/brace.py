"""Blender 4.5 background script. Run on Inspector-Aid.blend, then export the saved copy."""
from pathlib import Path
from math import radians, sqrt
import bpy
from mathutils import Matrix, Vector, Quaternion

scene=bpy.context.scene
rig=scene.objects['InspectorRig']
bones=rig.pose.bones
assert scene.frame_end==556 and scene.timeline_markers.get('Aid / Ready')
assert not scene.timeline_markers.get('Brace / weight')
legs=[('Thigh.'+side,'Shin.'+side,'Foot.'+side) for side in 'LR']
tracks=['Pelvis','Spine','Chest','UpperArm.L','UpperArm.R']+[n for chain in legs for n in chain]
source={}
for f in range(380,442):
    scene.frame_set(f)
    source[f]={n:bones[n].matrix.copy() for n in tracks}

def put(name,rotation):
    b=bones[name]
    b.matrix=Matrix.Translation(b.head) @ rotation.to_matrix().to_4x4()
    if f>380:
        b.rotation_quaternion.make_compatible(previous[name])
    previous[name]=b.rotation_quaternion.copy()
    b.keyframe_insert('rotation_quaternion',frame=f,group=name)
    bpy.context.view_layer.update()

previous={}
max_drift=0
for f,pose in source.items():
    scene.frame_set(f)
    t=min(1,(f-380)/22)
    w=t*t*(3-2*t)
    if f>402:
        t=(f-402)/39
        w-=.031*16*t*t*(1-t)*(1-t)
    hip=bones['Pelvis']
    hip.matrix=Matrix.Translation((0,.196*w,-.238*w)) @ pose['Pelvis']
    hip.keyframe_insert('location',frame=f,group='Pelvis')
    bpy.context.view_layer.update()
    # Counterbalance the rearward hip travel. Let both arms hang freely beside the knees.
    for name,angle in (('Spine',8),('Chest',15),('UpperArm.L',4),('UpperArm.R',3)):
        put(name,Quaternion((1,0,0),radians(angle*w)) @ pose[name].to_quaternion())
    for thigh,shin,foot in legs:
        a,k,b=(pose[n].translation for n in (thigh,shin,foot))
        start=bones[thigh].head.copy()
        direction=b-start
        distance=direction.length
        direction.normalize()
        pole=k-a
        pole-=(b-a).normalized()*pole.dot((b-a).normalized())
        pole.normalize()
        # Gradually aim forward as the knees bend, preserving the original lateral offset.
        pole= pole.lerp(Vector((.10 if thigh.endswith('L') else -.10,-1,0)),min(1,w*3))
        pole-=direction*direction.dot(pole)
        reach=(distance**2+(k-a).length_squared-(b-k).length_squared)/(2*distance)
        knee=start+reach*direction+sqrt(max(0,(k-a).length_squared-reach**2))*pole.normalized()
        put(thigh,(k-a).rotation_difference(knee-start) @ pose[thigh].to_quaternion())
        put(shin,(b-k).rotation_difference(b-knee) @ pose[shin].to_quaternion())
        put(foot,pose[foot].to_quaternion())
        max_drift=max(max_drift,(bones[foot].head-b).length)
assert max_drift<.0001,max_drift
for f in (380,392,402,421,441):
    scene.frame_set(f)
    print('BRACE',f,'head',bones['Head'].head,'wrist',bones['Hand.L'].head,'knee',bones['Shin.L'].head)
print('Maximum ankle drift',max_drift)
scene.timeline_markers.new('Brace / weight',frame=402)
scene.frame_set(1)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(Path(__file__).with_name('Inspector-Recovery.blend')))
