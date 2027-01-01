#!/usr/bin/env python3
"""Offline, read-only validation of a Dark Paladin humanoid FBX for Unity 6000.2.

Run with system Python 3 (requires NumPy). Blender is used automatically for a
read-only cross-check when installed. No Unity Editor import is performed.
"""
import sys
sys.dont_write_bytecode = True

import argparse, datetime, glob, hashlib, json, math, os, re, shutil
import struct, subprocess, tempfile, zlib
from collections import Counter
from pathlib import Path

try:
    import bpy
except ImportError:
    bpy = None

HERE = Path(__file__).resolve().parent
DEFAULT_FBX = Path("/workspace/dark-paladin/art/rig/Humanoid_Rig_draft_v001.fbx")
ART_ROOT = Path("/workspace/dark-paladin/art")


def sha256(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def tree_hashes(root):
    root = Path(root)
    if not root.is_dir():
        return {}
    return {str(p): sha256(p) for p in sorted(root.rglob("*")) if p.is_file()}


def blender_worker(fbx, blend, output):
    """Imported into a fresh background Blender process; never saves Blender files."""
    def vec(v):
        return [float(x) for x in v]

    def axes(m):
        m3 = m.to_3x3()
        return [vec(m3.col[i].normalized()) for i in range(3)]

    result = {"blender_version": bpy.app.version_string}
    if blend:
        bpy.ops.wm.open_mainfile(filepath=blend, load_ui=False, use_scripts=False)
        scene = bpy.context.scene
        src = {
            "unit_system": scene.unit_settings.system,
            "unit_scale": float(scene.unit_settings.scale_length),
            "actions": [a.name for a in bpy.data.actions],
            "armatures": [],
            "meshes": [],
        }
        for ob in scene.objects:
            if ob.type == "ARMATURE":
                bones = {}
                for b in ob.data.bones:
                    pb = ob.pose.bones[b.name]
                    mw = ob.matrix_world @ b.matrix_local
                    basis = pb.matrix_basis
                    delta = max(abs(basis[i][j] - (1.0 if i == j else 0.0))
                                for i in range(4) for j in range(4))
                    bones[b.name] = {
                        "parent": b.parent.name if b.parent else None,
                        "head": vec(ob.matrix_world @ b.head_local),
                        "tail": vec(ob.matrix_world @ b.tail_local),
                        "length": float((ob.matrix_world.to_3x3() @ (b.tail_local - b.head_local)).length),
                        "axes": axes(mw),
                        "deform": bool(b.use_deform),
                        "connected": bool(b.use_connect),
                        "inherit_scale": b.inherit_scale,
                        "use_inherit_rotation": bool(b.use_inherit_rotation),
                        "pose_delta": float(delta),
                        "constraints": [c.type for c in pb.constraints],
                    }
                src["armatures"].append({
                    "name": ob.name, "location": vec(ob.location),
                    "rotation_euler": vec(ob.matrix_world.to_euler()),
                    "world_scale": vec(ob.matrix_world.to_scale()),
                    "pose_position": ob.data.pose_position,
                    "animation": bool(ob.animation_data and ob.animation_data.action),
                    "bones": bones,
                })
            elif ob.type == "MESH":
                arm = any(m.type == "ARMATURE" for m in ob.modifiers)
                if not arm:
                    continue
                weighted = Counter()
                for v in ob.data.vertices:
                    for g in v.groups:
                        if g.weight > 0 and g.group < len(ob.vertex_groups):
                            weighted[ob.vertex_groups[g.group].name] += 1
                coords = [ob.matrix_world @ v.co for v in ob.data.vertices]
                src["meshes"].append({
                    "name": ob.name,
                    "world_scale": vec(ob.matrix_world.to_scale()),
                    "rotation_euler": vec(ob.matrix_world.to_euler()),
                    "min": [min(c[i] for c in coords) for i in range(3)] if coords else None,
                    "max": [max(c[i] for c in coords) for i in range(3)] if coords else None,
                    "weighted_vertices": dict(weighted),
                })
        result["blend"] = src

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=fbx, use_anim=False)
    imported = {"armatures": [], "meshes": []}
    for ob in bpy.context.scene.objects:
        if ob.type == "ARMATURE":
            imported["armatures"].append({
                "name": ob.name,
                "bones": {
                    b.name: {
                        "parent": b.parent.name if b.parent else None,
                        "head": vec(ob.matrix_world @ b.head_local),
                        "tail": vec(ob.matrix_world @ b.tail_local),
                        "axes": axes(ob.matrix_world @ b.matrix_local),
                    } for b in ob.data.bones
                },
            })
        elif ob.type == "MESH":
            coords = [ob.matrix_world @ v.co for v in ob.data.vertices]
            imported["meshes"].append({
                "name": ob.name,
                "min": [min(c[i] for c in coords) for i in range(3)] if coords else None,
                "max": [max(c[i] for c in coords) for i in range(3)] if coords else None,
            })
    result["fbx"] = imported
    Path(output).write_text(json.dumps(result))


if bpy is not None:
    if "--" in sys.argv and "--_blender-worker" in sys.argv:
        a = sys.argv[sys.argv.index("--") + 1:]
        blender_worker(a[1], a[2] or None, a[3])
    else:
        raise SystemExit("Run rig_check.py with system python3; it launches Blender automatically.")
    raise SystemExit(0)

import numpy as np


class Node:
    def __init__(self, name, props=None, children=None):
        self.name = name
        self.props = props or []
        self.children = children or []

    def find(self, name):
        return next((c for c in self.children if c.name == name), None)

    def all(self, name):
        return [c for c in self.children if c.name == name]


def parse_fbx(path):
    data = Path(path).read_bytes()
    if not data.startswith(b"Kaydara FBX Binary"):
        raise ValueError("Expected a binary FBX file. Re-export from Blender as FBX (binary is the default).")
    version = struct.unpack_from("<I", data, 23)[0]
    wide = version >= 7500
    fmt = "<QQQ" if wide else "<III"
    hs = struct.calcsize(fmt)
    sentinel = hs + 1

    def read_node(off):
        if off + sentinel > len(data):
            raise ValueError("Truncated FBX node header")
        end, count, plen = struct.unpack_from(fmt, data, off)
        nlen = data[off + hs]
        if end == 0:
            return None, off + sentinel
        if end <= off or end > len(data):
            raise ValueError("Invalid FBX node offset")
        p = off + sentinel
        name = data[p:p + nlen].decode("utf-8", "replace")
        p += nlen
        prop_end = p + plen
        props = []
        scalar = {"Y": "<h", "C": "<?", "Z": "<b", "B": "<B", "I": "<i", "F": "<f", "D": "<d", "L": "<q"}
        arrays = {"f": "<f4", "d": "<f8", "l": "<i8", "i": "<i4", "b": "?", "c": "u1"}
        for _ in range(count):
            t = chr(data[p]); p += 1
            if t in scalar:
                props.append(struct.unpack_from(scalar[t], data, p)[0])
                p += struct.calcsize(scalar[t])
            elif t in arrays:
                n, enc, size = struct.unpack_from("<III", data, p); p += 12
                raw = data[p:p + size]; p += size
                if enc == 1:
                    raw = zlib.decompress(raw)
                elif enc != 0:
                    raise ValueError("Unknown FBX array encoding %d" % enc)
                arr = np.frombuffer(raw, dtype=np.dtype(arrays[t]), count=n).copy()
                props.append(arr)
            elif t in ("S", "R"):
                n = struct.unpack_from("<I", data, p)[0]; p += 4
                raw = data[p:p + n]; p += n
                props.append(raw.decode("utf-8", "replace") if t == "S" else raw)
            else:
                raise ValueError("Unknown FBX property type %r" % t)
        if p != prop_end:
            raise ValueError("FBX property length mismatch in " + name)
        children = []
        while p < end:
            child, p = read_node(p)
            if child is None:
                break
            children.append(child)
        return Node(name, props, children), end

    root = Node("Root")
    off = 27
    while off + sentinel <= len(data):
        node, off = read_node(off)
        if node is None:
            break
        root.children.append(node)
    return root, version


def text(v):
    if isinstance(v, bytes):
        return v.decode("utf-8", "replace")
    return str(v)


def objname(v):
    return text(v).split("\x00\x01")[0]


def props70(node):
    p = node.find("Properties70") if node is not None else None
    out = {}
    if p:
        for c in p.children:
            if c.name == "P" and c.props:
                vals = c.props[4:]
                out[text(c.props[0])] = vals[0] if len(vals) == 1 else list(vals)
    return out


def translation(v):
    m = np.eye(4)
    m[:3, 3] = v
    return m


def scaling(v):
    return np.diag([v[0], v[1], v[2], 1.0]).astype(float)


def euler(v, order=0):
    x, y, z = np.radians(np.asarray(v, dtype=float))
    def rx(a):
        c, s = math.cos(a), math.sin(a)
        return np.array([[1, 0, 0, 0], [0, c, -s, 0], [0, s, c, 0], [0, 0, 0, 1]], float)
    def ry(a):
        c, s = math.cos(a), math.sin(a)
        return np.array([[c, 0, s, 0], [0, 1, 0, 0], [-s, 0, c, 0], [0, 0, 0, 1]], float)
    def rz(a):
        c, s = math.cos(a), math.sin(a)
        return np.array([[c, -s, 0, 0], [s, c, 0, 0], [0, 0, 1, 0], [0, 0, 0, 1]], float)
    mats = {"X": rx(x), "Y": ry(y), "Z": rz(z)}
    orders = ["XYZ", "XZY", "YZX", "YXZ", "ZXY", "ZYX"]
    seq = orders[int(order)] if 0 <= int(order) < len(orders) else "XYZ"
    result = np.eye(4)
    for axis in seq:
        result = mats[axis] @ result
    return result


def local_matrix(p):
    def v(k, default=(0.0, 0.0, 0.0)):
        value = p.get(k, default)
        return np.asarray(value, dtype=float)
    order = p.get("RotationOrder", 0)
    rp, sp = translation(v("RotationPivot")), translation(v("ScalingPivot"))
    pre = euler(v("PreRotation"))
    post = euler(v("PostRotation"))
    return (translation(v("Lcl Translation")) @ translation(v("RotationOffset")) @ rp @ pre
            @ euler(v("Lcl Rotation"), order) @ np.linalg.inv(post) @ np.linalg.inv(rp)
            @ translation(v("ScalingOffset")) @ sp @ scaling(v("Lcl Scaling", (1, 1, 1)))
            @ np.linalg.inv(sp))


def geometric_matrix(p):
    return (translation(p.get("GeometricTranslation", (0, 0, 0)))
            @ euler(p.get("GeometricRotation", (0, 0, 0)))
            @ scaling(p.get("GeometricScaling", (1, 1, 1))))


def unit(v):
    v = np.asarray(v, dtype=float)
    n = np.linalg.norm(v)
    return v / n if n > 1e-12 else np.zeros_like(v)


def angle(a, b):
    a, b = unit(a), unit(b)
    if not np.any(a) or not np.any(b):
        return float("nan")
    return float(np.degrees(math.atan2(np.linalg.norm(np.cross(a, b)), np.dot(a, b))))


def lst(v, n=6):
    out = []
    for x in np.asarray(v).ravel():
        f = round(float(x), n)
        out.append(0.0 if f == 0 else f)
    return out


def frame(m):
    return np.column_stack([unit(m[:3, i]) for i in range(3)])


def frame_from_columns(m):
    return np.column_stack([unit(m[:, i]) for i in range(3)])


