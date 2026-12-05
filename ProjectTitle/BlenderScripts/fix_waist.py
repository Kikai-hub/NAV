import bpy, mathutils

def smooth_waist(mesh, z0, z1, radius=0.045, iters=4, pad=None, skip=("Arm", "Hand", "Shoulder")):
    """Spatial (cross-island) weight smoothing in the band z0..z1 (world): the torso skin, the waistband and the
    sash get the same blended Hips/Spine weights, so no gap opens between them when the spine bends."""
    mw = mesh.matrix_world
    verts = mesh.data.vertices
    pos = [mw @ v.co for v in verts]
    kd = mathutils.kdtree.KDTree(len(verts))
    for i, p in enumerate(pos):
        kd.insert(p, i)
    kd.balance()
    names = {g.index: g.name for g in mesh.vertex_groups}
    w = [{g.group: g.weight for g in v.groups if g.weight > 0} for v in verts]
    pad = radius * 2 if pad is None else pad
    # Vertices that follow the arms (the chest's sides by the armpits) neither feed nor take the blend
    # (2026-12-05: without this the female's chest took arm weights and was squeezed with the arms down).
    armish = set(i for i, ws in enumerate(w) if sum(x for g, x in ws.items() if any(k in names[g] for k in skip)) > 0.02)
    band = [i for i, p in enumerate(pos) if z0 - pad <= p.z <= z1 + pad and i not in armish]
    inband = set(band)
    for _ in range(iters):
        new = {}
        for i in band:
            acc = {}
            near = kd.find_range(pos[i], radius)
            tot = 0.0
            for (_, j, d) in near:
                if j not in inband:
                    continue
                k = 1.0 - d / radius
                tot += k
                for g, x in w[j].items():
                    acc[g] = acc.get(g, 0.0) + x * k
            if tot > 0:
                new[i] = {g: x / tot for g, x in acc.items()}
        for i, nw in new.items():
            z = pos[i].z
            f = 1.0 if z0 <= z <= z1 else max(0.0, 1.0 - (min(abs(z - z0), abs(z - z1)) / pad))
            keys = set(nw) | set(w[i])
            w[i] = {g: w[i].get(g, 0.0) * (1 - f) + nw.get(g, 0.0) * f for g in keys}
    changed = 0
    for i in band:
        top = sorted(w[i].items(), key=lambda t: -t[1])[:4]
        s = sum(x for _, x in top)
        if s <= 0:
            continue
        for g in list(v.group for v in verts[i].groups):
            mesh.vertex_groups[g].remove([i])
        for g, x in top:
            if x / s > 0.001:
                mesh.vertex_groups[g].add([i], x / s, 'REPLACE')
        changed += 1
    return changed

import bmesh
from mathutils.bvhtree import BVHTree

def islands_of(mesh):
    bm = bmesh.new(); bm.from_mesh(mesh.data); bm.verts.ensure_lookup_table()
    seen = set(); out = []
    for v in bm.verts:
        if v.index in seen: continue
        st = [v]; seen.add(v.index); isl = []
        while st:
            x = st.pop(); isl.append(x.index)
            for e in x.link_edges:
                o = e.other_vert(x)
                if o.index not in seen: seen.add(o.index); st.append(o)
        out.append(isl)
    bm.free()
    return out

def bvh_of(mesh, vset):
    vs = [v.co.copy() for v in mesh.data.vertices]
    polys = [list(p.vertices) for p in mesh.data.polygons if p.vertices[0] in vset]
    return BVHTree.FromPolygons(vs, polys)

def snap_edges(mesh, band, top_target, bottom_target, reach=0.02, gap=0.002):
    """Pulls the band's top edge onto top_target's surface and its bottom edge onto bottom_target's (local coords)."""
    zs = [mesh.data.vertices[i].co.z for i in band]
    ztop, zbot = max(zs), min(zs)
    moved = 0
    for i in band:
        v = mesh.data.vertices[i]
        for tree, d in ((top_target, ztop - v.co.z), (bottom_target, v.co.z - zbot)):
            if tree is None or d > reach: continue
            hit = tree.find_nearest(v.co)
            if hit[0] is None: continue
            loc, nrm = hit[0], hit[1]
            f = 1.0 - d / reach
            v.co = v.co.lerp(loc + nrm * gap, f)
            moved += 1
    mesh.data.update()
    return moved

import math

def arms_down(arm, ang=70):
    """Arms from the T-pose down along the body (both sides), for checking the chest with the arms down."""
    for side in ("Left", "Right"):
        pb = arm.pose.bones["mixamorig:" + side + "Arm"]
        pb.rotation_mode = 'XYZ'
        best = None
        for a in (ang, -ang):
            pb.rotation_euler = (math.radians(a), 0, 0)
            bpy.context.view_layer.update()
            z = (arm.matrix_world @ arm.pose.bones["mixamorig:" + side + "Hand"].head).z
            if best is None or z < best[0]:
                best = (z, a)
        pb.rotation_euler = (math.radians(best[1]), 0, 0)
    bpy.context.view_layer.update()

def evaluated(mesh):
    dg = bpy.context.evaluated_depsgraph_get()
    ev = mesh.evaluated_get(dg)
    return [ev.matrix_world @ v.co for v in ev.data.vertices]

def compare(a, b, mesh, z0, z1):
    idx = [i for i, v in enumerate(mesh.data.vertices) if z0 <= v.co.z <= z1]
    d = [(a[i] - b[i]).length for i in idx]
    return len(idx), round(max(d), 4), round(sum(d) / len(d), 4)
