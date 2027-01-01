"""
Dark Paladin - DRAFT shared humanoid skeleton builder (procedural, from scratch).
Run:  blender -b --factory-startup --python build_rig.py
Creates Humanoid_Rig (armature) + PLACEHOLDER_ProxyBody (segmented low-poly proxy),
saves Humanoid_Rig_draft_v001.blend, exports Humanoid_Rig_draft_v001.fbx,
renders previews/rig_front.png and previews/rig_side.png.

Conventions: Blender Z-up, meters, character faces -Y, T-pose, ~1.85 m adult male.
Character's LEFT side is +X in Blender (facing -Y), which becomes Unity -X? see RIG_SPEC.md.
No external assets are used; all geometry is generated here.
"""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

OUT = os.path.dirname(os.path.abspath(__file__))
PREV = os.path.join(OUT, "previews")
os.makedirs(PREV, exist_ok=True)
NAME = "Humanoid_Rig_draft_v001"

# ---------------------------------------------------------------- scene reset
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0

# ---------------------------------------------------------------- bone table
# (name, head, tail, parent, connected, roll_up_hint)
# roll_up_hint: world direction that the bone's local +Z axis should point toward.
FWD = Vector((0, -1, 0))   # character forward
BACK = Vector((0, 1, 0))
UP = Vector((0, 0, 1))
B = []
def bone(name, head, tail, parent=None, connect=False, hint=FWD):
    B.append(dict(name=name, head=Vector(head), tail=Vector(tail), parent=parent,
                  connect=connect, hint=Vector(hint)))

# Root / spine chain (slight forward lean of spine for natural posture)
bone("Root",       (0, 0, 0.0),      (0, -0.25, 0.0),   None,   False, UP)
bone("Hips",       (0, 0.01, 1.00),  (0, 0.005, 1.10), "Root", False, FWD)
bone("Spine",      (0, 0.005, 1.10), (0, -0.005, 1.22),"Hips", True,  FWD)
bone("Chest",      (0, -0.005, 1.22),(0, -0.01, 1.36), "Spine", True, FWD)
bone("UpperChest", (0, -0.01, 1.36), (0, 0.0, 1.50),   "Chest", True, FWD)
bone("Neck",       (0, 0.0, 1.50),   (0, -0.01, 1.60), "UpperChest", True, FWD)
bone("Head",       (0, -0.01, 1.60), (0, -0.01, 1.85), "Neck", True, FWD)
bone("Jaw",        (0, -0.02, 1.70), (0, -0.10, 1.655),"Head", False, UP)

# Legs: knee pushed slightly forward (-Y) as IK bend hint
for s, sx in (("L", 1.0), ("R", -1.0)):
    bone(f"UpperLeg_{s}", (sx*0.10, 0.0, 0.96),   (sx*0.10, -0.02, 0.52), "Hips", False, FWD)
    bone(f"LowerLeg_{s}", (sx*0.10, -0.02, 0.52), (sx*0.10, 0.0, 0.09),   f"UpperLeg_{s}", True, FWD)
    bone(f"Foot_{s}",     (sx*0.10, 0.0, 0.09),   (sx*0.10, -0.14, 0.025),f"LowerLeg_{s}", True, UP)
    bone(f"Toes_{s}",     (sx*0.10, -0.14, 0.025),(sx*0.10, -0.25, 0.02), f"Foot_{s}", True, UP)