def swing_transport(a, b):
    """Minimal rotation taking direction a to direction b."""
    a, b = unit(a), unit(b)
    c = float(np.dot(a, b))
    v = np.cross(a, b)
    s = np.linalg.norm(v)
    if s < 1e-10:
        if c > 0:
            return np.eye(3)
        other = np.array([1., 0, 0]) if abs(a[0]) < .9 else np.array([0., 1, 0])
        axis = unit(np.cross(a, other))
        return 2 * np.outer(axis, axis) - np.eye(3)
    k = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + k + k @ k * ((1 - c) / (s * s))


def twist(parent_frame, child_frame):
    a, b = parent_frame[:, 1], child_frame[:, 1]
    z0 = swing_transport(a, b) @ parent_frame[:, 2]
    z1 = child_frame[:, 2]
    return float(np.degrees(math.atan2(np.dot(b, np.cross(z0, z1)), np.dot(z0, z1))))


FINGERS = ["Thumb", "Index", "Middle", "Ring", "Little"]
PHALANGES = ["Proximal", "Intermediate", "Distal"]

def mapping_definitions():
    d = {n: n for n in ["Hips", "Spine", "Chest", "UpperChest", "Neck", "Head", "Jaw"]}
    for s, side in [("L", "Left"), ("R", "Right")]:
        for n in ["Shoulder", "UpperArm", "LowerArm", "Hand", "UpperLeg", "LowerLeg", "Foot", "Toes", "Eye"]:
            d[side + n] = n + "_" + s
        for f in FINGERS:
            for i, ph in enumerate(PHALANGES, 1):
                d[side + f + ph] = "%s_%02d_%s" % (f, i, s)
    return d

TEAM_NAMES = mapping_definitions()
REQUIRED = ["Hips", "Spine", "Head"] + [
    side + n for side in ["Left", "Right"]
    for n in ["UpperLeg", "LowerLeg", "Foot", "UpperArm", "LowerArm", "Hand"]
]

def parent_rules():
    r = {
        "Spine": ["Hips"], "Chest": ["Spine"], "UpperChest": ["Chest"],
        "Neck": ["UpperChest", "Chest", "Spine"],
        "Head": ["Neck", "UpperChest", "Chest", "Spine"],
        "Jaw": ["Head"], "LeftEye": ["Head"], "RightEye": ["Head"],
    }
    for side in ["Left", "Right"]:
        r[side + "UpperLeg"] = ["Hips"]
        r[side + "LowerLeg"] = [side + "UpperLeg"]
        r[side + "Foot"] = [side + "LowerLeg"]
        r[side + "Toes"] = [side + "Foot"]
        r[side + "Shoulder"] = ["UpperChest", "Chest", "Spine"]
        r[side + "UpperArm"] = [side + "Shoulder", "UpperChest", "Chest", "Spine"]
        r[side + "LowerArm"] = [side + "UpperArm"]
        r[side + "Hand"] = [side + "LowerArm"]
        for f in FINGERS:
            r[side + f + "Proximal"] = [side + "Hand"]
            r[side + f + "Intermediate"] = [side + f + "Proximal"]
            r[side + f + "Distal"] = [side + f + "Intermediate"]
    return r


