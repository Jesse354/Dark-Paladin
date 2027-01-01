"""
build_paladin_game.py
Builds the game-ready Dark Paladin mesh (target ~40-60k triangles),
with clean non-overlapping UVs per material set (Armor, Cloth, Leather)
and dedicated distortion-free planar UV layouts for the Surcoat & Cloak
so the Jerusalem crosses and gold filigree hems bake razor-sharp.

Saves: /workspace/dark-paladin/art/paladin/paladin_game_v001.blend
       /workspace/dark-paladin/art/paladin/game_stats.json

Run: blender -b --factory-startup --python build_paladin_game.py
"""

import os
import sys
import math
import json
import bpy
import bmesh
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)

import paladin_parts as pp


def ensure_uv_layer(obj, name="UVMap"):
    if not obj.data.uv_layers:
        obj.data.uv_layers.new(name=name)
    obj.data.uv_layers.active = obj.data.uv_layers[0]


def assign_surcoat_uvs(obj):
    """Clean cylindrical/planar UV unwrap for Surcoat into left half of Cloth UV sheet (u in [0.02, 0.48]).
    - Front chest & skirt map undistorted so the centered front Jerusalem cross and hem trim are razor-sharp.
    """
    ensure_uv_layer(obj)
    mesh = obj.data
    uv_layer = mesh.uv_layers.active.data

    # z spans 0.18..1.50 -> v in [0.03, 0.97]
    # angle around Y/X: front (-Y) centered at u = 0.25!
    # Back (+Y) wraps toward u = 0.03 and u = 0.47
    for poly in mesh.polygons:
        # Determine if polygon faces primarily front or back using polygon center
        c = poly.center
        for li in poly.loop_indices:
            v = mesh.vertices[mesh.loops[li].vertex_index].co
            # angle where 0 = front (-Y), +pi = back (+Y) via +X, -pi = back (+Y) via -X
            ang = math.atan2(v.x, -v.y)  # [-pi, +pi], 0 at front center
            # Handle wrap seam cleanly at back center (|ang| near pi)
            if abs(ang) > 2.6 and (c.x * v.x < 0):
                ang = math.pi if c.x >= 0 else -math.pi
            u = 0.25 + (ang / math.pi) * 0.225  # [0.025, 0.475]
            vv = 0.03 + max(0.0, min(1.0, (v.z - 0.18) / 1.32)) * 0.94
            uv_layer[li].uv = (u, vv)


def assign_cloak_uvs(obj):
    """Clean planar UV unwrap for Cloak into right half of Cloth UV sheet (u in [0.52, 0.98]).
    - Back of cloak maps flat & undistorted so the LARGE back Jerusalem cross and hem trim are razor-sharp.
    """
    ensure_uv_layer(obj)
    mesh = obj.data
    uv_layer = mesh.uv_layers.active.data

    # x spans [-0.43, +0.43] -> u in [0.53, 0.97]
    # z spans [0.13, 1.49] -> v in [0.03, 0.97]
    for poly in mesh.polygons:
        # Slight offset for inner lining faces (pointing -Y) vs outer back faces (+Y)
        is_inner = poly.normal.y < -0.2
        for li in poly.loop_indices:
            v = mesh.vertices[mesh.loops[li].vertex_index].co
            u_norm = max(0.0, min(1.0, (v.x + 0.43) / 0.86))
            v_norm = max(0.0, min(1.0, (v.z - 0.13) / 1.36))
            if is_inner:
                # Inner lining shares same clean UVs (or very slightly shifted) — actually keep same
                # UV region so cloth color matches, we'll mask cross only on outer normal or separate?
                # Better: put inner cloak lining on a narrow strip? No, let's check space:
                # Outer cloak in u=[0.54, 0.96], v=[0.04, 0.96]. Inner lining can use u=[0.505, 0.535], v=[0.04, 0.96]
                # so the back Jerusalem cross NEVER bleeds onto the inside of the cloak!
                u = 0.505 + u_norm * 0.025
                vv = 0.04 + v_norm * 0.92
            else:
                u = 0.545 + u_norm * 0.425
                vv = 0.04 + v_norm * 0.92
            uv_layer[li].uv = (u, vv)


