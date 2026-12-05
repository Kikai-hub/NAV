"""Fits the developer's quadruped mesh (posed mid-stride, legs narrower) to a pack rig (ithappy Deer_001 /
Dog_001) so the pack clips animate it cleanly:
 1. each leg's centre line is traced down the mesh (slices every 2 cm, tracked from the belly to the ground);
 2. a fitted skeleton F: the pack's bones, the leg joints placed on that line at the pack's length ratios,
    each bone's roll matched to the pack's;
 3. the mesh is skinned to F (automatic weights);
 4. F's leg bones are turned to the pack's rest directions and the mesh is baked in that stance (the pack's
    stance) - then the pose becomes F's rest: bone frames = the pack's, only the offsets (lengths) are ours
    (the clips' position keys are stripped in Unity).
blender -b --python fit_animal.py -- <in.fbx> <out.fbx>"""
import bpy, sys, mathutils
from mathutils import Vector, Matrix
exec(open(r"C:/Users/andre/AppData/Local/Temp/claude/s/391432359608/scratchpad/tripo_prepare.py").read())
args = sys.argv[sys.argv.index("--") + 1:]
src, dst = args[0], args[1]
mode = args[2] if len(args) > 2 else "bake"   # bake: turn to the pack stance; joints: only move the joints
clear()
bpy.ops.import_scene.fbx(filepath=src if ":" in src else OUT + "/" + src)
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
mesh = [o for o in bpy.data.objects if o.type == 'MESH'][0]
mw = arm.matrix_world.copy(); mwi = mw.inverted()
verts = [mesh.matrix_world @ v.co for v in mesh.data.vertices]
ground = min(p.z for p in verts)

CHAINS = []
for side in ("L", "R"):
    CHAINS.append(["thigh." + side, "shin." + side, "foot." + side, "toe." + side])
    CHAINS.append(["front_thigh." + side, "front_shin." + side, "front_foot." + side, "front_toe." + side])