def analyze(args):
    fbx = Path(args.fbx).resolve()
    before_dir = fbx.parent
    protected = [before_dir, ART_ROOT]
    before = {}
    for p in protected:
        before.update(tree_hashes(p))
    out = Path(args.output).resolve()
    for p in protected:
        pp = p.resolve()
        if out == pp or pp in out.parents:
            raise ValueError("Refusing to write output inside an input/art directory: " + str(out))

    blend = None
    if args.blend:
        blend = Path(args.blend).resolve()
    elif not args.no_blend:
        candidate = fbx.with_suffix(".blend")
        if candidate.is_file():
            blend = candidate
    if blend:
        before[str(blend)] = sha256(blend)
        out_guard = blend.parent.resolve()
        if out == out_guard or out_guard in out.parents:
            raise ValueError("Refusing to write output beside the source .blend")

    root, version = parse_fbx(fbx)
    gs = props70(root.find("GlobalSettings"))
    objects = root.find("Objects")
    connections = root.find("Connections")
    if objects is None or connections is None:
        raise ValueError("FBX lacks Objects or Connections")
    objs = {o.props[0]: o for o in objects.children if o.props}
    links = [c.props for c in connections.children if c.name == "C" and len(c.props) >= 3]
    models = {i: o for i, o in objs.items() if o.name == "Model"}
    parent = {i: 0 for i in models}
    for l in links:
        if l[0] == "OO" and l[1] in models and (l[2] in models or l[2] == 0):
            parent[l[1]] = l[2]
    children = {i: [] for i in [0] + list(models)}
    for i in models:
        children[parent[i]].append(i)

    checks = []
    def check(cid, title, status, detail):
        checks.append({"id": cid, "title": title, "status": status, "detail": detail})
    def pf(cid, title, problems, detail):
        check(cid, title, "FAIL" if problems else "PASS",
              detail + ((" Problems: " + "; ".join(problems)) if problems else ""))

    required_gs = ["UnitScaleFactor", "UpAxis", "UpAxisSign", "FrontAxis", "FrontAxisSign", "CoordAxis", "CoordAxisSign"]
    missing_gs = [k for k in required_gs if k not in gs]
    if missing_gs:
        raise ValueError("Missing GlobalSettings: " + ", ".join(missing_gs))
    unit_factor = float(gs["UnitScaleFactor"])
    meters = unit_factor / 100.0

    basis = []
    for k in ["CoordAxis", "UpAxis", "FrontAxis"]:
        idx, sign = int(gs[k]), int(gs[k + "Sign"])
        if idx not in (0, 1, 2) or sign not in (-1, 1):
            raise ValueError("Invalid axis definition: " + k)
        v = np.zeros(3); v[idx] = sign; basis.append(v)
    if not np.allclose(np.array(basis) @ np.array(basis).T, np.eye(3)):
        raise ValueError("GlobalSettings axes are not orthogonal")
    C = np.array([-basis[0], basis[1], basis[2]])

    P = {i: props70(o) for i, o in models.items()}
    N = {i: objname(o.props[1]) for i, o in models.items()}
    world = {}
    def get_world(i, stack=()):
        if i == 0:
            return np.eye(4)
        if i in stack:
            raise ValueError("Cycle in FBX hierarchy")
        if i not in world:
            world[i] = get_world(parent[i], stack + (i,)) @ local_matrix(P[i])
        return world[i]
    order = []
    def walk(i, depth):
        for c in children[i]:
            if c in [x[0] for x in order]:
                raise ValueError("Cycle or duplicate in FBX hierarchy")
            order.append((c, depth))
            walk(c, depth + 1)
    walk(0, 0)
    if len(order) != len(models):
        raise ValueError("Disconnected or cyclic FBX model hierarchy")
    for i, _ in order:
        get_world(i)

    # The conjugated transform preserves a positive determinant for transform
    # and scale checks. Its columns describe Unity's transformed local basis.
    # The physical direction of an authored Blender/FBX bone axis is C @ axis.
    H = np.eye(4); H[:3, :3] = C
    Hi = np.eye(4); Hi[:3, :3] = C.T
    unity = {}
    for i in models:
        m = H @ world[i] @ Hi
        m[:3, 3] = C @ world[i][:3, 3] * meters
        unity[i] = m

    def bone_frame(i):
        return frame_from_columns(C @ frame(world[i]))

    bone_ids = [i for i, _ in order if models[i].props[2] == "LimbNode"]
    counts = Counter(N[i] for i in bone_ids)
    byname = {N[i]: i for i in bone_ids}
    mapping = {}
    ambiguous = []
    for slot, team in TEAM_NAMES.items():
        found = [i for i in bone_ids if N[i] in (team, slot)]
        # Accept Unity's human-readable finger names, e.g. "Left Thumb Proximal".
        m = re.match(r"(Left|Right)(Thumb|Index|Middle|Ring|Little)(Proximal|Intermediate|Distal)$", slot)
        if m:
            readable = " ".join(m.groups())
            found += [i for i in bone_ids if N[i] == readable and i not in found]
        if len(found) == 1:
            mapping[slot] = found[0]
        elif len(found) > 1:
            ambiguous.append(slot + ": " + ", ".join(N[i] for i in found))

    reverse = {}
    for slot, i in mapping.items():
        if i in reverse:
            ambiguous.append("Bone assigned twice: " + N[i])
        reverse[i] = slot

    def pos(slot):
        return unity[mapping[slot]][:3, 3]

    def ancestors(i):
        a = []
        p = parent[i]
        while p:
            a.append(p); p = parent[p]
        return a

    def path(i):
        return "/".join(N[x] for x in reversed([i] + ancestors(i)))

    pf("parse", "Binary FBX parsing and unique bone names",
       (["Duplicate bone name " + n for n, c in counts.items() if c > 1] + ambiguous),
       "Parsed FBX %d: %d model nodes, %d LimbNode bones." % (version, len(models), len(bone_ids)))

    missing_req = [s for s in REQUIRED if s not in mapping]
    optional = [s for s in TEAM_NAMES if s not in REQUIRED]
    missing_opt = [s for s in optional if s not in mapping]
    pf("required", "15 required Humanoid bones", ["Missing " + s for s in missing_req],
       "Found %d/15 required bones." % (len(REQUIRED) - len(missing_req)))
    check("optional", "Optional Humanoid bones", "PASS",
          "Found %d/%d optional bones. Absent: %s. Eyes and the other optional bones are not required for a valid Humanoid avatar."
          % (len(optional) - len(missing_opt), len(optional), ", ".join(missing_opt) or "none"))

    rules = parent_rules()
    hierarchy_errors, inserted = [], []
    for slot, i in mapping.items():
        if slot == "Hips":
            continue
        nearest = next((p for p in ancestors(i) if p in reverse), None)
        actual = reverse.get(nearest)
        if actual not in rules[slot]:
            hierarchy_errors.append("%s has Humanoid ancestor %s; expected %s" % (slot, actual, "/".join(rules[slot])))
        p = parent[i]
        while p and p != nearest and p in bone_ids:
            inserted.append("%s lies between %s and %s" % (N[p], actual, slot))
            p = parent[p]

    roots = [i for i in bone_ids if parent[i] not in bone_ids]
    root_bone = byname.get("Root")
    if "Hips" in mapping:
        h = mapping["Hips"]
        if root_bone is None or parent[h] != root_bone:
            hierarchy_errors.append("Hips is not a direct child of Root")
        if any(a in reverse for a in ancestors(h)):
            hierarchy_errors.append("Hips has a Humanoid ancestor")
    if root_bone is not None:
        outside = [N[i] for i in bone_ids if i != root_bone and root_bone not in ancestors(i)]
        if outside:
            hierarchy_errors.append("Bones outside Root: " + ", ".join(outside))
    else:
        hierarchy_errors.append("Team Root bone is missing")
    if root_bone is not None and np.linalg.norm(unity[root_bone][:3, 3]) > .001:
        hierarchy_errors.append("Root is not at the origin")
    pf("hierarchy", "Humanoid parent chains and single Root", hierarchy_errors,
       "Checked nearest mapped Humanoid ancestor for every mapped bone. Root bones: %s."
       % ", ".join(N[i] for i in roots))

    helpers = [i for i in bone_ids if i not in reverse]
    leaf = [N[i] for i in bone_ids if re.search(r"(_end|\.end)$", N[i], re.I)]
    pf("helpers", "Helper bones remain outside Humanoid chains", inserted,
       "%d helper bones: %s. Leaf-bone naming matches: %s. All detected helpers branch away from the mapped chains."
       % (len(helpers), ", ".join(N[i] for i in helpers), ", ".join(leaf) or "none")
       if not inserted else "Helpers: " + ", ".join(N[i] for i in helpers))

    # Skin clusters and bind poses.
    skin = {}
    mesh_data = []
    bind_errors = []
    max_bind_pos = 0.0
    max_bind_rot = 0.0
    cluster_data = []
    for cid, c in objs.items():
        if c.name != "Deformer" or len(c.props) < 3 or c.props[2] != "Cluster":
            continue
        linked = [l[1] for l in links if l[0] == "OO" and l[2] == cid and l[1] in models]
        idxn, wn = c.find("Indexes"), c.find("Weights")
        idx = list(idxn.props[0]) if idxn else []
        weights = list(wn.props[0]) if wn else []
        if len(idx) != len(weights):
            bind_errors.append("Mismatched skin index/weight counts in " + objname(c.props[1]))
        for bi in linked:
            positive = sum(1 for w in weights if float(w) > 0)
            skin[bi] = skin.get(bi, 0) + positive
        tl = c.find("TransformLink")
        if tl is not None and linked:
            b = np.array(tl.props[0], dtype=float).reshape(4, 4).T
            cur = world[linked[0]]
            dp = float(np.linalg.norm(b[:3, 3] - cur[:3, 3]) * meters)
            dr = float(np.max(np.abs(b[:3, :3] - cur[:3, :3])))
            max_bind_pos = max(max_bind_pos, dp)
            max_bind_rot = max(max_bind_rot, dr)
        cluster_data.append({"id": cid, "bones": linked, "indexes": idx, "weights": weights})

    max_influences = 0
    unweighted = 0
    bad_weights = 0
    for i, _ in order:
        if models[i].props[2] != "Mesh":
            continue
        for l in links:
            if l[0] != "OO" or l[2] != i or l[1] not in objs:
                continue
            g = objs[l[1]]
            if g.name != "Geometry" or g.find("Vertices") is None:
                continue
            verts = np.asarray(g.find("Vertices").props[0], dtype=float).reshape(-1, 3)
            gm = world[i] @ geometric_matrix(P[i])
            wf = verts @ gm[:3, :3].T + gm[:3, 3]
            uv = (wf @ C.T) * meters
            skin_ids = [x[1] for x in links if x[0] == "OO" and x[2] == l[1]
                        and x[1] in objs and objs[x[1]].name == "Deformer"]
            cluster_ids = {x[1] for x in links if x[0] == "OO" and x[2] in skin_ids}
            sums = np.zeros(len(verts))
            inf = np.zeros(len(verts), dtype=int)
            for c in cluster_data:
                if c["id"] not in cluster_ids:
                    continue
                for vi, w in zip(c["indexes"], c["weights"]):
                    vi = int(vi); w = float(w)
                    if vi < 0 or vi >= len(verts):
                        bind_errors.append("Skin vertex index out of range")
                        continue
                    sums[vi] += w
                    if w > 0:
                        inf[vi] += 1
                    if not math.isfinite(w) or w < 0:
                        bad_weights += 1
            if skin_ids and len(verts):
                max_influences = max(max_influences, int(inf.max()))
                unweighted += int(np.sum(sums <= 1e-6))
                bad_weights += int(np.sum(np.abs(sums - 1) > .001))
            if len(verts):
                mesh_data.append({
                    "name": N[i], "vertices": len(verts), "skinned": bool(skin_ids),
                    "min_unity_m": lst(uv.min(axis=0)), "max_unity_m": lst(uv.max(axis=0)),
                    "finite": bool(np.isfinite(uv).all()),
                })

    pose_count = 0
    for o in objs.values():
        if o.name == "Pose":
            pose_count += 1
            for pn in o.all("PoseNode"):
                ni, mi = pn.find("Node"), pn.find("Matrix")
                if ni and mi and ni.props[0] in models:
                    i = ni.props[0]
                    b = np.array(mi.props[0], dtype=float).reshape(4, 4).T
                    max_bind_pos = max(max_bind_pos, float(np.linalg.norm(b[:3, 3] - world[i][:3, 3]) * meters))
                    max_bind_rot = max(max_bind_rot, float(np.max(np.abs(b[:3, :3] - world[i][:3, :3]))))
    if max_bind_pos > .001 or max_bind_rot > .001:
        bind_errors.append("Bind pose differs from exported node transforms")
    skin_problems = list(bind_errors)
    if unweighted or bad_weights:
        skin_problems.append("%d unweighted vertices; %d invalid or non-normalized weight sums" % (unweighted, bad_weights))
    if max_influences > 4:
        skin_problems.append("%d influences on a vertex (default Unity limit 4)" % max_influences)
    if mesh_data:
        pf("skin", "Skin weights and bind pose consistency", skin_problems,
           "%d skin clusters, %d saved pose(s). Max bind-position difference %.6f m; max linear-transform difference %.6f. "
           "Max influences %d; unweighted vertices %d." %
           (len(cluster_data), pose_count, max_bind_pos, max_bind_rot, max_influences, unweighted))
    else:
        check("skin", "Skin weights and bind pose consistency", "UNVERIFIED", "No mesh geometry in FBX.")

    root_weights = skin.get(root_bone, 0) if root_bone is not None else 0
    weighted_helpers = [N[i] for i in helpers if skin.get(i, 0) > 0]
    prop_weighted = [N[i] for i in helpers if "Prop" in N[i] and skin.get(i, 0) > 0]
    check("root_weights", "Root bone does not deform the mesh", "FAIL" if root_weights else "PASS",
          "Root has %d nonzero FBX skin weights. Weighted helpers: %s. "
          "Root has %d direct child object(s). Unity's mapper can promote a weighted or branching ancestor above Hips "
          "into the Hips slot, so Root must remain unweighted."
          % (root_weights, ", ".join(weighted_helpers) or "none",
             len(children[root_bone]) if root_bone is not None else 0))
    pf("props", "Weapon socket helpers carry no skin weights",
       ["Weighted socket " + n for n in prop_weighted], "Checked exported weights of helper bones containing 'Prop'.")

    # Blender cross-check.
    blender_result = None
    blender_exe = args.blender or shutil.which("blender")
    if blender_exe and not args.no_blender:
        with tempfile.TemporaryDirectory(prefix="rig-check-") as td:
            dest = str(Path(td) / "blender.json")
            cmd = [blender_exe, "-b", "--factory-startup", "-noaudio", "--disable-autoexec",
                   "--python-exit-code", "1", "--python", str(Path(__file__).resolve()), "--",
                   "--_blender-worker", str(fbx), str(blend) if blend else "", dest]
            env = dict(os.environ, PYTHONDONTWRITEBYTECODE="1")
            try:
                cp = subprocess.run(cmd, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True,
                                    timeout=120, env=env, cwd=td)
                if cp.returncode == 0 and Path(dest).is_file():
                    blender_result = json.loads(Path(dest).read_text())
                else:
                    check("blender", "Blender cross-check", "UNVERIFIED",
                          "Blender failed (%s): %s" % (cp.returncode, (cp.stderr or cp.stdout)[-1500:]))
            except (OSError, subprocess.TimeoutExpired) as e:
                check("blender", "Blender cross-check", "UNVERIFIED", str(e))
    else:
        check("blender", "Blender cross-check", "UNVERIFIED", "Blender unavailable or disabled.")

    def as_blender_from_unity(v):
        # Standard Unity -> Blender: undo X reflection and Y/Z conversion.
        return np.array([-v[0], -v[2], v[1]], dtype=float)

    source = None
    source_bones = {}
    direct = None
    if blender_result:
        errs = []
        maxp = maxa = 0.
        imported = blender_result["fbx"]["armatures"]
        ib = {}
        for a in imported:
            for n, b in a["bones"].items():
                if n in ib:
                    errs.append("Duplicate imported bone " + n)
                ib[n] = b
        if set(ib) != set(byname):
            errs.append("Blender and raw FBX bone sets differ")
        for n, i in byname.items():
            if n not in ib:
                continue
            b = ib[n]
            maxp = max(maxp, float(np.linalg.norm(as_blender_from_unity(unity[i][:3, 3]) - b["head"])))
            for k in range(3):
                maxa = max(maxa, angle(as_blender_from_unity(bone_frame(i)[:, k]), b["axes"][k]))
            expected_parent = N[parent[i]] if parent[i] in bone_ids else None
            if b["parent"] != expected_parent:
                errs.append("Parent mismatch for " + n)
        if blender_result.get("blend"):
            arms = blender_result["blend"]["armatures"]
            if len(arms) == 1:
                source = arms[0]
                source_bones = source["bones"]
            else:
                errs.append("Expected one source armature, found %d" % len(arms))
        if maxp > .001 or maxa > .1:
            errs.append("Raw FBX and Blender reimport disagree")
        pf("blender", "Raw FBX agrees with Blender reimport", errs,
           "Blender %s. Maximum position difference %.6f m; maximum axis difference %.4f degrees."
           % (blender_result["blender_version"], maxp, maxa))

        if source:
            errs = []
            sp = sa = 0.
            if set(source_bones) != set(byname):
                errs.append("Source and exported bone sets differ")
            for n, i in byname.items():
                if n not in source_bones:
                    continue
                b = source_bones[n]
                scale = blender_result["blend"]["unit_scale"]
                sp = max(sp, float(np.linalg.norm(as_blender_from_unity(unity[i][:3, 3]) - np.array(b["head"]) * scale)))
                for k in range(3):
                    sa = max(sa, angle(as_blender_from_unity(bone_frame(i)[:, k]), b["axes"][k]))
                if b["parent"] != (N[parent[i]] if parent[i] in bone_ids else None):
                    errs.append("Source parent mismatch for " + n)
            if sp > .001 or sa > .1:
                errs.append("Source and export transforms differ")
            posed = [n for n, b in source_bones.items() if b["pose_delta"] > 1e-4]
            if posed:
                errs.append("Non-rest pose on " + ", ".join(posed))
            bl = blender_result["blend"]
            constrained = [n for n, b in source_bones.items() if b["constraints"]]
            pf("source", "Source .blend matches FBX and is in rest pose", errs,
               "Maximum position difference %.6f m; maximum axis difference %.4f degrees. "
               "Source units: %s, scale %s. Actions: %s. Constrained bones: %s."
               % (sp, sa, bl["unit_system"], bl["unit_scale"], ", ".join(bl["actions"]) or "none",
                  ", ".join(constrained) or "none"))
        # Independent comparison entirely within Blender: no Unity coordinate
        # conversion is used to obtain these directions.
        if source:
            direct_errors = []
            direct_rows = []
            axis_max = [0.0, 0.0, 0.0]
            conjugated_max = [0.0, 0.0, 0.0]
            conjugated_reversed = [0, 0, 0]
            connected_max = 0.0
            connected_count = 0
            for n, b in source_bones.items():
                if n not in ib or n not in byname:
                    direct_errors.append("Cannot compare missing bone " + n)
                    continue
                src_dir = np.asarray(b["tail"], float) - np.asarray(b["head"], float)
                imp_dir = np.asarray(ib[n]["tail"], float) - np.asarray(ib[n]["head"], float)
                da = angle(src_dir, imp_dir)
                if not math.isfinite(da) or da > .1:
                    direct_errors.append("%s direction differs by %.4f degrees" % (n, da))
                for k in range(3):
                    axis_max[k] = max(axis_max[k], angle(b["axes"][k], ib[n]["axes"][k]))
                    # Reproduce the previous comparison, which treated the
                    # columns of the conjugated Unity transform as authored axes.
                    old = angle(as_blender_from_unity(frame(unity[byname[n]])[:, k]), b["axes"][k])
                    conjugated_max[k] = max(conjugated_max[k], old)
                    if old > 179:
                        conjugated_reversed[k] += 1
                pp = b["parent"]
                if b["connected"] and pp in ib and pp in source_bones:
                    joint_dir = np.asarray(ib[n]["head"], float) - np.asarray(ib[pp]["head"], float)
                    parent_dir = np.asarray(source_bones[pp]["tail"], float) - np.asarray(source_bones[pp]["head"], float)
                    ca = angle(parent_dir, joint_dir)
                    connected_count += 1
                    if not math.isfinite(ca) or ca > .1:
                        direct_errors.append("%s -> %s joint direction differs by %.4f degrees" % (pp, n, ca))
                    else:
                        connected_max = max(connected_max, ca)
                direct_rows.append({
                    "bone": n,
                    "source_head_to_tail": lst(unit(src_dir)),
                    "reimported_head_to_tail": lst(unit(imp_dir)),
                    "difference_deg": round(da, 6) if math.isfinite(da) else None,
                })
            direct_max = max((r["difference_deg"] or 0.0 for r in direct_rows), default=0.0)
            if any(not math.isfinite(v) or v > .1 for v in axis_max):
                direct_errors.append("Source and reimported Blender axes differ")
            direct = {
                "bone_count": len(direct_rows),
                "max_head_to_tail_difference_deg": direct_max,
                "connected_joint_count": connected_count,
                "max_connected_joint_difference_deg": round(connected_max, 6),
                "max_blender_axis_difference_deg": [round(v, 6) for v in axis_max],
                "conjugated_basis_max_difference_deg": [round(v, 6) for v in conjugated_max],
                "conjugated_basis_reversed_bone_counts": conjugated_reversed,
                "bones": direct_rows,
            }
            pf("blender_direct", "Independent bone-direction comparison in Blender space", direct_errors,
               "Compared %d source head-to-tail vectors with the reimported FBX directly in Blender, without Unity conversion. "
               "Maximum difference %.4f degrees; %d connected joint directions differ by at most %.4f degrees. "
               "Maximum Blender X/Y/Z axis differences: %.4f / %.4f / %.4f degrees."
               % (len(direct_rows), direct_max, connected_count, connected_max, *axis_max))

    # Scale and transforms.
    scale_errors = []
    nodes = []
    min_scale, max_scale = float("inf"), float("-inf")
    for i, d in order:
        local = local_matrix(P[i])
        wm = unity[i]
        ls = np.linalg.svd(local[:3, :3], compute_uv=False)
        ws = np.linalg.svd(wm[:3, :3], compute_uv=False)
        min_scale = min(min_scale, float(ws.min()))
        max_scale = max(max_scale, float(ws.max()))
        if not np.isfinite(wm).all():
            scale_errors.append(N[i] + " has a non-finite transform")
        if np.min(ws) < 1e-8:
            scale_errors.append(N[i] + " has zero or near-zero scale")
        if np.linalg.det(local[:3, :3]) <= 0 or np.linalg.det(wm[:3, :3]) <= 0:
            scale_errors.append(N[i] + " has a negative or reflected scale")
        if np.max(ls) - np.min(ls) > 1e-4 or np.max(ws) - np.min(ws) > 1e-4:
            scale_errors.append(N[i] + " has non-uniform scale")
        if np.max(np.abs(ws - 1)) > 1e-3:
            scale_errors.append("%s world scale %s differs from 1" % (N[i], lst(ws)))
        gm = geometric_matrix(P[i])
        if not np.allclose(gm, np.eye(4), atol=1e-6):
            sv = np.linalg.svd(gm[:3, :3], compute_uv=False)
            if np.max(sv) - np.min(sv) > 1e-4 or np.linalg.det(gm[:3, :3]) <= 0:
                scale_errors.append(N[i] + " has non-uniform or reflected geometric transform")
        inherit = P[i].get("InheritType", 0)
        if inherit not in (0, 1, 2):
            scale_errors.append(N[i] + " has unknown inheritance type")
        nodes.append({
            "name": N[i], "type": text(models[i].props[2]),
            "parent": N.get(parent[i]), "path": path(i), "depth": d,
            "humanoid_slot": reverse.get(i),
            "local_translation_fbx": lst(P[i].get("Lcl Translation", [0, 0, 0]), 8),
            "local_rotation_euler_fbx_deg": lst(P[i].get("Lcl Rotation", [0, 0, 0]), 8),
            "local_scale_fbx": lst(P[i].get("Lcl Scaling", [1, 1, 1]), 8),
            "world_position_fbx": lst(world[i][:3, 3], 8),
            "rest_position_unity_m": lst(wm[:3, 3], 8),
            "world_axes_unity": [lst(bone_frame(i)[:, k], 8) for k in range(3)],
            "unity_transform_basis_axes": [lst(frame(wm)[:, k], 8) for k in range(3)],
            "world_singular_scales": lst(ws, 8),
            "world_determinant": round(float(np.linalg.det(wm[:3, :3])), 8),
            "weighted_vertices": skin.get(i, 0),
        })
    node_by_id = {i: n for (i, _), n in zip(order, nodes)}
    pf("transforms", "Uniform, positive unit-scale transforms", scale_errors,
       "Checked all %d FBX model nodes. World singular-value scale range %.8f to %.8f; non-uniformity tolerance 0.0001, unit-scale tolerance 0.001."
       % (len(models), min_scale, max_scale))

    unit_errors = []
    if abs(unit_factor - 100.) > 1e-6:
        unit_errors.append("UnitScaleFactor is %s; team export convention expects 100" % unit_factor)
    if blender_result and blender_result.get("blend"):
        bl = blender_result["blend"]
        if abs(bl["unit_scale"] - 1) > 1e-6 or bl["unit_system"] != "METRIC":
            unit_errors.append("Source scene is not metric with unit scale 1")
        for ob in bl["armatures"] + bl["meshes"]:
            if not np.allclose(ob["world_scale"], [1, 1, 1], atol=1e-4):
                unit_errors.append("Source object %s has unapplied scale %s" % (ob["name"], ob["world_scale"]))
            if not np.allclose(ob["rotation_euler"], [0, 0, 0], atol=1e-4):
                unit_errors.append("Source object %s has unapplied rotation" % ob["name"])
    pf("units", "Source meters and FBX unit metadata", unit_errors,
       "UnitScaleFactor = %g, meaning %g m per FBX unit (FBX metadata is relative to centimeters)."
       % (unit_factor, meters))

    height = {}
    if mesh_data:
        ymin = min(m["min_unity_m"][1] for m in mesh_data)
        ymax = max(m["max_unity_m"][1] for m in mesh_data)
        height.update(mesh_min_y=ymin, mesh_max_y=ymax, mesh_extent=ymax - ymin)
    if "Head" in source_bones:
        height["source_head_tail_y"] = source_bones["Head"]["tail"][2] * blender_result["blend"]["unit_scale"]
    if "Hips" in mapping:
        height["hips_y"] = float(pos("Hips")[1])
    if "Head" in mapping:
        height["head_joint_y"] = float(pos("Head")[1])
    herr = []
    if mesh_data:
        if abs(height["mesh_max_y"] - args.height) > args.height_tolerance:
            herr.append("Mesh top differs from %.3f m" % args.height)
        if abs(height["mesh_min_y"]) > .02:
            herr.append("Mesh bottom is more than 2 cm from the floor")
        if any(not m["finite"] for m in mesh_data):
            herr.append("Mesh contains non-finite vertices")
    if "source_head_tail_y" in height and abs(height["source_head_tail_y"] - args.height) > args.height_tolerance:
        herr.append("Source Head tail differs from target height")
    if not mesh_data and "source_head_tail_y" not in height:
        check("height", "Character height", "UNVERIFIED", "Neither mesh nor source Head tail is available.")
    else:
        pf("height", "Character height and floor placement", herr,
           "Target %.3f m ± %.3f m. " % (args.height, args.height_tolerance)
           + ", ".join("%s = %.4f m" % kv for kv in height.items()))

    # Length checks. FBX stores joints, not Blender bone tails.
    length_errors = []
    lengths = {}
    for n, b in source_bones.items():
        lengths[n] = b["length"] * blender_result["blend"]["unit_scale"]
        if lengths[n] < .001:
            length_errors.append("Source bone %s length %.6f m" % (n, lengths[n]))
    for i in bone_ids:
        if parent[i] in bone_ids:
            dist = float(np.linalg.norm(unity[i][:3, 3] - unity[parent[i]][:3, 3]))
            node_by_id[i]["distance_from_parent_m"] = round(dist, 8)
            if dist < .001:
                length_errors.append("%s coincides with parent %s" % (N[i], N[parent[i]]))
    if source_bones:
        pf("lengths", "Nonzero bone lengths", length_errors,
           "%d source bones checked, including terminal bones; minimum source length %.4f m. "
           "FBX parent-child joint distances also checked." % (len(lengths), min(lengths.values())))
    elif length_errors:
        pf("lengths", "Nonzero bone lengths", length_errors, "Checked FBX joint distances.")
    else:
        check("lengths", "Nonzero bone lengths", "UNVERIFIED",
              "FBX joint distances are nonzero, but terminal bone lengths require the source .blend.")

    # Facing.
    facing = {}
    ferr = []
    axis_expected = {"UpAxis": 1, "UpAxisSign": 1, "FrontAxis": 2, "FrontAxisSign": 1, "CoordAxis": 0, "CoordAxisSign": 1}
    axis_err = ["%s=%s" % (k, gs[k]) for k, v in axis_expected.items() if gs[k] != v]
    pf("axes", "FBX global axis convention", axis_err,
       "Team convention: Up +Y, Front +Z, Coord +X. Actual: " +
       ", ".join("%s=%s" % (k, gs[k]) for k in axis_expected))

    needed = ["Hips", "Head", "LeftUpperLeg", "RightUpperLeg", "LeftUpperArm", "RightUpperArm", "LeftFoot", "RightFoot"]
    if all(s in mapping for s in needed):
        right = unit(unit(pos("RightUpperLeg") - pos("LeftUpperLeg")) +
                     unit(pos("RightUpperArm") - pos("LeftUpperArm")))
        up = unit((pos("LeftUpperArm") + pos("RightUpperArm") - pos("LeftUpperLeg") - pos("RightUpperLeg")) / 2)
        forward = unit(np.cross(right, up))
        facing["body_forward_unity"] = lst(forward)
        facing["body_forward_angle_to_plus_z_deg"] = round(angle(forward, [0, 0, 1]), 4)
        facing["body_up_angle_to_plus_y_deg"] = round(angle(pos("Head") - pos("Hips"), [0, 1, 0]), 4)
        if facing["body_forward_angle_to_plus_z_deg"] > 5:
            ferr.append("Body does not face predicted Unity +Z")
        if facing["body_up_angle_to_plus_y_deg"] > 5:
            ferr.append("Body is not upright along predicted Unity +Y")
        for side in ["Left", "Right"]:
            for part in ["UpperLeg", "UpperArm"]:
                x = pos(side + part)[0]
                if (side == "Left" and x >= 0) or (side == "Right" and x <= 0):
                    ferr.append("%s%s is on the wrong side (X=%.4f)" % (side, part, x))
            if side + "Toes" in mapping:
                toe = pos(side + "Toes") - pos(side + "Foot")
                horizontal = np.array([toe[0], 0, toe[2]])
                a = angle(horizontal, [0, 0, 1])
                facing[side + "_toe_angle_to_plus_z_deg"] = round(a, 4)
                if a > 15:
                    ferr.append(side + " toes do not point toward +Z")
        if "Jaw" in mapping:
            jaw = pos("Jaw") - pos("Head")
            facing["jaw_offset_from_head_unity"] = lst(jaw)
        if root_bone is not None:
            facing["root_local_y_unity"] = lst(bone_frame(root_bone)[:, 1])
        pf("facing", "Predicted Unity facing and left/right sides", ferr,
           "Predicted body forward %s; deviation from +Z %.3f°. Conversion applied to FBX coordinates: "
           "X negated for left-handed Unity coordinates." % (fmtvec(forward), facing["body_forward_angle_to_plus_z_deg"]))
    else:
        check("facing", "Predicted Unity facing and left/right sides", "UNVERIFIED", "Required landmark bones are missing.")

    # T-pose and palms.
    arms = {}
    terr = []
    palm_err = []
    for side, sign in [("Left", -1), ("Right", 1)]:
        outward = np.array([sign, 0., 0.])
        for a, b, limit in [
            ("Shoulder", "UpperArm", 20), ("UpperArm", "LowerArm", 5),
            ("LowerArm", "Hand", 5), ("UpperArm", "Hand", 5),
            ("Hand", "MiddleProximal", 10),
        ]:
            sa, sb = side + a, side + b
            if sa not in mapping or sb not in mapping:
                continue
            v = pos(sb) - pos(sa)
            u = unit(v)
            dev = angle(v, outward)
            arms[sa + " -> " + sb] = {
                "angle_from_outward_horizontal_deg": round(dev, 4),
                "elevation_deg": round(float(np.degrees(math.asin(np.clip(u[1], -1, 1)))), 4),
                "forward_angle_deg": round(float(np.degrees(math.asin(np.clip(u[2], -1, 1)))), 4),
                "length_m": round(float(np.linalg.norm(v)), 6),
                "tolerance_deg": limit,
            }
            if not math.isfinite(dev) or dev > limit:
                terr.append("%s -> %s deviates %.3f° (limit %.1f°)" % (sa, sb, dev, limit))
        hs = [side + n for n in ["Hand", "IndexProximal", "LittleProximal", "MiddleProximal"]]
        if all(s in mapping for s in hs):
            forward = pos(side + "MiddleProximal") - pos(side + "Hand")
            across = pos(side + "IndexProximal") - pos(side + "LittleProximal")
            # For the left hand, use the opposite cross product to obtain dorsal direction.
            dorsal = unit(np.cross(across, forward)) if side == "Right" else unit(np.cross(forward, across))
            a = angle(dorsal, [0, 1, 0])
            arms[side + " hand dorsal"] = {"dorsal_unity": lst(dorsal), "angle_from_up_deg": round(a, 4)}
            if not math.isfinite(a) or a > 15:
                palm_err.append(side + " dorsal hand direction differs from up by %.2f°" % a)
        else:
            palm_err.append(side + " finger landmarks unavailable")
        if side + "Hand" not in mapping or side + "UpperArm" not in mapping or side + "LowerArm" not in mapping:
            terr.append(side + " arm landmarks missing")
    pf("tpose", "T-pose arm angles", terr, "Angles measured between exported joint positions; see T-pose table.")
    pf("palms", "Palms face downward", palm_err,
       "Derived from wrist, index and little-finger positions. " +
       "; ".join("%s dorsal differs from +Y by %.3f°" % (s, arms[s + " hand dorsal"]["angle_from_up_deg"])
                 for s in ["Left", "Right"] if s + " hand dorsal" in arms))

    # Symmetry and rolls.
    sym_errors = []
    max_sym = 0.
    mirror_results = []
    M = np.diag([-1., 1., 1.])
    for slot in mapping:
        if not slot.startswith("Left"):
            continue
        other = "Right" + slot[4:]
        if other not in mapping:
            continue
        li, ri = mapping[slot], mapping[other]
        d = float(np.linalg.norm(M @ pos(slot) - pos(other)))
        max_sym = max(max_sym, d)
        if d > .001:
            sym_errors.append("%s/%s asymmetry %.4f m" % (slot, other, d))

    for i in bone_ids:
        n = N[i]
        other = None
        if n.endswith("_L"):
            other = n[:-2] + "_R"
        elif "_L_" in n:
            other = n.replace("_L_", "_R_")
        elif n.startswith("Left"):
            other = "Right" + n[4:]
        if other and other in byname:
            j = byname[other]
            fl, fr = bone_frame(i), bone_frame(j)
            # A mirrored right-handed frame must flip one axis to regain positive determinant.
            candidates = {}
            for k in range(3):
                signs = np.ones(3); signs[k] = -1
                expected = M @ fl @ np.diag(signs)
                err = max(angle(expected[:, a], fr[:, a]) for a in range(3))
                candidates["XYZ"[k]] = err
            best = min(candidates, key=candidates.get)
            mirror_results.append({
                "left": n, "right": other,
                "mirrored_frame_error_deg": round(candidates[best], 4),
                "flipped_local_axis": best,
                "left_z_unity": lst(fl[:, 2], 4), "right_z_unity": lst(fr[:, 2], 4),
            })
    pf("symmetry", "Left/right joint symmetry", sym_errors,
       "Maximum mirrored joint-position difference %.6f m (tolerance 0.001 m)." % max_sym)

    twists = []
    sudden = []
    alignment_errors = []
    for i in bone_ids:
        p = parent[i]
        if p not in bone_ids:
            continue
        fi, fp = bone_frame(i), bone_frame(p)
        t = twist(fp, fi)
        direction = angle(fi[:, 1], fp[:, 1])
        offset = unity[i][:3, 3] - unity[p][:3, 3]
        entry = {
            "parent": N[p], "bone": N[i],
            "direction_change_deg": round(direction, 4),
            "relative_twist_deg": round(t, 4),
            "parent_axis_to_child_joint_deg": round(angle(fp[:, 1], offset), 4),
        }
        twists.append(entry)
        node_by_id[i]["relative_twist_deg"] = round(t, 4)
        if i in reverse and p in reverse and abs(t) > 90:
            sudden.append(entry)

    landmark_errors = []
    for slot, i in mapping.items():
        z = bone_frame(i)[:, 2]
        expected = None
        if slot in ["Hips", "Spine", "Chest", "UpperChest", "Neck", "Head"]:
            expected = np.array([0., 0., 1.])
        elif any(k in slot for k in ["Shoulder", "UpperArm", "LowerArm", "Hand"]) or any(
            k in slot for k in ["Index", "Middle", "Ring", "Little"]):
            expected = np.array([0., 1., 0.])
        elif slot.startswith("Left") and any(k in slot for k in ["UpperLeg", "LowerLeg", "Foot"]):
            expected = np.array([0., 0., 1.])
        elif slot == "LeftToes":
            expected = np.array([0., 1., 0.])
        elif slot.startswith("Right") and any(k in slot for k in ["UpperLeg", "LowerLeg", "Foot"]):
            expected = np.array([0., 0., -1.])
        elif slot == "RightToes":
            expected = np.array([0., -1., 0.])
        if expected is not None:
            y = bone_frame(i)[:, 1]
            projected = expected - y * np.dot(expected, y)
            a = angle(z, projected)
            if a > 15:
                landmark_errors.append("%s local +Z differs from team roll convention by %.2f°" % (N[i], a))
        # Check that a bone points toward its principal child joint.
        principal = [mapping[s] for s in mapping if parent[mapping[s]] == i and rules.get(s, [None])[0] == slot]
        if slot in ["Hips", "UpperChest", "Chest", "Head", "LeftHand", "RightHand"]:
            principal = []
        for c in principal:
            a = angle(bone_frame(i)[:, 1], unity[c][:3, 3] - unity[i][:3, 3])
            if a > 15:
                alignment_errors.append("%s local +Y differs from direction to %s by %.2f°" % (N[i], N[c], a))
    mirror_bad = [m for m in mirror_results if m["mirrored_frame_error_deg"] > 5]
    roll_problems = alignment_errors + landmark_errors + [
        "%s/%s frames do not mirror (%.2f°)" % (m["left"], m["right"], m["mirrored_frame_error_deg"])
        for m in mirror_bad]
    pf("rolls", "Bone orientation and left/right roll consistency", roll_problems,
       "Local +Y alignment, team roll convention and mirrored frames checked. "
       "Large relative roll changes between mapped bones: %s. These occur where a bone changes direction "
       "and are consistent with the authored roll convention; they are not by themselves deformation errors."
       % (", ".join("%s -> %s (%.1f°)" % (t["parent"], t["bone"], t["relative_twist_deg"]) for t in sudden) or "none"))

    # Naming diagnostics.
    def side_match(name, left):
        if ("left" if left else "right") in name.lower():
            return True
        pattern = r"(^|.*[ \.:_-])" + ("[lL]" if left else "[rR]") + r"($|[ \.:_-].*)"
        return re.search(pattern, name) is not None
    side_errors = []
    side_count = 0
    for slot, i in mapping.items():
        expected_left = slot.startswith("Left")
        expected_right = slot.startswith("Right")
        l, r = side_match(N[i], True), side_match(N[i], False)
        if expected_left or expected_right:
            side_count += 1
        if (l, r) != (expected_left, expected_right):
            side_errors.append("%s -> left=%s right=%s" % (N[i], l, r))
    pf("naming", "Descriptive names and left/right tokens", side_errors,
       "%d paired mapped bones match the side-detection expressions in Unity 6000.2.10f1 AvatarAutoMapper. "
       "This checks name tokens only; a successful live auto-map is not implied." % side_count)

    # Approximate Unity's validity test for the skinned hierarchy.
    def determine(valid_override=False):
        valid = {}
        def rec(i):
            child_count = sum(1 for c in children[i] if rec(c))
            actual = valid_override or child_count > 1
            if skin.get(i, 0) > 0:
                actual = True
            if models[i].props[2] == "Mesh" and not any(m["skinned"] and m["name"] == N[i] for m in mesh_data):
                actual = True
            if actual:
                valid[i] = True
            elif child_count:
                valid[i] = False
            return i in valid
        for c in children[0]:
            rec(c)
        return valid
    valid = determine(False)
    if len(valid) < 15:
        valid = determine(True)
    for i in models:
        node_by_id[i]["estimated_unity_mapping_valid"] = valid.get(i)

    hips_candidates = []
    if "Hips" in mapping:
        for a in ancestors(mapping["Hips"]):
            if valid.get(a, False):
                hips_candidates.append(N[a])
            else:
                break
    check("hips_risk", "Hips ancestor promotion risk", "FAIL" if hips_candidates else "PASS",
          "Estimated ancestors Unity would promote over Hips: %s. Root is estimated as %s."
          % (", ".join(hips_candidates) or "none",
             ("a valid mapped-mesh bone" if valid.get(root_bone) else "not an active skin bone")))

    animations = [o for o in objs.values() if o.name in ("AnimationStack", "AnimationCurve", "AnimationCurveNode")]
    if not animations:
        check("animation", "Exported animation curves", "PASS",
              "No animation stacks or curves are embedded. The file contains a static rest pose.")
    else:
        check("animation", "Exported animation curves", "UNVERIFIED",
              "%d animation objects found. This static checker does not evaluate animation playback." % len(animations))

    # Record containment and bent joints as informational measurements.
    bends = {}
    for side in ["Left", "Right"]:
        for label, a, b, c in [
            ("elbow", "UpperArm", "LowerArm", "Hand"),
            ("knee", "UpperLeg", "LowerLeg", "Foot"),
        ]:
            ss = [side + x for x in [a, b, c]]
            if all(s in mapping for s in ss):
                bends[side + " " + label] = round(angle(pos(ss[1]) - pos(ss[0]), pos(ss[2]) - pos(ss[1])), 4)

    mapper_input = build_mapper_input(order, parent, N, unity, valid)
    mapper_result = None
    if args.unity_mapper:
        mapper_result = run_unity_mapper(args, mapper_input, out, fbx, mapping, N, reverse)
        if mapper_result.get("error"):
            check("offline_mapper", "Offline execution of Unity reference automapper", "UNVERIFIED", mapper_result["error"])
        else:
            actual = mapper_result["mapping"]
            expected = {s: N[i] for s, i in mapping.items()}
            diffs = []
            for s in sorted(set(actual) | set(expected)):
                if actual.get(s) != expected.get(s):
                    diffs.append("%s: got %s, expected %s" % (s, actual.get(s), expected.get(s)))
            pf("offline_mapper", "Offline execution of Unity reference automapper", diffs,
               "%d/%d expected mappings agree with the unmodified Unity 6000.2.10f1 AvatarAutoMapper.cs "
               "compiled against minimal offline stubs. Source SHA-256 %s."
               % (sum(actual.get(s) == n for s, n in expected.items()), len(expected), mapper_result["sha256"]))

    check("live_automap", "Live Unity Humanoid auto-mapping", "UNVERIFIED",
          "No live Unity import was done. Confirm every Body, Head and Hand slot in Rig > Configure.")
    check("live_import", "Live Unity scale, facing, deformation and root motion", "UNVERIFIED",
          "Requires the Unity 6000.2 Editor and actual animation clips.")

    after = {}
    for p in before:
        after[p] = sha256(p) if Path(p).is_file() else None
    current_trees = {}
    for p in protected:
        current_trees.update(tree_hashes(p))
    changed = [p for p in before if before[p] != after[p]]
    added = [p for p in current_trees if p not in before]
    pf("readonly", "Input art files unchanged", ["Changed or removed " + p for p in changed] +
       ["Added " + p for p in added], "SHA-256 comparison across %d input files." % len(before))

    unity_found = find_unity()
    header = root.find("FBXHeaderExtension")
    creator = header.find("Creator") if header else None
    stamp = header.find("CreationTimeStamp") if header else None
    timestamp = {}
    if stamp:
        for c in stamp.children:
            if c.props:
                timestamp[c.name] = c.props[0]

    data = {
        "generated_at": datetime.datetime.now().astimezone().isoformat(timespec="seconds"),
        "fbx": str(fbx), "blend": str(blend) if blend else None,
        "fbx_version": version,
        "creator": text(creator.props[0]) if creator else None,
        "fbx_creation_timestamp": timestamp,
        "live_unity_import": False,
        "unity_executables_found": unity_found,
        "global_settings": gs,
        "meters_per_fbx_unit": meters,
        "fbx_to_predicted_unity_linear": lst(C),
        "input_sha256": before,
        "counts": {"all_bones": len(bone_ids), "mapped": len(mapping), "helpers": len(helpers)},
        "mapping": {s: (N[mapping[s]] if s in mapping else None) for s in TEAM_NAMES},
        "height": {k: round(float(v), 6) for k, v in height.items()},
        "meshes": mesh_data, "facing": facing, "arms": arms, "joint_bend_angles_deg": bends,
        "nodes": nodes, "twists": twists, "mirrored_frames": mirror_results,
        "direct_blender_orientation": direct,
        "source_blend": blender_result.get("blend") if blender_result else None,
        "offline_unity_mapper": mapper_result,
        "checks": checks,
    }
    return data


