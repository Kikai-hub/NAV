"""The developer's resident bodies (2026-12-18): Tripo FBX with a Mixamo skeleton whose armature
carries scale 0.01 - Unity's Humanoid then puts the hips ~90 m up. Re-export with the scale applied
and the body at its height (m), bones untouched.

blender -b --factory-startup --python npc_prepare.py -- <source folder with <Name>/*.fbx> <Assets/NAV/Art/Models/Npc>
"""
import bpy, glob, os, sys

BODIES = {"HerbalistF": 1.68, "WoodcutterM": 1.78, "WoodcutterF": 1.68, "HunterM": 1.78, "HunterF": 1.68, "CarpenterM": 1.78}


def clear():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for coll in (bpy.data.armatures, bpy.data.meshes, bpy.data.materials, bpy.data.images):
        for item in list(coll):
            coll.remove(item)


def prepare(src_root, dst_root, name, height):
    clear()
    bpy.ops.import_scene.fbx(filepath=glob.glob(os.path.join(src_root, name, "*.fbx"))[0])
    arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
    mesh = [o for o in bpy.data.objects if o.type == 'MESH'][0]
    bpy.context.view_layer.update()
    zs = [(mesh.matrix_world @ v.co).z for v in mesh.data.vertices]
    factor = height / (max(zs) - min(zs))
    for o in [o for o in bpy.data.objects if o.parent is None]:
        o.scale = o.scale * factor
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='SELECT')
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    arm.name = "Armature"
    arm.data.name = "Armature"
    mesh.name = "Body"
    out = os.path.join(dst_root, name, "Npc_" + name + ".fbx")
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=out, use_selection=True, apply_unit_scale=True,
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, bake_anim=False,
                             path_mode='STRIP', embed_textures=False, primary_bone_axis='Y', secondary_bone_axis='X',
                             armature_nodetype='NULL')
    bpy.context.view_layer.update()
    zs = [(mesh.matrix_world @ v.co).z for v in mesh.data.vertices]
    return f"{name}: height {max(zs) - min(zs):.2f}, armature scale {tuple(round(s, 3) for s in arm.scale)}"


args = sys.argv[sys.argv.index("--") + 1:]
for body, h in BODIES.items():
    print("RESULT " + prepare(args[0], args[1], body, h))
