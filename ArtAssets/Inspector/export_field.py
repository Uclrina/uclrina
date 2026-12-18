"""Run via blender -b Inspector-Recovery.blend --python-exit-code 1 -P export_field.py."""
import bpy
import json
from pathlib import Path

if not bpy.app.background:
    raise RuntimeError("Use a disposable background session for the FBX visibility bake")
s = bpy.context.scene
folder = Path(__file__).resolve().parents[2]/'ShiftInspection/Assets/Resources/B2Preview'
motion = folder/'Inspector-FieldMotion.json'
meta = json.loads(motion.read_text())
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
from foot_contacts import measure
measure(s,meta)
assert s.render.fps == meta['fps'] and s.frame_start == 1
assert s.frame_end >= meta['runStarts'][-1]+meta['runFrames']
keys = list(s.objects['Inspector_Arms'].data.shape_keys.key_blocks)[1:]
assert [k.name for k in keys] == meta['morphNames']
if s.frame_end>=441:
    meta.update(distressStart=380,distressHold=402,distressEnd=441)
meta.pop('headDrop',None)
if s.timeline_markers.get('Brace / weight'):
    head=s.objects['InspectorRig'].pose.bones['Head']
    heights=[]
    for frame in range(380,442):
        s.frame_set(frame)
        heights.append(head.head.z)
    meta['headDrop']=[round(heights[0]-z,6) for z in heights]
    assert .28<max(meta['headDrop'])<.45
if s.frame_end>=476:
    meta.update(serviceStart=448,serviceContact=470,servicePress=476)
if s.frame_end>=556 and s.timeline_markers.get("Aid / Ready"):
    meta.update(aidStart=484,aidEnd=556)
else:
    meta.pop('aidStart',None)
    meta.pop('aidEnd',None)
meta['morphWeights'] = []
for frame in range(1,meta['radioLast']+1):
    s.frame_set(frame)
    meta['morphWeights'].extend(round(k.value,6) for k in keys)

# Hidden meshes can retain a stale world matrix. Unity controls visibility.
for item in s.objects:
    if item.type == 'MESH' and item.animation_data:
        curves = item.animation_data.action.fcurves
        assert all(c.data_path in ('hide_render','hide_viewport') for c in curves), item.name
        item.animation_data_clear()
        item.hide_viewport = item.hide_render = False
s.frame_set(1)
bpy.context.view_layer.update()
for ob in s.objects:
    if ob.type == 'MESH' and ob.modifiers and not any(m.type == 'ARMATURE' for m in ob.modifiers):
        mesh = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        ob.modifiers.clear()
        ob.data = mesh
# Bake the same modifiers on Basis and each corrective. Keep the original
# finger topology: subdivision interpolates unrelated bone weights at the grip.
# Keep skin weights and all three UV sets. Unity drives these keys from the JSON.
def bake_tailoring(ob):
    arm=next(m for m in ob.modifiers if m.type=='ARMATURE')
    arm.show_viewport=False
    shapes=ob.data.shape_keys
    if shapes:
        shapes.animation_data_clear()
        for k in shapes.key_blocks:k.value=0
    def evaluate():
        bpy.context.view_layer.update()
        graph=bpy.context.evaluated_depsgraph_get()
        return bpy.data.meshes.new_from_object(ob.evaluated_get(graph),preserve_all_data_layers=True,depsgraph=graph)
    base=evaluate()
    deltas=[]
    if shapes:
        for k in list(shapes.key_blocks)[1:]:
            k.value=1
            tmp=evaluate()
            assert len(tmp.vertices)==len(base.vertices)
            deltas.append((k.name,[v.co.copy() for v in tmp.vertices]))
            bpy.data.meshes.remove(tmp)
            k.value=0
    assert len(base.uv_layers)==len(ob.data.uv_layers)
    assert all(any(g.group!=ob.vertex_groups['Cloth relief'].index and g.weight>0 for g in v.groups) for v in base.vertices)
    ob.modifiers.remove(ob.modifiers['Tailored folds'])
    if ob.modifiers.get('Garment finish'):
        ob.modifiers.remove(ob.modifiers['Garment finish'])
    ob.data=base
    arm.show_viewport=True
    if deltas:
        ob.shape_key_add(name='Basis',from_mix=False)
        for name,coords in deltas:
            key=ob.shape_key_add(name=name,from_mix=False)
            for v,p in zip(key.data,coords):v.co=p
    print(ob.name,len(base.vertices),len(deltas),list(base.uv_layers.keys()))

for ob in s.objects:
    if ob.type=='MESH' and ob.modifiers.get('Tailored folds'):
        bake_tailoring(ob)
bpy.ops.export_scene.fbx(filepath=str(folder/'Inspector-FieldRig.fbx'), add_leaf_bones=False,
    use_mesh_modifiers=False, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
    bake_anim_simplify_factor=0, path_mode='STRIP')
motion.write_text(json.dumps(meta,separators=(',',':')))