def build_mapper_input(order, parent, N, unity, valid):
    ids = {i: k for k, (i, _) in enumerate(order)}
    return [{
        "index": k, "parent": ids.get(parent[i], -1), "name": N[i],
        "position": [float(x) for x in unity[i][:3, 3]],
        "valid": valid.get(i),
    } for k, (i, _) in enumerate(order)]


def find_unity():
    found = []
    for n in ["Unity", "unity", "unity-editor", "UnityHub"]:
        p = shutil.which(n)
        if p:
            found.append(p)
    for pattern in ["/opt/Unity*/Editor/Unity", "/opt/unity*/Editor/Unity",
                    str(Path.home() / "Unity/Hub/Editor/*/Editor/Unity"),
                    "/usr/share/unity*/Editor/Unity"]:
        found.extend(glob.glob(pattern))
    return sorted(set(found))


def fmtvec(v, digits=4):
    if v is None:
        return "-"
    vals = []
    for x in v:
        x = float(x)
        if abs(x) < .5 * 10 ** (-digits):
            x = 0.
        vals.append(("%." + str(digits) + "f") % x)
    return "(" + ", ".join(vals) + ")"


def run_unity_mapper(args, nodes, out, fbx, mapping, N, reverse):
    import base64, copy
    source = Path(args.unity_mapper).resolve()
    mcs, mono = shutil.which("mcs"), shutil.which("mono")
    if not source.is_file():
        return {"error": "Mapper source not found: " + str(source)}
    if not mcs or not mono:
        return {"error": "Offline mapper requires mcs and mono."}
    harness = HERE / "mapper_harness.cs"
    if not harness.is_file():
        return {"error": "Missing mapper harness: " + str(harness)}
    try:
        with tempfile.TemporaryDirectory(prefix="rig-mapper-") as td:
            td = Path(td)
            exe = td / "mapper.exe"
            cp = subprocess.run([mcs, "-nologo", "-out:" + str(exe), str(source), str(harness)],
                                text=True, stdout=subprocess.PIPE, stderr=subprocess.PIPE, timeout=60)
            if cp.returncode:
                return {"error": "Mapper compilation failed: " + (cp.stdout + cp.stderr)[-2000:]}

            def run(ns):
                f = td / "input.tsv"
                lines = []
                for n in ns:
                    v = "-" if n["valid"] is None else ("1" if n["valid"] else "0")
                    lines.append("\t".join([str(n["parent"])] + [repr(x) for x in n["position"]] +
                                           [v, base64.b64encode(n["name"].encode("utf-8")).decode("ascii")]))
                f.write_text("\n".join(lines) + "\n")
                cp = subprocess.run([mono, str(exe), str(f)], text=True, stdout=subprocess.PIPE,
                                    stderr=subprocess.PIPE, timeout=60)
                if cp.returncode:
                    raise RuntimeError((cp.stderr or cp.stdout)[-2000:])
                return dict(line.split("\t", 1) for line in cp.stdout.splitlines() if line)

            result = {"mapping": run(nodes), "sha256": sha256(source), "source": str(source)}
            # Diagnostic only: what happens if Root is treated as a weighted bone?
            altered = copy.deepcopy(nodes)
            for n in altered:
                if n["name"] == "Root":
                    n["valid"] = True
            result["diagnostic_if_root_is_valid_skin_bone"] = run(altered).get("Hips")
            return result
    except (OSError, RuntimeError, subprocess.TimeoutExpired) as e:
        return {"error": str(e)}


