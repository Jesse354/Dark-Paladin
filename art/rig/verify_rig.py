"""Re-import Humanoid_Rig_draft_v001.fbx into a fresh Blender scene and verify it."""
import bpy, os, json, sys
OUT = os.path.dirname(os.path.abspath(__file__))
FBX = os.path.join(OUT, "Humanoid_Rig_draft_v001.fbx")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=FBX, automatic_bone_orientation=False)
scene = bpy.context.scene
rep = {"objects": [(o.name, o.type, tuple(round(v, 5) for v in o.scale), tuple(round(v, 3) for v in o.rotation_euler)) for o in scene.objects]}
arms = [o for o in scene.objects if o.type == 'ARMATURE']
meshes = [o for o in scene.objects if o.type == 'MESH']
rep["armatures"] = len(arms); rep["meshes"] = [m.name for m in meshes]
a = arms[0]
bones = a.data.bones
rep["bone_count"] = len(bones)
rep["leaf_bones"] = [b.name for b in bones if b.name.endswith("_end")]
rep["roots"] = [b.name for b in bones if b.parent is None]
hier = []
def walk(b, d):
    hier.append("  " * d + b.name + ("  [no-deform]" if not b.use_deform else ""))
    for c in sorted(b.children, key=lambda x: x.name):
        walk(c, d + 1)
for r in [b for b in bones if b.parent is None]:
    walk(r, 0)
rep["hierarchy"] = hier
mw = a.matrix_world
P = {b.name: (mw @ b.head_local, mw @ b.tail_local) for b in bones}
zs = [p.z for ht in P.values() for p in ht]
rep["z_min"] = round(min(zs), 4); rep["z_max"] = round(max(zs), 4)
if meshes:
    m = meshes[0]
    vs = [m.matrix_world @ v.co for v in m.data.vertices]
    rep["mesh_z_min"] = round(min(v.z for v in vs), 4)
    rep["mesh_z_max"] = round(max(v.z for v in vs), 4)
    rep["mesh_x_extent"] = [round(min(v.x for v in vs), 4), round(max(v.x for v in vs), 4)]
    rep["mesh_parent"] = m.parent.name if m.parent else None
    rep["mesh_armature_mods"] = [md.object.name if md.object else None for md in m.modifiers if md.type == 'ARMATURE']
    rep["vertex_groups"] = len(m.vertex_groups)
# key positions
for n in ["Root", "Hips", "Head", "Hand_L", "Hand_R", "Foot_L", "Toes_L", "Middle_03_L", "Middle_03_R", "Jaw"]:
    h, t = P[n]
    rep["pos_" + n] = [tuple(round(c, 4) for c in h), tuple(round(c, 4) for c in t)]
# T-pose: arms horizontal
for s in "LR":
    h = P[f"UpperArm_{s}"][0]; t = P[f"Hand_{s}"][1]
    rep[f"arm_{s}_dz"] = round(t.z - h.z, 4)
    rep[f"arm_{s}_dy"] = round(t.y - h.y, 4)
# symmetry check
asym = []
for b in bones:
    if b.name.endswith("_L"):
        rn = b.name[:-2] + "_R"
        if rn not in P: asym.append(b.name + " missing pair"); continue
        for i in (0, 1):
            l, r = P[b.name][i], P[rn][i]
            if abs(l.x + r.x) > 1e-4 or abs(l.y - r.y) > 1e-4 or abs(l.z - r.z) > 1e-4:
                asym.append(b.name)
rep["asymmetry"] = asym
# knee / elbow bend hints
for s in "LR":
    hip, knee, ankle = P[f"UpperLeg_{s}"][0], P[f"LowerLeg_{s}"][0], P[f"Foot_{s}"][0]
    rep[f"knee_{s}_forward_offset_y"] = round(knee.y - (hip.y + ankle.y) / 2, 4)
    sh, el, wr = P[f"UpperArm_{s}"][0], P[f"LowerArm_{s}"][0], P[f"Hand_{s}"][0]
    rep[f"elbow_{s}_backward_offset_y"] = round(el.y - (sh.y + wr.y) / 2, 4)
# rolls: local axes in armature space
rolls = {}
for b in bones:
    M = b.matrix_local.to_3x3()
    rolls[b.name] = {"x": tuple(round(c, 3) for c in M.col[0]), "y": tuple(round(c, 3) for c in M.col[1]), "z": tuple(round(c, 3) for c in M.col[2])}
rep["rolls"] = rolls
print("VERIFY_JSON_START")
print(json.dumps(rep, indent=1))
print("VERIFY_JSON_END")
