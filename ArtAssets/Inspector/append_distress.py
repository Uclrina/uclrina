"""Run on the 373-frame source rig once, before export_field.py.
Reserve the original hand, equipment and gait ranges. Feet and pelvis stay planted.
"""
import bpy
from math import radians
from mathutils import Quaternion
from pathlib import Path
s=bpy.context.scene
if s.frame_end!=373:raise RuntimeError("Expected original 373-frame field timeline")
rig=bpy.data.objects['InspectorRig']
bones=rig.pose.bones
s.frame_set(1)
# Each angle is relative to the parent. Convert the horizontal armature axis
# to the bone's local rest axes to avoid roll in the neck and fingers.
degrees={'Spine':8,'Chest':10,'Neck':10,'Head':12,'UpperArm.L':-17,'UpperArm.R':-19,
         'Forearm.L':-4,'Forearm.R':-9}
for n in ("Pelvis","Thigh.R","Shin.R","Foot.R","Thigh.L","Shin.L","Foot.L","Hand.R","Hand.L"):
    degrees[n]=0
hip=bones["Pelvis"].location.copy()
base={n:bones[n].rotation_quaternion.copy() for n in degrees}
axis={n:bones[n].matrix.to_quaternion().inverted() for n in degrees}
s.frame_set(373)
for n in degrees:bones[n].keyframe_insert('rotation_quaternion',frame=373,group=n)
bones["Pelvis"].keyframe_insert("location",frame=373,group="Pelvis")
s.frame_end=441
for f,weight in [(380,0),(385,.09),(396,.84),(402,1),(421,.92),(441,1)]:
    bones["Pelvis"].location=hip
    bones["Pelvis"].keyframe_insert("location",frame=f,group="Pelvis")
    for n,angle in degrees.items():
        b=bones[n]
        q=Quaternion((1,0,0),radians(angle*weight))
        b.rotation_quaternion=base[n] @ axis[n] @ q @ axis[n].inverted()
        b.keyframe_insert('rotation_quaternion',frame=f,group=n)
s.timeline_markers.new('Distress / lower shoulders',frame=380)
s.timeline_markers.new('Distress / breathing',frame=402)
s.frame_set(1)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(Path(__file__).with_name('Inspector-FieldActions.blend')))
