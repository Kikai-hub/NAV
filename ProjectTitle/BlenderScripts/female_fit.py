"""The female warrior on the hero's skeleton, keeping HER proportions (2026-12-06: the first fit moved her joints
onto the Bogatyr's, so her shoulders spread to his width). Her bones keep their own joint positions; each is only
turned to the Bogatyr bone's direction (so the shared animations bend her the same way), the mesh is baked in that
pose and bound to a copy of HIS armature whose joints are moved to hers (his bone frames, her lengths). In Unity
CharacterAppearanceView puts her bone offsets on the hero's skeleton when the female body is shown.
Then the waist fix (fix_waist.py). blender -b --python female_fit.py -- <out.fbx>"""
import bpy, sys, glob
from mathutils import Vector, Matrix
exec(open(r"C:/Users/andre/AppData/Local/Temp/claude/s/391432359608/scratchpad/tripo_prepare.py").read())
exec(open(r"C:/Users/andre/AppData/Local/Temp/claude/s/391432359608/scratchpad/fix_waist.py").read())
dst = sys.argv[sys.argv.index("--") + 1]
clear()
bpy.ops.import_scene.fbx(filepath=OUT + "/Hero_Bogatyr_v2.fbx")
male = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
for o in [o for o in bpy.data.objects if o.type == 'MESH']:
    bpy.data.objects.remove(o, do_unlink=True)
male.name = "MaleArm"
mmw = male.matrix_world.copy()
mhead = {b.name: mmw @ b.head_local for b in male.data.bones}
mdir = {b.name: (mmw @ b.tail_local) - (mmw @ b.head_local) for b in male.data.bones}

before = set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=glob.glob(ROOT + "/female warrior/*.fbx")[0])
new = [o for o in bpy.data.objects if o not in before]
farm = [o for o in new if o.type == 'ARMATURE'][0]
fmesh = [o for o in new if o.type == 'MESH'][0]
for b in farm.data.bones:
    if b.name in MAP:
        b.name = "mixamorig:" + MAP[b.name]
bpy.context.view_layer.update()
k = mhead["mixamorig:Hips"].z / (farm.matrix_world @ farm.data.bones["mixamorig:Hips"].head_local).z
farm.scale = farm.scale * k
bpy.context.view_layer.update()
bpy.ops.object.select_all(action='DESELECT')
farm.select_set(True); fmesh.select_set(True)
bpy.context.view_layer.objects.active = farm
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
print("FF scale", round(k, 3))

# turn each of her bones to his bone's direction (parents first), joints stay hers
fmw = farm.matrix_world.copy(); fmwi = fmw.inverted()
bpy.context.view_layer.objects.active = farm
bpy.ops.object.mode_set(mode='POSE')
def depth(b):
    d = 0
    while b.parent:
        b = b.parent; d += 1
    return d
for pb in sorted(farm.pose.bones, key=lambda p: depth(p.bone)):
    if pb.name not in mdir:
        continue
    bpy.context.view_layer.update()
    h = fmw @ pb.head; t = fmw @ pb.tail
    q = (t - h).rotation_difference(mdir[pb.name])
    R = fmwi.to_3x3() @ q.to_matrix() @ fmw.to_3x3()
    hl = pb.matrix.translation.copy()
    pb.matrix = Matrix.Translation(hl) @ R.to_4x4() @ Matrix.Translation(-hl) @ pb.matrix
bpy.context.view_layer.update()
fhead = {pb.name: fmw @ pb.head for pb in farm.pose.bones}
bpy.ops.object.mode_set(mode='OBJECT')
bpy.context.view_layer.objects.active = fmesh
for m in list(fmesh.modifiers):
    if m.type == 'ARMATURE':
        bpy.ops.object.modifier_apply(modifier=m.name)
w = fmesh.matrix_world.copy(); fmesh.parent = None; fmesh.matrix_world = w
bpy.data.objects.remove(farm, do_unlink=True)

# his armature, her joints
bpy.context.view_layer.objects.active = male
bpy.ops.object.mode_set(mode='EDIT')
mwi = male.matrix_world.inverted()
moved = 0
for eb in male.data.edit_bones:
    eb.use_connect = False
for eb in male.data.edit_bones:
    if eb.name in fhead and eb.name != "mixamorig:Hips" or eb.name == "mixamorig:Hips":
        if eb.name not in fhead:
            continue
        v = eb.tail - eb.head
        eb.head = mwi @ fhead[eb.name]
        eb.tail = eb.head + v
        moved += 1
bpy.ops.object.mode_set(mode='OBJECT')
male.name = "Armature"; male.data.name = "Armature"
fmesh.name = "Hero_FemaleBody"
mod = fmesh.modifiers.new("Armature", 'ARMATURE'); mod.object = male
w = fmesh.matrix_world.copy(); fmesh.parent = male; fmesh.matrix_world = w
print("FF moved joints", moved, "groups", len(fmesh.vertex_groups))
for n in ("mixamorig:LeftArm", "mixamorig:RightArm", "mixamorig:LeftShoulder", "mixamorig:Head"):
    print("FF", n, "male", [round(x, 3) for x in mhead[n]], "female", [round(x, 3) for x in fhead[n]])

# waist (2026-12-05 fix, arm-safe)
smooth_waist(fmesh, 0.60, 0.80, radius=0.06, iters=5, pad=0.04)
isl = sorted(islands_of(fmesh), key=len, reverse=True)
print("FF islands", [len(i) for i in isl[:5]])
snap_edges(fmesh, isl[3], bvh_of(fmesh, set(isl[0])), bvh_of(fmesh, set(isl[1])), reach=0.025, gap=0.0015)
export(dst)
print("FF exported", dst)
