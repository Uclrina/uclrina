"""Append the two short 'come back' gestures to the service master.
blender -b Inspector-FieldActions.blend -P append_aid.py -- Inspector-Aid.blend
"""
import bpy
import sys
from pathlib import Path
from math import sqrt
from mathutils import Vector

dest=Path(sys.argv[sys.argv.index('--')+1]).resolve()
s=bpy.context.scene
if s.frame_end!=476 or dest.exists(): raise RuntimeError("Expected 476 frames and a new destination")
bones=s.objects['InspectorRig'].pose.bones
arm,fore,hand=[bones[n+'.R'] for n in ('UpperArm','Forearm','Hand')]
s.frame_set(1)
idle={b.name:b.rotation_quaternion.copy() for b in bones}
hip=bones['Pelvis'].location.copy()
# Uncurl toward the previous phalanx in each finger's own bending plane.
# The thumb stays in its neutral glove pose, clear of the moving fingers.
extend={}
for finger in ('Index','Middle','Ring','Pinky'):
    for joint in (2,3):
        digit=bones[f'{finger}0{joint}.R']
        ref=digit.parent
        q=digit.matrix.to_quaternion()
        swing=(digit.tail-digit.head).rotation_difference(ref.tail-ref.head)
        extend[digit.name]=idle[digit.name] @ q.inverted() @ swing @ q
def rotate(b,tip):
    local=b.matrix.to_quaternion()
    swing=(b.tail-b.head).rotation_difference(tip-b.head)
    b.rotation_quaternion=b.rotation_quaternion @ local.inverted() @ swing @ local
    bpy.context.view_layer.update()

def pose(target):
    # The elbow stays on the outside. Keep the wrist in its rest pose.
    shoulder=arm.head.copy()
    delta=target-shoulder
    d=delta.length
    axis=delta.normalized()
    pole=Vector((-.52,0,-1))
    outside=(pole-axis*pole.dot(axis)).normalized()
    a,b=arm.length,fore.length
    if not abs(a-b)<d<a+b-.003: raise ValueError(d)
    x=(a*a-b*b+d*d)/(2*d)
    rotate(arm,shoulder+x*axis+sqrt(a*a-x*x)*outside)
    rotate(fore,target)
    assert (hand.head-target).length<.0005

s.frame_end=556
for f,target in [(484,None),(494,(-.333,-.164,1.045)),(503,(-.304,-.357,1.235)),
                 (510,(-.278,-.403,1.302)),(519,(-.258,-.317,1.432)),
                 (531,(-.276,-.407,1.321)),(541,(-.245,-.321,1.443)),
                 (550,(-.278,-.398,1.292)),(556,(-.302,-.363,1.245))]:
    s.frame_set(f)
    bones['Pelvis'].location=hip
    bones['Pelvis'].keyframe_insert('location',frame=f,group='Pelvis')
    for b in bones:b.rotation_quaternion=idle[b.name]
    weight={484:0,494:.18,503:.54,510:.72,519:.34,531:.72,541:.34,550:.62,556:.54}[f]
    for name,opened in extend.items():
        bones[name].rotation_quaternion=idle[name].slerp(opened,weight)
    bpy.context.view_layer.update()
    if target:pose(Vector(target))
    for b in bones:b.keyframe_insert('rotation_quaternion',frame=f,group=b.name)
for f in range(484,557):
    s.frame_set(f)
    for b in bones:
        if b.name in extend:
            assert abs(b.rotation_quaternion.normalized().dot(idle[b.name].normalized()))>.89
        elif b not in (arm,fore):
            assert abs(b.rotation_quaternion.normalized().dot(idle[b.name].normalized()))>.99999, b.name
    assert hand.head.x<-.19
for f,n in ((484,'Ready'),(510,'Offer'),(519,'First lift'),(541,'Second lift'),(556,'Release')):
    s.timeline_markers.new('Aid / '+n,frame=f)
print('AID PASS 73 samples',len(bones),'bones',len(s.objects['Inspector_Arms'].data.vertices),'arm vertices')
s.frame_set(1)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(dest))
