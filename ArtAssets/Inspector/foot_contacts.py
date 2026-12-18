"""Read the existing gait tracks in Inspector-FieldActions.blend. No mesh or pose edits."""
import bpy, json
from pathlib import Path

def measure(scene,meta):
    rig=scene.objects['InspectorRig']
    original=scene.frame_current
    try:
        for prefix in ('walk','run'):
            count=meta[prefix+'Frames']
            strikes=[]
            for first in meta[prefix+'Starts']:
                z=[[],[]]
                for j in range(count):
                    scene.frame_set(first+j)
                    for i,side in enumerate(('R','L')):
                        bone=rig.pose.bones['Foot.'+side]
                        z[i].append((rig.matrix_world@bone.tail).z)
                for side,height in zip(('R','L'),z):
                    # Start at maximum clearance and search across the loop boundary.
                    lift=height.index(max(height))
                    assert max(height)-min(height)>.04
                    contact=next((lift+k)%count for k in range(1,count)
                                 if height[(lift+k)%count]<=min(height)+.003)
                    strikes.append(contact)
                    print('CONTACT',prefix,first,side,contact,count)
                spacing=(strikes[-1]-strikes[-2])%count
                assert .28*count<spacing<.72*count
            meta[prefix+'Contacts']=strikes
    finally:
        scene.frame_set(original)

if __name__=='__main__':
    src=Path(__file__).resolve().parents[2]/'ShiftInspection/Assets/Resources/B2Preview/Inspector-FieldMotion.json'
    meta=json.loads(src.read_text())
    measure(bpy.context.scene,meta)
    src.write_text(json.dumps(meta,separators=(',',':')))
