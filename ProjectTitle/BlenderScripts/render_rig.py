import bpy, sys, math, mathutils
exec(open(r"C:/Users/andre/AppData/Local/Temp/claude/s/391432359608/scratchpad/tripo_prepare.py").read())
args = sys.argv[sys.argv.index("--") + 1:]
src, png = args[0], args[1]
clear()
bpy.ops.import_scene.fbx(filepath=src if ":" in src else OUT + "/" + src)
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
mesh = [o for o in bpy.data.objects if o.type == 'MESH'][0]
mat = bpy.data.materials.new("m"); mat.diffuse_color = (0.6, 0.6, 0.6, 0.35)
mesh.data.materials.clear(); mesh.data.materials.append(mat)
red = bpy.data.materials.new("r"); red.diffuse_color = (1, 0.1, 0.1, 1)
for b in arm.data.bones:
    p = arm.matrix_world @ b.head_local
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.025, location=p)
    s = bpy.context.active_object; s.data.materials.append(red); s.show_in_front = True
vs = [mesh.matrix_world @ v.co for v in mesh.data.vertices]
c = sum(vs, mathutils.Vector()) / len(vs)
size = max(max(p[i] for p in vs) - min(p[i] for p in vs) for i in range(3))
scene = bpy.context.scene
scene.render.engine = 'BLENDER_WORKBENCH'
scene.display.shading.color_type = 'MATERIAL'
scene.display.shading.show_xray = True
scene.display.shading.xray_alpha = 0.6
scene.render.resolution_x, scene.render.resolution_y = 900, 600
cam = bpy.data.cameras.new("c"); cam.type = 'ORTHO'; cam.ortho_scale = size * 1.3
co = bpy.data.objects.new("c", cam); scene.collection.objects.link(co); scene.camera = co
for view, loc, rot in (("side", (c.x + 5, c.y, c.z), (math.pi/2, 0, math.pi/2)), ("front", (c.x, c.y - 5, c.z), (math.pi/2, 0, 0))):
    co.location = loc; co.rotation_euler = rot
    scene.render.filepath = png.replace(".png", "_" + view + ".png")
    bpy.ops.render.render(write_still=True)
print("RENDERED")