U = "https://docs.unity3d.com/6000.2/Documentation/"
US = "https://github.com/Unity-Technologies/UnityCsReference/blob/6000.2.10f1/Editor/Mono/Inspector/Avatar/"

def write_report(d, path):
    def esc(s):
        return str(s).replace("|", "\\|").replace("\n", " ")
    L = []
    add = L.append
    counts = Counter(c["status"] for c in d["checks"])
    add("# Dark Paladin — offline Humanoid rig check")
    add("")
    add("**No live Unity import was done.** This report is based on the raw binary FBX and, when available, "
        "a read-only Blender cross-check. Unity coordinates below are predictions.")
    add("")
    add("- Generated: " + d["generated_at"])
    add("- FBX: `%s`" % d["fbx"])
    add("- Blender source: `%s`" % (d["blend"] or "none"))
    add("- FBX SHA-256: `%s`" % d["input_sha256"].get(d["fbx"], ""))
    add("- Creator: %s; binary FBX version %s." % (d["creator"], d["fbx_version"]))
    add("- Bones: %d total; %d intended Humanoid mappings; %d helpers." %
        (d["counts"]["all_bones"], d["counts"]["mapped"], d["counts"]["helpers"]))
    add("- Unity Editor detection: %s." %
        (", ".join(d["unity_executables_found"]) if d["unity_executables_found"] else "No Unity Editor found"))
    add("- Results: **%d PASS, %d FAIL, %d UNVERIFIED**." %
        (counts["PASS"], counts["FAIL"], counts["UNVERIFIED"]))
    add("")
    add("The rig is still a draft placeholder. Its low-poly proxy body and this check do not constitute Jesse's approval of final art.")
    add("")
    add("## Checks")
    add("")
    add("| Status | Check | Evidence |")
    add("|---|---|---|")
    for c in d["checks"]:
        add("| %s | %s | %s |" % (c["status"], esc(c["title"]), esc(c["detail"])))
    add("")
    add("## Fixes for Epsilon")
    add("")
    fixes = make_fixes(d)
    if not any(c["status"] == "FAIL" for c in d["checks"]):
        add("No rig or export change is required. Keep the current bone names, including the @_L@ and @_R@ suffixes, "
            "the hierarchy, and the export settings.".replace("@", chr(96)))
        add("")
    for i, f in enumerate(fixes, 1):
        add("%d. %s" % (i, f))
    if not fixes:
        add("No changes required by the offline checks.")
    add("")
    add("## FBX global settings")
    add("")
    add("| Setting | Value | Meaning |")
    add("|---|---:|---|")
    gs = d["global_settings"]
    for k, v in gs.items():
        if k == "AmbientColor":
            continue
        meaning = ""
        if k in ("UpAxis", "FrontAxis", "CoordAxis"):
            idx = int(v)
            sign = gs.get(k + "Sign", 1)
            meaning = ("+" if sign == 1 else "-") + "XYZ"[idx]
        elif k == "UnitScaleFactor":
            meaning = "Relative to centimeters; %.4g m per file unit" % d["meters_per_fbx_unit"]
        add("| %s | %s | %s |" % (k, esc(v), meaning))
    add("")
    add("UnitScaleFactor 100 is correct for this export convention. Blender stores one FBX unit as 100 centimeters, "
        "while the raw coordinates remain in meters and object scales stay at 1. "
        "Unity's Convert Units reads the file units. It corresponds to `ModelImporter.useFileScale`; "
        "the resulting multiplier is exposed by `ModelImporter.fileScale`.")
    add("")
    add("## Non-bone objects")
    add("")
    add("| Object | Type | Parent | Local translation (FBX) | Local rotation (degrees) | Local scale | World position (predicted Unity, m) |")
    add("|---|---|---|---|---|---|---|")
    for n in d["nodes"]:
        if n["type"] != "LimbNode":
            add("| %s | %s | %s | %s | %s | %s | %s |" % (
                n["name"], n["type"], n["parent"] or "—", fmtvec(n["local_translation_fbx"]),
                fmtvec(n["local_rotation_euler_fbx_deg"], 3), fmtvec(n["local_scale_fbx"]),
                fmtvec(n["rest_position_unity_m"])))
    add("")
    add("## Measurements")
    add("")
    for k, v in d["height"].items():
        add("- %s: %.4f m" % (k, v))
    for m in d["meshes"]:
        add("- Mesh `%s`: %d vertices; predicted Unity bounds %s to %s m." %
            (m["name"], m["vertices"], fmtvec(m["min_unity_m"]), fmtvec(m["max_unity_m"])))
    add("")
    add("### T-pose")
    add("")
    add("| Segment | Deviation from outward horizontal | Elevation | Forward angle | Length | Tolerance |")
    add("|---|---:|---:|---:|---:|---:|")
    for k, v in d["arms"].items():
        if "elevation_deg" in v:
            add("| %s | %.3f° | %.3f° | %.3f° | %.4f m | %.1f° |" % (
                k, v["angle_from_outward_horizontal_deg"], v["elevation_deg"],
                v["forward_angle_deg"], v["length_m"], v["tolerance_deg"]))
    add("")
    for k, v in d["arms"].items():
        if "dorsal_unity" in v:
            add("- %s: %s, %.3f° from +Y." % (k, fmtvec(v["dorsal_unity"], 3), v["angle_from_up_deg"]))
    if d["joint_bend_angles_deg"]:
        add("- Joint bends: " + "; ".join("%s %.3f°" % kv for kv in d["joint_bend_angles_deg"].items()) + ".")
    add("- Arm tolerances follow the shoulder, upper-arm, forearm and hand values in Unity 6000.2.10f1 "
        "[AvatarSetupTool.cs](%sAvatarSetupTool.cs) (5° for upper and lower arms; 20° for shoulders)." % US)
    add("")
    add("### Facing and coordinate conversion")
    add("")
    for k, v in d["facing"].items():
        add("- %s: %s" % (k, fmtvec(v) if isinstance(v, list) else ("%.4f" % v)))
    add("")
    add("For the team's -Z Forward / Y Up export, the standard coordinate conversion is:")
    add("")
    add("```text")
    add("Blender (x, y, z) -> FBX (x, z, -y) -> Unity (-x, z, -y)")
    add("Blender forward -Y -> FBX +Z -> Unity +Z")
    add("Blender up +Z      -> FBX +Y -> Unity +Y")
    add("Blender left +X    -> FBX +X -> Unity -X")
    add("```")
    add("")
    add("The X sign change converts right-handed coordinates into Unity's left-handed system. "
        "Unity's [mapper source](%sAvatarAutoMapper.cs) independently defines the character's right as `Vector3.right` "
        "and its left as negative X, and [AvatarSetupTool.cs](%sAvatarSetupTool.cs) computes forward from the "
        "cross product of right and up. The FBX FrontAxis field describes the file's coordinate system; "
        "the toe and body measurements establish where the character itself points." % (US, US))
    add("")
    add("## Notes")
    add("")
    if d["mapping"].get("LeftEye") is None and d["mapping"].get("RightEye") is None:
        add("- **Eyes:** LeftEye and RightEye are absent. Both are optional, so there is no need to add them.")
    else:
        add("- **Eyes:** Eye bones are optional in Unity Humanoid avatars.")
    h = d["height"]
    if "mesh_min_y" in h:
        bottom = h["mesh_min_y"]
        if bottom < -.00001:
            add("- **Soles:** The proxy mesh extends %.1f mm below the floor (Y = %.4f m). Its top is %.4f m high. "
                "The offset is within the checker's 20 mm floor tolerance. When creating the final mesh, align the soles with Y = 0 "
                "and verify foot placement in Unity." % (-bottom * 1000, bottom, h["mesh_max_y"]))
        else:
            add("- **Soles:** The mesh bottom is at Y = %.4f m." % bottom)
    add("- **Root:** Root must remain unweighted in this rig and in every future character mesh. "
        "Unity's auto-mapper can promote a weighted ancestor of Hips into the Hips slot.")
    add("")
    add("## Orientation verification")
    add("")
    dd = d.get("direct_blender_orientation")
    if dd:
        add("The source bone directions and the reimported FBX were compared directly in Blender space, "
            "using each bone's tail minus its head. This comparison does not use the Unity conversion.")
        add("")
        add("- Bones compared: %d." % dd["bone_count"])
        add("- Maximum head-to-tail direction difference: %.4f°." % dd["max_head_to_tail_difference_deg"])
        add("- Maximum difference across %d connected parent-child joint directions: %.4f°."
            % (dd["connected_joint_count"], dd["max_connected_joint_difference_deg"]))
        for k, name in enumerate("XYZ"):
            add("- Local %s: direct Blender difference at most %.4f°; comparing against the conjugated Unity transform basis "
                "gives at most %.4f°, with %d bone(s) reversed."
                % (name, dd["max_blender_axis_difference_deg"][k],
                   dd["conjugated_basis_max_difference_deg"][k],
                   dd["conjugated_basis_reversed_bone_counts"][k]))
        add("")
        add("Unity-style coordinate conversion preserves the determinant by conjugating the transform: "
            "the conversion followed by its inverse applied on the local side. With the standard X reflection, this also reverses the transform's local X basis. "
            "The earlier checker compared that basis with Blender's authored axes and incorrectly reported 180° differences. "
            "The authored axes themselves are converted to Unity by changing only their world-space direction, which is what the corrected checker uses. "
            "@rig_dump.json@ stores those authored directions in @world_axes_unity@ and the conjugated Unity basis in "
            "@unity_transform_basis_axes@.".replace("@", chr(96)))
    else:
        add("Direct Blender orientation comparison: UNVERIFIED, because the source and reimported Blender data were not both available.")
    add("")
    add("## Bone hierarchy")
    add("")
    add("Depth-first order. Full local transforms, rotations, scales and weights are in `rig_dump.json`.")
    add("")
    add("| # | Bone (indented) | Parent | Humanoid slot | Rest position, predicted Unity (m) | Rest position, Blender (m) | Source length (m) | Weighted vertices |")
    add("|---:|---|---|---|---|---|---:|---:|")
    sb = {}
    if d.get("source_blend") and d["source_blend"]["armatures"]:
        sb = d["source_blend"]["armatures"][0]["bones"]
    idx = 0
    for n in d["nodes"]:
        if n["type"] != "LimbNode":
            continue
        idx += 1
        p = n["rest_position_unity_m"]
        b = [-p[0], -p[2], p[1]]
        indent = "&nbsp;&nbsp;" * max(0, n["depth"] - 1)
        length = "%.4f" % sb[n["name"]]["length"] if n["name"] in sb else "—"
        add("| %d | %s`%s` | %s | %s | %s | %s | %s | %d |" % (
            idx, indent, n["name"], n["parent"] or "—", n["humanoid_slot"] or "helper",
            fmtvec(p), fmtvec(b), length, n["weighted_vertices"]))
    add("")
    add("## Humanoid mapping")
    add("")
    add("Unity requires at least 15 bones and describes the natural hip–spine–chest–shoulder–arm and hip–leg–foot chains "
        "in [Creating models for animation](%sManual/UsingHumanoidChars.html). "
        "The full list of slots is in [HumanBodyBones](%sScriptReference/HumanBodyBones.html). "
        "The optional flags used here come from the [6000.2.10f1 mapper](%sAvatarAutoMapper.cs)." % (U, U, US))
    add("")
    add("Required: Hips, Spine, Head, and both sides of UpperLeg, LowerLeg, Foot, UpperArm, LowerArm and Hand. "
        "Optional: Chest, UpperChest, Neck, Jaw, both eyes, shoulders, toes, and three joints for each of the ten fingers.")
    add("")
    add("| Unity slot | Requirement | Expected FBX bone by name | Offline Unity mapper result |")
    add("|---|---|---|---|")
    mr = d.get("offline_unity_mapper")
    for s, n in d["mapping"].items():
        actual = "—"
        if mr and "mapping" in mr:
            actual = mr["mapping"].get(s, "unmapped")
        add("| %s | %s | %s | %s |" % (s, "required" if s in REQUIRED else "optional", n or "absent", actual))
    add("")
    add("### Name matching and left/right detection")
    add("")
    add("Unity's [avatar import manual](%sManual/ConfiguringtheAvatar.html) says Unity tries to match the bone structure "
        "by analyzing connections and recommends descriptive names such as “LeftArm” and “RightForearm”. "
        "[Creating models for animation](%sManual/UsingHumanoidChars.html) explicitly gives **“arm_L” for the left arm "
        "and “arm_R” for the right arm** as a consistent naming convention." % (U, U))
    add("")
    add("Unity's public [AvatarAutoMapper.cs at 6000.2.10f1](%sAvatarAutoMapper.cs) matches the words `left` and `right`, "
        "and also matches a single `l` or `r` delimited by the start/end of the name or by space, `.`, `:`, `_` or `-`. "
        "Matching sides add 15 points; conflicting sides subtract 1000. It combines these scores with substring keywords, "
        "hierarchy, direction and relative bone lengths. Examples from that file: `shoulder`, `up`, `lo`/ `fore`/ `elbow`, "
        "`hand`/ `wrist`, `foot`/ `ankle`, and finger keywords such as `thu`, `ind`, `mid`, `rin`, `lit`." % US)
    add("")
    add("Therefore `_L`/`_R` names are likely to auto-map, and renaming to `LeftUpperArm` style is not necessary on this evidence. "
        "This is still not a live Unity result.")
    if mr and "mapping" in mr:
        add("")
        add("The optional offline run compiled the unmodified mapper from Unity's 6000.2.10f1 reference source against "
            "small standalone replacements for Unity math and Transform types. It used an estimated list of active skin bones "
            "and a synthetic prefab root. Unity's importer could produce a slightly different hierarchy. "
            "Unity reference source is not redistributed with this tool.")
        add("")
        add("Diagnostic rerun treating `Root` as an active skin bone: the mapper assigned the Hips slot to **%s**. "
            "After body mapping, Unity walks upward from Hips and promotes consecutive ancestors that are active bones. "
            "Keep Root free of skin weights and avoid adding extra branches directly under Root." %
            mr.get("diagnostic_if_root_is_valid_skin_bone"))
    add("")
    add("## Rolls and helpers")
    add("")
    add("Unity Humanoid retargeting uses the mapped joint hierarchy and the T-pose, so a mirrored bone frame is not automatically "
        "an error. The right-leg chain has mirrored local axes. Animators writing explicit local-axis keyframes should test both legs.")
    add("")
    add("| Left | Right | Left local +Z (predicted Unity) | Right local +Z (predicted Unity) | Mirror error | Mirror correction axis |")
    add("|---|---|---|---|---:|---|")
    for m in d["mirrored_frames"]:
        l = m["left"]
        if l.startswith(("UpperLeg", "LowerLeg", "Foot", "Toes", "Shoulder", "UpperArm", "LowerArm", "Hand", "Hip")):
            add("| %s | %s | %s | %s | %.3f° | %s |" % (
                l, m["right"], fmtvec(m["left_z_unity"], 3), fmtvec(m["right_z_unity"], 3),
                m["mirrored_frame_error_deg"], m["flipped_local_axis"]))
    add("")
    add("Largest relative roll changes between parent and child bones. This measure is less meaningful when the parent and child point in very different directions, such as Hips-to-leg:")
    add("")
    add("| Parent → bone | Direction change | Relative twist |")
    add("|---|---:|---:|")
    for t in sorted(d["twists"], key=lambda t: abs(t["relative_twist_deg"]), reverse=True)[:8]:
        add("| %s → %s | %.2f° | %.2f° |" % (t["parent"], t["bone"], t["direction_change_deg"], t["relative_twist_deg"]))
    add("")

    add("## Export and import settings")
    add("")
    add("No offline settings can absolutely guarantee Unity's result; verify with the first Editor import. "
        "The following combination matches the files and the documentation.")
    add("")
    add("**Blender 4.2**")
    add("")
    add("- Scene Units: Metric, Unit Scale **1.0**. Character upright along +Z, facing **-Y**, with its left on +X. "
        "Apply object rotation and scale so both armature and mesh have rotation 0 and scale 1; keep the armature at the origin.")
    add("- File > Export > FBX (.fbx): Selected Objects; Object Types **Armature** and **Mesh**.")
    add("- Transform: Scale **1.0**, Apply Scalings **FBX All**, Forward **-Z Forward**, Up **Y Up**, "
        "Apply Unit **on**, Use Space Transform **on**, Apply Transform **off**.")
    add("- Armature: Primary Bone Axis **Y**, Secondary Bone Axis **X**, Armature FBXNode Type **Null**, "
        "Only Deform Bones **off** (otherwise the non-deforming weapon sockets can be omitted), Add Leaf Bones **off**.")
    add("- Base rig: Bake Animation **off**. Animation files: enable Bake Animation and export the intended in-place actions "
        "with the same transform and armature settings.")
    add("")
    add("Blender's [FBX manual](https://docs.blender.org/manual/en/4.2/addons/import_export/scene_fbx.html) says "
        "Y-up applications commonly need **-Z Forward, Y Up**. The manual leaves several exporter entries as TODO; "
        "the installed Blender 4.2 exporter definitions fill in those details. `FBX_SCALE_ALL` applies custom and unit scaling "
        "to the FBX scale. Blender describes Apply Transform (`bake_space_transform`) as experimental and "
        "“known to be broken with armatures/animations”, so leave it off for this rig. "
        "Those definitions are in Blender's `io_scene_fbx/__init__.py` and `export_fbx_bin.py`.")
    add("")
    add("**Unity 6000.2**")
    add("")
    add("- Import the `.fbx`, not the `.blend`. Model tab: **Scale Factor 1**, **Convert Units on**, "
        "**Bake Axis Conversion off**, **Preserve Hierarchy on**. Leave the instantiated model's transform at rotation 0 and scale 1; "
        "do not zero out child-bone rotations.")
    add("- Preserve Hierarchy keeps the same transform paths between the base character and separate animation exports. "
        "Use identical settings for every animation FBX.")
    add("- Rig tab: **Animation Type Humanoid**, **Avatar Definition Create From This Model**, Apply, then **Configure**. "
        "Check Body, Head, Left Hand and Right Hand. Leave Root and all helper bones unmapped.")
    add("- Turn **Strip Bones off** and **Optimize Game Object off** while proving the rig, so weapon sockets remain available. "
        "If optimization is enabled later, expose the five prop sockets and any cloth bones the game needs.")
    add("- Save the verified mapping with Mapping > Save as a Human Template, or reuse it through **Copy From Other Avatar** "
        "for animation-only files using the same skeleton.")
    add("")
    add("Unity's [Model tab](%sManual/FBXImporter-Model.html) documents Scale Factor, Convert Units, Preserve Hierarchy "
        "and Bake Axis Conversion. Bake Axis Conversion determines whether conversion is stored in asset data or compensated "
        "on the root Transform; it is not a separate control for turning the character around. "
        "[Unity Support](https://support.unity.com/hc/en-us/articles/10706367652756-Why-does-the-imported-FBX-model-look-different-from-other-applications) "
        "advises leaving Bake Axis Conversion off for models already exported Y-up, because enabling it can add a -90° rotation. "
        "This FBX uses the Y-up export convention. Its armature and mesh child nodes store their own conversion rotations, "
        "which should be preserved." % U)
    add("")
    add("## Root-motion policy")
    add("")
    add("**Unity 6000.2 documents the Rig tab's “Root node” setting only for Generic rigs.** "
        "The Humanoid section of the [Rig tab](%sManual/FBXImporter-Rig.html) has no Root node field. "
        "Keep this asset as Humanoid and map **Hips** to `Hips`. Leave `Root` as an unmapped parent transform." % U)
    add("")
    add("- In Animation tab > **Motion > Root Motion Node**, choose **None (designated node)**, not `Root`. "
        "Unity's [Motion documentation](%sManual/AnimationRootMotionNodeOnImportedClips.html) says selecting another node "
        "overrides and hides the per-clip Root Transform settings." % U)
    add("- In Blender, leave `Root` at its rest transform in every clip. Author locomotion in place; retain natural hip bob "
        "and upper-body motion, but remove net horizontal travel and net turning from locomotion cycles.")
    add("- For each clip, enable **Bake Into Pose** for Root Transform Rotation, Root Transform Position (Y), and "
        "Root Transform Position (XZ). Start with **Based Upon: Original** for keyframed clips, then adjust Y to Feet "
        "if needed to prevent floating or sinking. Offsets should start at 0. Enable Loop Time and Loop Pose for locomotion loops.")
    add("- Put the Animator on the imported character beneath the movement-controller object. Disable **Animator > Apply Root Motion**. "
        "The controller alone moves and turns the player parent. Do not also apply `Animator.deltaPosition` in `OnAnimatorMove`; "
        "Unity notes that Apply Root Motion has no effect when a script implements `OnAnimatorMove`.")
    add("- If combat later includes a lunge, the controller should drive that displacement too.")
    add("")
    add("Unity's [How Root Motion works](%sManual/RootMotion.html) explains that Humanoid root motion is derived from the "
        "body's center of mass, not necessarily from a bone named Root. Keeping `Root` stationary therefore does not by itself "
        "eliminate all extracted motion; the clip settings and disabled Apply Root Motion are also needed. "
        "See also [Animator.applyRootMotion](%sScriptReference/Animator-applyRootMotion.html)." % (U, U))
    add("")
    add("## Still needs a real Unity 6000.2 Editor")
    add("")
    add("1. Confirm the Avatar is valid and Humanoid (`avatar.isValid` and `avatar.isHuman`), and inspect every intended assignment, "
        "especially Hips versus Root, Chest versus UpperChest, and fingers.")
    add("2. Compare the imported character with a 1 m cube; confirm height near 1.85 m, feet near the floor, and no 100× or 0.01× scales.")
    add("3. Confirm the character faces +Z with the model root unrotated, and inspect imported root and child transforms.")
    add("4. Confirm Unity accepts the T-pose and inspect muscle previews for twisted elbows, wrists, fingers and both knees.")
    add("5. Import and play actual in-place locomotion and sword, axe and bow clips; check drift, looping, foot sliding, "
        "and that only the controller moves the player.")
    add("6. Attach test weapons to `Hand_Prop_L` and `Hand_Prop_R` and verify helper transforms survive import and remain available at runtime.")
    add("")
    add("Re-exporting a final high-resolution mesh will also require rerunning the skin-weight check; the current mesh is only a proxy.")
    add("")
    add("## Rerun")
    add("")
    add("```sh")
    add("python3 /workspace/dark-paladin/engy-unity/tools/rig-check/rig_check.py /workspace/dark-paladin/art/rig/Humanoid_Rig_draft_v002.fbx")
    add("```")
    add("")
    add("The script looks for a `.blend` with the same basename. Use `--blend PATH` or `--no-blend` to change that, "
        "`--latest` to select the newest numbered draft, and `--output DIR` to keep separate reports. "
        "Use `--no-blender` for parsing without Blender. Exit status is 1 if any check fails and 2 on an input or parsing error.")
    add("")
    add("For the optional offline mapper run, download `AvatarAutoMapper.cs` from the Unity reference link above into a temporary "
        "directory and pass `--unity-mapper /path/to/AvatarAutoMapper.cs`. Mono and `mcs` are required.")
    Path(path).write_text("\n".join(L) + "\n")