def smart_uv_unwrap_group(objs, island_margin=0.015):
    """Unwrap a group of objects together into a single packed 0..1 UV atlas."""
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        ensure_uv_layer(o)
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(
        angle_limit=math.radians(62),
        island_margin=island_margin,
        area_weight=0.0,
        correct_aspect=True,
        scale_to_bounds=False,
    )
    bpy.ops.uv.pack_islands(margin=0.008, rotate=True)
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.select_all(action='DESELECT')


def main():
    pp.clear_scene()
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    scene.unit_settings.scale_length = 1.0

    col = bpy.data.collections.new("Paladin_Game")
    scene.collection.children.link(col)

    parts = pp.build_all_parts(col, high_res=False)

    # Create the 3 material slots
    mats = {}
    for slot_name in ("Armor", "Cloth", "Leather"):
        m = bpy.data.materials.new(name=f"Paladin_{slot_name}")
        m.use_nodes = True
        mats[slot_name] = m

    # Mild game-mesh refinement on hero silhouette pieces (helm, pauldrons, surcoat, cloak)
    # to hit the sweet spot of ~40-55k triangles total with smooth curves!
    groups = {"Armor": [], "Cloth": [], "Leather": []}
    stats = {}
    total_tris = 0

    for obj in parts:
        tag = obj.get("part_tag", "")
        slot = obj.get("mat_slot", "Armor")

        if tag in ("helm", "pauldron_L", "pauldron_R"):
            sub = obj.modifiers.new("GameSmooth", 'SUBSURF')
            sub.levels = 1
            sub.render_levels = 1
            pp.apply_all_modifiers(obj)

        # Guarantee sabaton soles sit strictly at z = 0.000
        if "sabaton" in tag:
            min_z = min(v.co.z for v in obj.data.vertices)
            for v in obj.data.vertices:
                v.co.z = max(0.0, v.co.z - min_z)
            obj.data.update()

        obj.data.materials.clear()
        obj.data.materials.append(mats[slot])
        groups[slot].append(obj)

        obj.data.calc_loop_triangles()
        tris = len(obj.data.loop_triangles)
        stats[obj.name] = {"tris": tris, "mat_slot": slot, "part_tag": tag}
        total_tris += tris

    # UV unwrap each material group cleanly
    # 1. Cloth: explicit clean planar/cylindrical UVs for Surcoat and Cloak
    for obj in groups["Cloth"]:
        if obj.get("part_tag") == "surcoat":
            assign_surcoat_uvs(obj)
        elif obj.get("part_tag") == "cloak":
            assign_cloak_uvs(obj)

    # 2. Armor: pack all armor objects into 1 shared UV atlas
    smart_uv_unwrap_group(groups["Armor"], island_margin=0.012)

    # 3. Leather: pack belt/buckle/strap into 1 shared UV atlas
    smart_uv_unwrap_group(groups["Leather"], island_margin=0.02)

    # Check global bounding box
    all_zs = []
    all_xs = []
    all_ys = []
    for obj in parts:
        for v in obj.data.vertices:
            w = obj.matrix_world @ v.co
            all_xs.append(w.x)
            all_ys.append(w.y)
            all_zs.append(w.z)

    bbox = {
        "min": [round(min(all_xs), 4), round(min(all_ys), 4), round(min(all_zs), 4)],
        "max": [round(max(all_xs), 4), round(max(all_ys), 4), round(max(all_zs), 4)],
    }

    out_blend = os.path.join(HERE, "paladin_game_v001.blend")
    bpy.ops.wm.save_as_mainfile(filepath=out_blend)

    by_slot = {}
    for k, v in stats.items():
        by_slot[v["mat_slot"]] = by_slot.get(v["mat_slot"], 0) + v["tris"]

    print(f"=== GAME MESH BUILD COMPLETE: {out_blend} ===")
    print(f"Parts: {len(parts)}, Total triangles: {total_tris:,}")
    for s, t in sorted(by_slot.items()):
        print(f"  Slot {s}: {t:,} tris")
    print(f"Bounding box: min={bbox['min']}, max={bbox['max']}")

    with open(os.path.join(HERE, "game_stats.json"), "w") as f:
        json.dump({"total_tris": total_tris, "by_slot": by_slot, "bbox": bbox, "parts": stats}, f, indent=2)


if __name__ == "__main__":
    main()
