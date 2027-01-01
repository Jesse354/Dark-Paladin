"""
build_paladin_high.py
Builds the high-resolution procedural source model of Dark Paladin (Concept A v003)
for high-to-low normal/AO/material baking.
Saves: /workspace/dark-paladin/art/paladin/paladin_high_v001.blend

Run: blender -b --factory-startup --python build_paladin_high.py
"""

import os
import sys
import json
import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)

import paladin_parts as pp


def add_highres_displacement(obj, strength=0.0015, scale=0.04, tex_name="HighNoise"):
    tex = bpy.data.textures.get(tex_name)
    if tex is None:
        tex = bpy.data.textures.new(tex_name, type='CLOUDS')
        tex.noise_scale = scale
        tex.noise_depth = 3
    mod = obj.modifiers.new("HighDisp", 'DISPLACE')
    mod.texture = tex
    mod.texture_coords = 'OBJECT'
    mod.strength = strength
    mod.mid_level = 0.5


def main():
    pp.clear_scene()
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    scene.unit_settings.scale_length = 1.0

    col = bpy.data.collections.new("Paladin_High")
    scene.collection.children.link(col)

    parts = pp.build_all_parts(col, high_res=True)

    # Apply extra high-res subdivision & subtle procedural micro-relief
    stats = {}
    total_tris = 0
    for obj in parts:
        tag = obj.get("part_tag", "")
        slot = obj.get("mat_slot", "Armor")

        if tag in ("surcoat", "cloak"):
            sub = obj.modifiers.new("HighSub", 'SUBSURF')
            sub.levels = 1
            sub.render_levels = 1
            add_highres_displacement(obj, strength=0.0022, scale=0.07, tex_name="ClothFoldNoise")
            pp.apply_all_modifiers(obj)
        elif tag in ("helm", "gorget", "pauldron_L", "pauldron_R", "greave_L", "greave_R",
                     "vambrace_L", "vambrace_R", "couter_L", "couter_R", "poleyn_L", "poleyn_R"):
            sub = obj.modifiers.new("HighSub", 'SUBSURF')
            sub.levels = 1
            sub.render_levels = 1
            # Subtle hammered steel micro-variation
            add_highres_displacement(obj, strength=0.0005, scale=0.03, tex_name="SteelHammerNoise")
            pp.apply_all_modifiers(obj)
        elif "chainmail" in tag or "upperleg" in tag:
            sub = obj.modifiers.new("HighSub", 'SUBSURF')
            sub.levels = 1
            sub.render_levels = 1
            add_highres_displacement(obj, strength=0.0018, scale=0.012, tex_name="ChainmailNoise")
            pp.apply_all_modifiers(obj)

        # Keep sabatons strictly at z >= 0.0
        if "sabaton" in tag:
            for v in obj.data.vertices:
                if v.co.z < 0.0:
                    v.co.z = 0.0
            obj.data.update()

        obj.data.calc_loop_triangles()
        tris = len(obj.data.loop_triangles)
        stats[obj.name] = {"tris": tris, "mat_slot": slot, "part_tag": tag}
        total_tris += tris

    out_blend = os.path.join(HERE, "paladin_high_v001.blend")
    bpy.ops.wm.save_as_mainfile(filepath=out_blend)

    print(f"=== HIGH-RES BUILD COMPLETE: {out_blend} ===")
    print(f"Parts: {len(parts)}, Total triangles: {total_tris:,}")
    by_slot = {}
    for k, v in stats.items():
        by_slot[v["mat_slot"]] = by_slot.get(v["mat_slot"], 0) + v["tris"]
    for s, t in sorted(by_slot.items()):
        print(f"  Slot {s}: {t:,} tris")

    with open(os.path.join(HERE, "high_stats.json"), "w") as f:
        json.dump({"total_tris": total_tris, "by_slot": by_slot, "parts": stats}, f, indent=2)


if __name__ == "__main__":
    main()