pack = {b.name: (mw @ b.head_local, mw @ b.tail_local, (mw.to_3x3() @ b.matrix_local.to_3x3())) for b in arm.data.bones}
hips = [pack[c[0]][0] for c in CHAINS]
ys = sorted(h.y for h in hips)
mid = [p for p in verts if abs(p.x) < 0.04 and ys[0] + 0.05 < p.y < ys[-1] - 0.05]
mz = sorted(p.z for p in mid); belly = mz[len(mz) // 5]   # 20th percentile - hanging fur is not the belly
print("FIT ground", round(ground, 3), "belly", round(belly, 3))

def pack_point_at(chain, z):
    pts = [pack[n][0] for n in chain] + [Vector((pack[chain[-1]][0].x, pack[chain[-1]][0].y, ground))]
    for a, b in zip(pts, pts[1:]):
        if b.z <= z <= a.z:
            t = (a.z - z) / max(a.z - b.z, 1e-6)
            return a.lerp(b, t)
    return pts[-1]

# 1. leg centre lines
seeds = [pack_point_at(c, belly - 0.01).xy for c in CHAINS]
lines = [[pack[c[0]][0]] for c in CHAINS]
z = belly - 0.01
while z > ground + 0.005:
    sl = [p for p in verts if abs(p.z - z) < 0.012]
    groups = [[] for _ in CHAINS]
    for p in sl:
        d = [(p.xy - s).length for s in seeds]
        k = min(range(len(d)), key=lambda i: d[i])
        if d[k] < 0.16:
            groups[k].append(p)
    for k, g in enumerate(groups):
        if len(g) >= 3:
            c = sum(g, Vector()) / len(g)
            seeds[k] = c.xy
            lines[k].append(Vector((c.x, c.y, z)))
    z -= 0.02
for k, line in enumerate(lines):
    line.append(Vector((line[-1].x, line[-1].y, ground)))

def along(line, frac):
    lens = [(b - a).length for a, b in zip(line, line[1:])]
    total = sum(lens); want = frac * total; acc = 0.0
    for (a, b), l in zip(zip(line, line[1:]), lens):
        if acc + l >= want:
            return a.lerp(b, (want - acc) / max(l, 1e-6))
        acc += l
    return line[-1]

joints = {}
for k, chain in enumerate(CHAINS):
    pts = [pack[n][0] for n in chain] + [Vector((pack[chain[-1]][0].x, pack[chain[-1]][0].y, ground))]
    lens = [(b - a).length for a, b in zip(pts, pts[1:])]
    total = sum(lens); acc = 0.0
    for j, name in enumerate(chain):
        joints[name] = along(lines[k], acc / total)
        acc += lens[j]
    joints[chain[-1] + "#end"] = lines[k][-1]
    print("FIT", chain[0], "line pts", len(lines[k]), " ".join(str([round(x, 2) for x in joints[n]]) for n in chain))

# 2. fitted skeleton (edit the imported rig in place)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='EDIT')
eb = arm.data.edit_bones
for b in eb:
    b.use_connect = False
for chain in CHAINS:
    for j, name in enumerate(chain):
        b = eb[name]
        head = joints[name]
        if mode == "joints":
            v = b.tail - b.head
            b.head = mwi @ head
            b.tail = b.head + v
            continue
        tail = joints[chain[j + 1]] if j + 1 < len(chain) else joints[chain[-1] + "#end"]
        if (tail - head).length < 0.01:
            tail = head + (pack[name][1] - pack[name][0]).normalized() * 0.03
        b.head = mwi @ head
        b.tail = mwi @ tail
        b.align_roll(mwi.to_3x3() @ (pack[name][2] @ Vector((0, 0, 1))))
bpy.ops.object.mode_set(mode='OBJECT')

# 3. skin
for m in list(mesh.modifiers):
    mesh.modifiers.remove(m)
mesh.vertex_groups.clear()
w0 = mesh.matrix_world.copy(); mesh.parent = None; mesh.matrix_world = w0
# heat weighting needs connected surfaces: a generated mesh is split along its UV seams (UVs live on loops,
# so welding keeps the texture)
import bmesh
bm = bmesh.new(); bm.from_mesh(mesh.data)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005)
bm.to_mesh(mesh.data); bm.free(); mesh.data.update()
print("FIT verts after weld", len(mesh.data.vertices))
bpy.ops.object.select_all(action='DESELECT')
mesh.select_set(True); arm.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.parent_set(type='ARMATURE_AUTO')
unweighted = sum(1 for v in mesh.data.vertices if not v.groups)
print("FIT unweighted", unweighted)
if unweighted > len(mesh.data.vertices) * 0.02:
    # Heat weighting failed (fur cards crossing the body): weights by closeness to the bone segments - the 3
    # nearest deform bones, inverse distance to the 4th power.
    from mathutils.geometry import intersect_point_line
    segs = []
    for b in arm.data.bones:
        if b.name in ("Root",) or not b.use_deform:
            continue
        h = arm.matrix_world @ b.head_local; t = arm.matrix_world @ b.tail_local
        segs.append((b.name, h, t))
    mesh.vertex_groups.clear()
    groups = {n: mesh.vertex_groups.new(name=n) for n, _, _ in segs}
    mwm = mesh.matrix_world
    for v in mesh.data.vertices:
        p = mwm @ v.co
        ds = []
        for n, h, t in segs:
            q, f = intersect_point_line(p, h, t)
            f = min(max(f, 0.0), 1.0)
            ds.append(((p - h.lerp(t, f)).length + 1e-4, n))
        ds.sort()
        near = ds[:3]
        ws = [(1.0 / d ** 4, n) for d, n in near]
        s = sum(w for w, _ in ws)
        for w, n in ws:
            if w / s > 0.02:
                groups[n].add([v.index], w / s, 'REPLACE')
    print("FIT proximity weights done")

# 4. turn the legs to the pack's rest directions, bake, make it the rest
bpy.ops.object.mode_set(mode='POSE')
for chain in (CHAINS if mode == "bake" else []):
    for name in chain:
        pb = arm.pose.bones[name]
        bpy.context.view_layer.update()
        head = pb.matrix.translation.copy()
        rot = (mwi.to_3x3() @ pack[name][2]).to_4x4()
        pb.matrix = Matrix.Translation(head) @ rot
        bpy.context.view_layer.update()
bpy.ops.object.mode_set(mode='OBJECT')
bpy.context.view_layer.objects.active = mesh
for m in mesh.modifiers:
    if m.type == 'ARMATURE':
        bpy.ops.object.modifier_apply(modifier=m.name)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='POSE')
bpy.ops.pose.armature_apply(selected=False)
bpy.ops.object.mode_set(mode='OBJECT')
mod = mesh.modifiers.new("Armature", 'ARMATURE'); mod.object = arm
w1 = mesh.matrix_world.copy(); mesh.parent = arm
mesh.matrix_world = w1
vs = [mesh.matrix_world @ v.co for v in mesh.data.vertices]
print("FIT baked bbox", [round(min(p[i] for p in vs), 3) for i in range(3)], [round(max(p[i] for p in vs), 3) for i in range(3)])
export(dst)
print("FIT exported", dst)