# Arms: elbow pushed slightly backward (+Y) as IK bend hint. Left = +X.
for s, sx in (("L", 1.0), ("R", -1.0)):
    bone(f"Shoulder_{s}", (sx*0.025, -0.01, 1.455), (sx*0.19, 0.0, 1.47), "UpperChest", False, UP)
    bone(f"UpperArm_{s}", (sx*0.19, 0.0, 1.47),     (sx*0.49, 0.02, 1.465), f"Shoulder_{s}", True, UP)
    bone(f"LowerArm_{s}", (sx*0.49, 0.02, 1.465),   (sx*0.75, 0.0, 1.46),  f"UpperArm_{s}", True, UP)
    bone(f"Hand_{s}",     (sx*0.75, 0.0, 1.46),     (sx*0.85, 0.0, 1.46),  f"LowerArm_{s}", True, UP)

    # Fingers: hand is palm-down in T-pose. Fingers point along +/-X, spread along Y.
    # hint: dorsal side of hand = +Z.
    fingers = [
        # name, base offset from wrist (x from centre, y, z), lengths, direction (dx, dy)
        ("Index",  (0.845, -0.035, 1.460), (0.045, 0.028, 0.022), (1.0, -0.06)),
        ("Middle", (0.850, -0.011, 1.460), (0.048, 0.030, 0.023), (1.0, 0.0)),
        ("Ring",   (0.845,  0.013, 1.460), (0.045, 0.028, 0.022), (1.0, 0.05)),
        ("Little", (0.835,  0.035, 1.460), (0.036, 0.022, 0.019), (1.0, 0.12)),
    ]
    for fname, base, lens, d in fingers:
        p = Vector((sx*base[0], base[1], base[2]))
        dirv = Vector((sx*d[0], d[1], 0)).normalized()
        parent = f"Hand_{s}"
        for j in range(3):
            nm = f"{fname}_{j+1:02d}_{s}"
            t = p + dirv * lens[j]
            bone(nm, p, t, parent, j > 0, UP)
            parent, p = nm, t
    # Thumb: starts at palm, angles forward (-Y) and slightly down
    p = Vector((sx*0.775, -0.025, 1.450))
    dirs = [Vector((sx*0.55, -0.83, -0.10)).normalized(),
            Vector((sx*0.75, -0.66, -0.05)).normalized(),
            Vector((sx*0.88, -0.47, 0.0)).normalized()]
    lens = [0.045, 0.035, 0.028]
    parent = f"Hand_{s}"
    for j in range(3):
        nm = f"Thumb_{j+1:02d}_{s}"
        t = p + dirs[j] * lens[j]
        bone(nm, p, t, parent, j > 0, UP)
        parent, p = nm, t

    # Weapon socket at palm centre, pointing out of the palm (palm faces down: -Z)
    bone(f"Hand_Prop_{s}", (sx*0.80, -0.005, 1.435), (sx*0.80, -0.005, 1.355), f"Hand_{s}", False, FWD)

# Helper bones
bone("Spine_Back_Prop", (0, 0.10, 1.44), (0, 0.20, 1.30), "UpperChest", False, UP)  # back-carried weapon
bone("Hip_L_Prop", (0.17, 0.0, 1.02), (0.17, 0.0, 0.90), "Hips", False, FWD)
bone("Hip_R_Prop", (-0.17, 0.0, 1.02), (-0.17, 0.0, 0.90), "Hips", False, FWD)
bone("Cloak_01", (0, 0.09, 1.49), (0, 0.13, 1.27), "UpperChest", False, UP)
bone("Cloak_02", (0, 0.13, 1.27), (0, 0.15, 1.02), "Cloak_01", True, UP)
bone("Cloak_03", (0, 0.15, 1.02), (0, 0.16, 0.72), "Cloak_02", True, UP)
bone("Tabard_F_01", (0, -0.11, 1.02), (0, -0.12, 0.80), "Hips", False, FWD)
bone("Tabard_F_02", (0, -0.12, 0.80), (0, -0.125, 0.56), "Tabard_F_01", True, FWD)
bone("Tabard_B_01", (0, 0.11, 1.02), (0, 0.12, 0.80), "Hips", False, BACK)
bone("Tabard_B_02", (0, 0.12, 0.80), (0, 0.125, 0.56), "Tabard_B_01", True, BACK)

# ---------------------------------------------------------------- armature
arm_data = bpy.data.armatures.new("Humanoid_Rig")
arm_obj = bpy.data.objects.new("Humanoid_Rig", arm_data)
scene.collection.objects.link(arm_obj)
bpy.context.view_layer.objects.active = arm_obj
arm_obj.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
eb = arm_data.edit_bones
for b in B:
    e = eb.new(b["name"])
    e.head, e.tail = b["head"], b["tail"]
for b in B:
    e = eb[b["name"]]
    if b["parent"]:
        e.parent = eb[b["parent"]]
        e.use_connect = b["connect"]
    # roll: align local +Z toward hint
    y = (e.tail - e.head).normalized()
    z = b["hint"] - y * b["hint"].dot(y)
    if z.length < 1e-5:
        z = UP - y * UP.dot(y)
    z.normalize()
    e.align_roll(z)
    if (b["name"].endswith("_R") or b["name"] == "Hip_R_Prop") and b["name"].startswith(("UpperLeg", "LowerLeg", "Foot", "Toes", "Hip_")):
        e.roll += math.pi
bpy.ops.object.mode_set(mode='OBJECT')
arm_data.display_type = 'STICK'
arm_obj.show_in_front = True