def make_fixes(d):
    fixes = []
    specific = {
        "root_weights": "Remove all skin weights from `Root` and disable its Deform flag in Blender. Keep `Root` as a static parent of `Hips`.",
        "units": "Use metric Blender units with Unit Scale 1, apply object transforms, and export with Scale 1, Apply Unit on and FBX All.",
        "height": "Restore the character to the target height and place its feet at the floor.",
        "facing": "Orient the character toward Blender -Y and export with -Z Forward, Y Up.",
        "axes": "Export with -Z Forward and Y Up.",
        "tpose": "Straighten the arms into a horizontal T-pose.",
        "rolls": "Correct the listed bone orientations and re-export; check the mirrored right-leg rolls.",
        "lengths": "Remove or resize the listed zero-length bones or coincident joints.",
        "transforms": "Apply object transforms and remove negative or non-uniform scales.",
        "hierarchy": "Correct the listed parent relationships without changing the shared bone names unnecessarily.",
        "required": "Add or rename the missing required bones listed in the report.",
        "helpers": "Move helper bones onto separate branches so they do not sit between mapped Humanoid bones.",
    }
    handled = set()
    for c in d["checks"]:
        if c["status"] == "FAIL" and c["id"] != "readonly":
            if c["id"] in specific:
                fixes.append(specific[c["id"]] + " See check: " + c["title"] + ".")
            else:
                fixes.append("Resolve **" + c["title"] + "**: " + c["detail"])
            handled.add(c["id"])
    spec = Path(d["fbx"]).parent / "RIG_SPEC.md"
    if spec.is_file():
        s = spec.read_text(errors="replace")
        if "right leg chain" in s and "legs local +Z points forward" in s:
            fixes.append("Documentation only: correct the roll description in @RIG_SPEC.md@. "
                         "The left legs' local +Z points forward; the right legs are rolled 180° to mirror them. "
                         "The existing bone rolls do not need to change.".replace("@", chr(96)))
    return fixes


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("fbx", nargs="?", default=str(DEFAULT_FBX), help="Binary FBX file (default: draft v001)")
    ap.add_argument("--latest", action="store_true", help="Use the newest Humanoid_Rig_draft_vNNN.fbx in the default art directory")
    ap.add_argument("--blend", help="Source .blend; defaults to the same basename beside the FBX")
    ap.add_argument("--no-blend", action="store_true", help="Do not read a source .blend")
    ap.add_argument("--output", default=str(HERE), help="Output directory")
    ap.add_argument("--blender", help="Path to Blender executable")
    ap.add_argument("--no-blender", action="store_true", help="Skip Blender cross-check")
    ap.add_argument("--unity-mapper", help="Optional path to downloaded Unity 6000.2.10f1 AvatarAutoMapper.cs")
    ap.add_argument("--height", type=float, default=1.85, help="Expected height in meters")
    ap.add_argument("--height-tolerance", type=float, default=.01, help="Height tolerance in meters")
    args = ap.parse_args()
    try:
        if args.latest:
            candidates = []
            for p in DEFAULT_FBX.parent.glob("Humanoid_Rig_draft_v*.fbx"):
                m = re.fullmatch(r"Humanoid_Rig_draft_v(\d+)\.fbx", p.name)
                if m:
                    candidates.append((int(m.group(1)), p))
            if not candidates:
                raise ValueError("No numbered draft FBX found")
            args.fbx = str(max(candidates)[1])
        d = analyze(args)
        out = Path(args.output).resolve()
        out.mkdir(parents=True, exist_ok=True)
        (out / "rig_dump.json").write_text(json.dumps(d, indent=2, ensure_ascii=False) + "\n")
        write_report(d, out / "REPORT.md")
    except Exception as e:
        print("rig_check: error: %s" % e, file=sys.stderr)
        return 2
    for c in d["checks"]:
        print("%-10s %-18s %s" % (c["status"], c["id"], c["detail"]))
    print("Report:", out / "REPORT.md")
    return 1 if any(c["status"] == "FAIL" for c in d["checks"]) else 0


if __name__ == "__main__":
    raise SystemExit(main())
