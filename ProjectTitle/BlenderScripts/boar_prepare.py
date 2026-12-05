"""The boar (Tripo, 2026-12-06) onto the pack dog rig (Dog_001_rig, as the wolf): turned head -Y, scaled to the
dog's body length, feet on z=0; the neck/head joints moved onto the boar's low, forward head (by their share of
the way from the shoulders to the snout, at the mesh's midline height there); albedo saved. Then fit_animal.py
(joints mode) puts the leg joints into the legs and skins it."""
import bpy, math, mathutils
from mathutils import Vector, Matrix
exec(open(r"C:/Users/andre/AppData/Local/Temp/claude/s/391432359608/scratchpad/tripo_prepare.py").read())
clear()
bpy.ops.import_scene.fbx(filepath=OUT + "/Wolf_NAV.fbx")
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
for o in [o for o in bpy.data.objects if o.type == 'MESH']:
    bpy.data.objects.remove(o, do_unlink=True)
mw = arm.matrix_world.copy(); mwi = mw.inverted()
heads = {b.name: mw @ b.head_local for b in arm.data.bones}
tails = {b.name: mw @ b.tail_local for b in arm.data.bones}
dog_front = min(min(h.y for h in heads.values()), min(t.y for t in tails.values()))
dog_back = max(h.y for h in heads.values())
before = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=ROOT + "/boar/boar.glb")
boar = [o for o in bpy.data.objects if o not in before and o.type == 'MESH'][0]
for o in [o for o in bpy.data.objects if o not in before and o != boar]:
    if o.type != 'MESH':
        w = boar.matrix_world.copy(); boar.parent = None; boar.matrix_world = w
for o in [o for o in bpy.data.objects if o not in before and o != boar]:
    bpy.data.objects.remove(o, do_unlink=True)
# head +X -> -Y
boar.matrix_world = Matrix.Rotation(-math.pi / 2, 4, 'Z') @ boar.matrix_world
bpy.context.view_layer.update()
bpy.ops.object.select_all(action='DESELECT'); boar.select_set(True); bpy.context.view_layer.objects.active = boar
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
vs = [v.co for v in boar.data.vertices]
length = max(v.y for v in vs) - min(v.y for v in vs)
k = (dog_back - dog_front + 0.15) / length
for v in boar.data.vertices:
    v.co *= k
vs = [v.co for v in boar.data.vertices]
cy = (max(v.y for v in vs) + min(v.y for v in vs)) / 2
dy = (dog_back + dog_front) / 2 - cy
gz = min(v.z for v in vs)
for v in boar.data.vertices:
    v.co.y += dy; v.co.z -= gz
vs = [v.co.copy() for v in boar.data.vertices]
snout = min(v.y for v in vs)
print("BOAR scale", round(k, 3), "bbox", [round(min(v[i] for v in vs), 3) for i in range(3)], [round(max(v[i] for v in vs), 3) for i in range(3)])

def mid_z(y, band=0.03):
    pts = [v for v in vs if abs(v.y - y) < band and abs(v.x) < 0.08]
    if not pts:
        return None
    return (min(p.z for p in pts) + max(p.z for p in pts)) / 2

head_chain = ["spine.006", "spine.007", "spine.008", "scull"]
y0 = heads[head_chain[0]].y
y_tip = tails["scull"].y
new = {}
for n in head_chain + ["jaw"]:
    if n not in heads:
        continue
    t = (heads[n].y - y0) / (y_tip - y0) if y_tip != y0 else 0
    y = y0 + t * (snout + 0.04 - y0)
    z = mid_z(y)
    if z is not None:
        new[n] = Vector((heads[n].x, y, z))
if "jaw" in new and "scull" in new:
    new["jaw"] = new["scull"] + Vector((0, -0.04, -0.05))
for side, s in (("L", 1), ("R", -1)):
    n = "ear." + side
    if n in heads and "scull" in new:
        top = max(v.z for v in vs if abs(v.y - new["scull"].y) < 0.08)
        new[n] = Vector((0.06 * s, new["scull"].y + 0.05, top - 0.03))
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='EDIT')
for b in arm.data.edit_bones:
    b.use_connect = False
for n, p in new.items():
    b = arm.data.edit_bones[n]; v = b.tail - b.head
    b.head = mwi @ p; b.tail = b.head + v
    print("BOAR", n, [round(x, 3) for x in heads[n]], "->", [round(x, 3) for x in p])
bpy.ops.object.mode_set(mode='OBJECT')
# albedo
for m in boar.data.materials:
    node = next((n for n in m.node_tree.nodes if n.type == 'TEX_IMAGE'), None) if m and m.use_nodes else None
    if node and node.image:
        node.image.filepath_raw = ROOT + "/boar/Boar_Albedo.png"; node.image.file_format = 'PNG'; node.image.save()
        print("BOAR albedo saved", node.image.size[:])
        break
boar.name = "Boar_Body"
w = boar.matrix_world.copy(); boar.parent = arm; boar.matrix_world = w
boar.modifiers.new("Armature", 'ARMATURE').object = arm
export("Boar_raw.fbx")
print("BOAR exported")
