import bpy, glob

MAP = {"Hips": "Hips", "Spine": "Spine", "Chest": "Spine1", "UpperChest": "Spine2", "Neck": "Neck", "Head": "Head",
       "Left_Eye": "LeftEye", "Right_Eye": "RightEye"}
for s, m in (("Left_", "Left"), ("Right_", "Right")):
    MAP.update({s + "Shoulder": m + "Shoulder", s + "UpperArm": m + "Arm", s + "LowerArm": m + "ForeArm", s + "Hand": m + "Hand",
                s + "UpperLeg": m + "UpLeg", s + "LowerLeg": m + "Leg", s + "Foot": m + "Foot", s + "Toes": m + "ToeBase",
                s + "ToesEnd": m + "Toe_End"})
    for f in ("Thumb", "Index", "Middle", "Ring", "Pinky"):
        for i, part in enumerate(("Proximal", "Intermediate", "Distal", "DistalEnd")):
            MAP[s + f + part] = m + "Hand" + f + str(i + 1)

ROOT = r"C:/Users/andre/AppData/Local/Temp/claude/s/391432359608/scratchpad/models"
OUT = r"C:/Users/andre/AppData/Local/Temp/claude/s/391432359608/scratchpad/export"


def clear():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for a in list(bpy.data.armatures):
        bpy.data.armatures.remove(a)
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)


def export(outname):
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=OUT + "/" + outname, use_selection=True, apply_unit_scale=True,
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, bake_anim=False,
                             path_mode='STRIP', embed_textures=False, primary_bone_axis='Y', secondary_bone_axis='X',
                             armature_nodetype='NULL')


def prepare(folder, height, outname, mesh_name="Body"):
    """Tripo humanoid -> mixamorig bone names, scaled to height (m), exported for Unity."""
    clear()
    bpy.ops.import_scene.fbx(filepath=glob.glob(ROOT + "/" + folder + "/*.fbx")[0])
    arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
    mesh = [o for o in bpy.data.objects if o.type == 'MESH'][0]
    for b in arm.data.bones:
        if b.name in MAP:
            b.name = "mixamorig:" + MAP[b.name]
    bpy.context.view_layer.update()
    zs = [(mesh.matrix_world @ v.co).z for v in mesh.data.vertices]
    arm.scale = arm.scale * (height / (max(zs) - min(zs)))
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    arm.name = "Armature"
    arm.data.name = "Armature"
    mesh.name = mesh_name
    export(outname)
    zs = [(mesh.matrix_world @ v.co).z for v in mesh.data.vertices]
    return f"{outname}: height {max(zs) - min(zs):.2f}, unmapped {[b.name for b in arm.data.bones if not b.name.startswith('mixamorig:')]}"