# bone collections (Blender 4.x) for clarity
cols = {}
for cname in ("Deform_Humanoid", "Helpers_Props", "Helpers_Cloth"):
    cols[cname] = arm_data.collections.new(cname)
for b in arm_data.bones:
    n = b.name
    if "Prop" in n:
        cols["Helpers_Props"].assign(b)
    elif n.startswith(("Cloak", "Tabard")):
        cols["Helpers_Cloth"].assign(b)
    else:
        cols["Deform_Humanoid"].assign(b)
    b.use_deform = not ("Prop" in n)   # sockets carry no skin weights

# ---------------------------------------------------------------- placeholder proxy body
# One low-poly mesh, each segment rigidly weighted (1.0) to one bone. PLACEHOLDER ONLY.
mesh = bpy.data.meshes.new("PLACEHOLDER_ProxyBody")
bm = bmesh.new()
groups = {}   # vert index -> bone

def add_segment(bone_name, radius, sides=8, shrink_tail=0.85, kind="tube"):
    b = arm_data.bones[bone_name]
    h, t = b.head_local.copy(), b.tail_local.copy()
    axis = (t - h)
    L = axis.length
    axis.normalize()
    # build orthonormal frame
    ref = Vector((0, 0, 1)) if abs(axis.z) < 0.9 else Vector((0, 1, 0))
    u = axis.cross(ref).normalized()
    v = axis.cross(u).normalized()
    rings = []
    if kind == "box_head":
        pass
    start = len(bm.verts)
    for (c, r) in ((h, radius), (t, radius * shrink_tail)):
        ring = []
        for i in range(sides):
            a = 2 * math.pi * i / sides + math.pi / sides
            p = c + (u * math.cos(a) + v * math.sin(a)) * r
            ring.append(bm.verts.new(p))
        rings.append(ring)
    bm.verts.ensure_lookup_table()
    for i in range(sides):
        j = (i + 1) % sides
        bm.faces.new((rings[0][i], rings[0][j], rings[1][j], rings[1][i]))
    bm.faces.new(tuple(reversed(rings[0])))
    bm.faces.new(tuple(rings[1]))
    bm.verts.index_update()
    idx = [vt.index for vt in bm.verts[start:]]
    groups.setdefault(bone_name, []).extend(idx)

seg_radius = {
    "Hips": 0.15, "Spine": 0.14, "Chest": 0.155, "UpperChest": 0.16, "Neck": 0.055,
    "Head": 0.10, "Jaw": 0.03,
}
for s in "LR":
    seg_radius.update({
        f"Shoulder_{s}": 0.055, f"UpperArm_{s}": 0.05, f"LowerArm_{s}": 0.042, f"Hand_{s}": 0.04,
        f"UpperLeg_{s}": 0.085, f"LowerLeg_{s}": 0.06, f"Foot_{s}": 0.045, f"Toes_{s}": 0.035,
    })
    for f in ("Thumb", "Index", "Middle", "Ring", "Little"):
        for j in range(3):
            seg_radius[f"{f}_{j+1:02d}_{s}"] = 0.011 if f != "Thumb" else 0.013
for n, r in seg_radius.items():
    add_segment(n, r)

bm.to_mesh(mesh)
bm.free()
body = bpy.data.objects.new("PLACEHOLDER_ProxyBody", mesh)
scene.collection.objects.link(body)
for bn, idxs in groups.items():
    vg = body.vertex_groups.new(name=bn)
    vg.add(idxs, 1.0, 'REPLACE')
mod = body.modifiers.new("Armature", 'ARMATURE')
mod.object = arm_obj
body.parent = arm_obj
body["placeholder"] = True
body["note"] = "PLACEHOLDER proxy body for rig preview and Unity Humanoid avatar setup. Not final art."
mat = bpy.data.materials.new("PLACEHOLDER_Mat")
mat.diffuse_color = (0.55, 0.55, 0.6, 1.0)
mesh.materials.append(mat)
for p in mesh.polygons:
    p.use_smooth = False

