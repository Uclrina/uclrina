"""Regenerate the two planted residents into a fresh review directory."""
import random
import sys
from pathlib import Path


def build_pair(human=False):
    from meshkit import finish
    from encore import clown
    from lodge import stag
    for index, key, make in ((5, 'Hollow', clown), (6, 'Veil', stag)):
        random.seed(317493 + index)
        if human:
            from residents import pierrot, hart
            make(pierrot if index==5 else hart)
        else:
            make()
        finish(index, key)


def stage(target):
    import bpy
    if not bpy.app.background:
        raise RuntimeError('Use a separate Blender background process')
    target.mkdir(parents=True, exist_ok=False)
    home = Path(__file__).resolve().parent
    sys.path.insert(0, str(home))
    # Import first. meshkit starts from an empty scene.
    import meshkit
    meshkit.out = target
    bpy.ops.wm.open_mainfile(filepath=str(home / 'Residents.blend'))
    bpy.ops.object.select_all(action='DESELECT')
    scene = bpy.context.scene
    placement = {}
    for name in ('Hollow', 'Veil'):
        ob = scene.objects[name]
        rig = scene.objects[name + 'Rig']
        assert ob.parent == rig
        placement[name] = rig.matrix_world.copy()
        mesh, arm, action = ob.data, rig.data, rig.animation_data.action
        assert mesh.users == arm.users == 1
        bpy.data.objects.remove(ob, do_unlink=True)
        bpy.data.objects.remove(rig, do_unlink=True)
        bpy.data.meshes.remove(mesh)
        bpy.data.armatures.remove(arm)
        if action.users == 0:
            bpy.data.actions.remove(action)
    assert not bpy.context.selected_objects
    build_pair(human=True)
    for name, matrix in placement.items():
        rig = scene.objects[name + 'Rig']
        assert len(rig.pose.bones) == 10
        rig.matrix_world = matrix
    scene.frame_end = 145
    scene.frame_set(1)
    bpy.ops.wm.save_as_mainfile(filepath=str(target / 'Residents.blend'))


if __name__ == '__main__':
    stage(Path(sys.argv[sys.argv.index('--') + 1]).resolve())