# ---------------------------------------------------------------- bone display mesh (preview only, not exported)
def make_bone_display():
    bm2 = bmesh.new()
    for b in arm_data.bones:
        h, t = b.head_local.copy(), b.tail_local.copy()
        M = b.matrix_local.to_3x3()
        x = M.col[0].normalized(); z = M.col[2].normalized()
        L = (t - h).length
        w = min(0.022, max(0.006, L * 0.22))
        mid = h.lerp(t, 0.18)
        ring = [bm2.verts.new(mid + x * w), bm2.verts.new(mid + z * w),
                bm2.verts.new(mid - x * w), bm2.verts.new(mid - z * w)]
        vh = bm2.verts.new(h); vt = bm2.verts.new(t)
        for i in range(4):
            j = (i + 1) % 4
            bm2.faces.new((ring[i], ring[j], vh))
            bm2.faces.new((ring[j], ring[i], vt))
    me = bpy.data.meshes.new("BoneDisplay_PreviewOnly")
    bm2.to_mesh(me); bm2.free()
    ob = bpy.data.objects.new("BoneDisplay_PreviewOnly", me)
    scene.collection.objects.link(ob)
    m = bpy.data.materials.new("BoneDisplay_Mat")
    m.diffuse_color = (1.0, 0.45, 0.05, 1.0)
    me.materials.append(m)
    ob.color = (1.0, 0.62, 0.08, 1.0)
    return ob

bone_disp = make_bone_display()

# ---------------------------------------------------------------- save + export
blend_path = os.path.join(OUT, NAME + ".blend")
fbx_path = os.path.join(OUT, NAME + ".fbx")

for o in scene.objects:
    o.select_set(o in (arm_obj, body))
bpy.context.view_layer.objects.active = arm_obj
bpy.ops.export_scene.fbx(
    filepath=fbx_path,
    use_selection=True,
    object_types={'ARMATURE', 'MESH'},
    global_scale=1.0,
    apply_unit_scale=True,
    apply_scale_options='FBX_SCALE_ALL',
    axis_forward='-Z',
    axis_up='Y',
    use_mesh_modifiers=True,
    mesh_smooth_type='FACE',
    add_leaf_bones=False,
    primary_bone_axis='Y',
    secondary_bone_axis='X',
    armature_nodetype='NULL',
    bake_anim=False,
    use_custom_props=True,
    path_mode='AUTO',
)

# ---------------------------------------------------------------- previews (Workbench)
scene.render.engine = 'BLENDER_WORKBENCH'
scene.render.resolution_x = 1600
scene.render.resolution_y = 1200
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'
sh = scene.display.shading
sh.light = 'FLAT'
sh.color_type = 'OBJECT'
sh.show_shadows = False
sh.show_cavity = True
sh.show_object_outline = True
sh.background_type = 'VIEWPORT'
sh.background_color = (0.18, 0.18, 0.2)
body.color = (0.62, 0.62, 0.68, 1.0)
arm_obj.color = (1.0, 0.55, 0.1, 1.0)
arm_data.display_type = 'OCTAHEDRAL'
sh.show_xray = True
sh.xray_alpha = 0.35
body.show_transparent = True
bone_disp.show_transparent = False

cam_data = bpy.data.cameras.new("PreviewCam")
cam_data.type = 'ORTHO'
cam_data.ortho_scale = 3.1  # horizontal span; vertical span = 3.1*1200/1600 = 2.33 m
cam = bpy.data.objects.new("PreviewCam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam

def aim(cam, loc, target):
    cam.location = loc
    d = Vector(target) - Vector(loc)
    cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()

# Composite: body pass (X-ray) + bone pass on transparent film, bones drawn on top.
scene.render.film_transparent = False
views = {
    "front": ((0, -6, 0.95), (0, 0, 0.95)),   # camera on -Y, sees the character's face
    "side":  ((6, 0, 0.95), (0, 0, 0.95)),    # camera on the character's left (+X)
}
for vname, (loc, tgt) in views.items():
    aim(cam, loc, tgt)
    bone_disp.hide_render = True
    body.hide_render = False
    scene.render.film_transparent = False
    body_png = os.path.join(PREV, f"_body_{vname}.png")
    scene.render.filepath = body_png
    bpy.ops.render.render(write_still=True)
    bone_disp.hide_render = False
    body.hide_render = True
    scene.render.film_transparent = True
    bone_png = os.path.join(PREV, f"_bones_{vname}.png")
    scene.render.filepath = bone_png
    bpy.ops.render.render(write_still=True)
    # passes are composited afterwards by composite_previews.py (Blender's Python has no PIL)
body.hide_render = False

# save .blend last so it contains the preview camera; preview-only bone display hidden in viewport
bone_disp.hide_set(True)
bone_disp.hide_render = True
bpy.ops.wm.save_as_mainfile(filepath=blend_path)
print("BUILD_DONE", len(arm_data.bones))
