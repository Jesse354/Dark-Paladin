"""
skin_and_export_paladin.py
1. Appends Humanoid_Rig (66 bones, unchanged) from ../rig/Humanoid_Rig_draft_v001.blend.
2. Assigns clean, rigid-plate + smooth-cloth skin weights to the game mesh:
   - Root bone is strictly UNWEIGHTED (0 influence, no vertex group).
   - Prop socket bones are unweighted.
   - Plate armor pieces are rigid to their bone; cloth uses Cloak_01-03 & Tabard_F/B_01-02 chains.
   - Max 4 bone influences per vertex, normalized.
3. Joins game parts into a single SkinnedMeshRenderer-ready mesh 'Paladin_Mesh' with 3 material slots
   (Paladin_Armor, Paladin_Cloth, Paladin_Leather) wired to textures/Paladin_*_2048 PNGs.
4. Saves paladin_game_v001.blend and exports paladin_game_v001.fbx (Unity settings, no embedded textures).

Run: blender -b --factory-startup --python skin_and_export_paladin.py
"""

import os
import sys
import math
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
RIG_BLEND = os.path.abspath(os.path.join(HERE, "..", "rig", "Humanoid_Rig_draft_v001.blend"))
GAME_BLEND = os.path.join(HERE, "paladin_game_v001.blend")
TEX_DIR = os.path.join(HERE, "textures")
RIGGED_BLEND = os.path.join(HERE, "paladin_game_rigged_v001.blend")
OUT_FBX = os.path.join(HERE, "paladin_game_v001.fbx")


def smoothstep(edge0, edge1, x):
    t = max(0.0, min(1.0, (x - edge0) / (edge1 - edge0 + 1e-8)))
    return t * t * (3.0 - 2.0 * t)


def add_vweight(obj, v_idx, bone_name, weight):
    if weight <= 1e-5:
        return
    assert bone_name != "Root", "CRITICAL: Root bone must remain completely unweighted!"
    vg = obj.vertex_groups.get(bone_name)
    if vg is None:
        vg = obj.vertex_groups.new(name=bone_name)
    vg.add([v_idx], weight, 'ADD')


def set_uniform_weights(obj, bone_weights):
    for bone_name, w in bone_weights:
        assert bone_name != "Root"
        vg = obj.vertex_groups.get(bone_name) or obj.vertex_groups.new(name=bone_name)
        vg.add(list(range(len(obj.data.vertices))), w, 'REPLACE')


def weight_by_anchors(obj, anchors, axis='Z', sigma=0.14):
    """Smooth Gaussian-like blend across (bone_name, coord) anchors along given axis."""
    for v in obj.data.vertices:
        c = v.co.z if axis == 'Z' else (abs(v.co.x) if axis == 'ABS_X' else v.co.y)
        ws = []
        for bname, pos in anchors:
            w = math.exp(-((c - pos) / sigma) ** 2)
            ws.append((bname, w))
        tot = sum(w for _, w in ws)
        if tot < 1e-8:
            # fallback to nearest anchor
            best = min(anchors, key=lambda a: abs(c - a[1]))[0]
            add_vweight(obj, v.index, best, 1.0)
        else:
            for bname, w in ws:
                if w / tot > 0.01:
                    add_vweight(obj, v.index, bname, w / tot)


def skin_part(obj, arm_obj):
    tag = obj.get("part_tag", "")
    obj.vertex_groups.clear()

    # Rigid armor parts
    if tag in ("helm", "visor_glow"):
        set_uniform_weights(obj, [("Head", 1.0)])
        return
    if tag == "gorget":
        set_uniform_weights(obj, [("UpperChest", 0.85), ("Neck", 0.15)])
        return
    if tag.startswith("pauldron_"):
        s = tag[-1]
        set_uniform_weights(obj, [(f"UpperArm_{s}", 0.70), (f"Shoulder_{s}", 0.30)])
        return
    if tag.startswith("rerebrace_"):
        s = tag[-1]
        set_uniform_weights(obj, [(f"UpperArm_{s}", 1.0)])
        return
    if tag.startswith("couter_"):
        s = tag[-1]
        set_uniform_weights(obj, [(f"UpperArm_{s}", 0.50), (f"LowerArm_{s}", 0.50)])
        return
    if tag.startswith("vambrace_"):
        s = tag[-1]
        set_uniform_weights(obj, [(f"LowerArm_{s}", 1.0)])
        return
    if tag.startswith("gauntlet_palm_"):
        s = tag[-1]
        set_uniform_weights(obj, [(f"Hand_{s}", 1.0)])
        return
    if tag.startswith("finger_"):
        # tag = finger_<Name>_<L|R>
        _, fname, s = tag.split("_")
        # Assign each vertex to nearest of the 3 phalanx bones
        bnames = [f"{fname}_01_{s}", f"{fname}_02_{s}", f"{fname}_03_{s}"]
        bsegs = []
        for bn in bnames:
            b = arm_obj.data.bones[bn]
            bsegs.append((bn, b.head_local.copy(), b.tail_local.copy()))
        for v in obj.data.vertices:
            p = v.co
            best_d = 1e9
            best_bn = bnames[0]
            for bn, h, t in bsegs:
                ab = t - h
                proj = max(0.0, min(1.0, (p - h).dot(ab) / (ab.length_squared + 1e-8)))
                d = (p - (h + ab * proj)).length
                if d < best_d:
                    best_d = d
                    best_bn = bn
            add_vweight(obj, v.index, best_bn, 1.0)
        return
    if tag.startswith("poleyn_"):
        s = tag[-1]
        set_uniform_weights(obj, [(f"UpperLeg_{s}", 0.50), (f"LowerLeg_{s}", 0.50)])
        return
    if tag.startswith("greave_"):
        s = tag[-1]
        set_uniform_weights(obj, [(f"LowerLeg_{s}", 1.0)])
        return
    if tag.startswith("sabaton_"):
        s = tag[-1]
        for v in obj.data.vertices:
            # Heel/arch -> Foot, toe cap (y < -0.13) -> Toes
            w_toe = smoothstep(-0.11, -0.16, v.co.y)
            add_vweight(obj, v.index, f"Foot_{s}", 1.0 - w_toe)
            add_vweight(obj, v.index, f"Toes_{s}", w_toe)
        return

    # Deforming chainmail & torso core
    if tag.startswith("arm_chainmail_"):
        s = tag[-1]
        weight_by_anchors(obj, [(f"Shoulder_{s}", 0.16), (f"UpperArm_{s}", 0.34), (f"LowerArm_{s}", 0.52)],
                          axis='ABS_X', sigma=0.11)
        return
    if tag.startswith("upperleg_"):
        s = tag[-1]
        for v in obj.data.vertices:
            w_hip = smoothstep(0.86, 0.98, v.co.z)
            add_vweight(obj, v.index, "Hips", w_hip)
            add_vweight(obj, v.index, f"UpperLeg_{s}", 1.0 - w_hip)
        return
    if tag == "torso_core":
        weight_by_anchors(obj, [("Hips", 0.96), ("Spine", 1.15), ("Chest", 1.30), ("UpperChest", 1.44)],
                          axis='Z', sigma=0.11)
        return

    # Leather belt & strap
    if tag in ("belt", "belt_buckle"):
        set_uniform_weights(obj, [("Hips", 0.80), ("Spine", 0.20)])
        return
    if tag == "belt_strap":
        weight_by_anchors(obj, [("Hips", 1.04), ("Tabard_F_01", 0.84), ("Tabard_F_02", 0.62)],
                          axis='Z', sigma=0.14)
        return

    # Full-length Surcoat
    if tag == "surcoat":
        for v in obj.data.vertices:
            z, y, x = v.co.z, v.co.y, v.co.x
            if z >= 1.04:
                # Upper torso: smooth spine blend
                anchors = [("Hips", 1.02), ("Spine", 1.15), ("Chest", 1.30), ("UpperChest", 1.45)]
                ws = [(bn, math.exp(-((z - pos) / 0.11) ** 2)) for bn, pos in anchors]
                tot = sum(w for _, w in ws)
                for bn, w in ws:
                    if w / tot > 0.01:
                        add_vweight(obj, v.index, bn, w / tot)
            else:
                # Lower skirt: Tabard_F or Tabard_B chain + gentle side leg follow
                is_front = y < 0.0
                if is_front:
                    anchors = [("Hips", 1.04), ("Tabard_F_01", 0.80), ("Tabard_F_02", 0.42)]
                else:
                    anchors = [("Hips", 1.04), ("Tabard_B_01", 0.80), ("Tabard_B_02", 0.42)]
                ws = [(bn, math.exp(-((z - pos) / 0.22) ** 2)) for bn, pos in anchors]
                tot = sum(w for _, w in ws)
                leg_blend = 0.28 * smoothstep(1.02, 0.72, z) * smoothstep(0.03, 0.14, abs(x))
                tab_scale = 1.0 - leg_blend
                for bn, w in ws:
                    if (w / tot) * tab_scale > 0.01:
                        add_vweight(obj, v.index, bn, (w / tot) * tab_scale)
                if leg_blend > 0.01:
                    leg_bone = "UpperLeg_L" if x >= 0 else "UpperLeg_R"
                    add_vweight(obj, v.index, leg_bone, leg_blend)
        return

    # Long Back Cloak
    if tag == "cloak":
        for v in obj.data.vertices:
            z = v.co.z
            if z >= 1.44:
                add_vweight(obj, v.index, "UpperChest", 1.0)
            else:
                anchors = [("UpperChest", 1.45), ("Cloak_01", 1.26), ("Cloak_02", 0.98), ("Cloak_03", 0.45)]
                ws = [(bn, math.exp(-((z - pos) / 0.22) ** 2)) for bn, pos in anchors]
                tot = sum(w for _, w in ws)
                for bn, w in ws:
                    if w / tot > 0.01:
                        add_vweight(obj, v.index, bn, w / tot)
        return

    raise ValueError(f"Unhandled part_tag for skinning: {tag}")


def wire_textured_material(mat, slot_name):
    """Connect baked 2048x2048 Albedo, Normal (+Y OpenGL), and Unity MaskMap (R=Met, G=AO, B=Emis, A=Smooth)
    into a clean Principled BSDF for Blender preview renders and clean FBX material references."""
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    # Load images
    p_alb = os.path.join(TEX_DIR, f"Paladin_{slot_name}_Albedo.png")
    p_nrm = os.path.join(TEX_DIR, f"Paladin_{slot_name}_Normal.png")
    p_msk = os.path.join(TEX_DIR, f"Paladin_{slot_name}_MaskMap.png")

    img_alb = bpy.data.images.load(p_alb, check_existing=True)
    img_alb.colorspace_settings.name = 'sRGB'
    img_nrm = bpy.data.images.load(p_nrm, check_existing=True)
    img_nrm.colorspace_settings.name = 'Non-Color'
    img_msk = bpy.data.images.load(p_msk, check_existing=True)
    img_msk.colorspace_settings.name = 'Non-Color'

    t_alb = nt.nodes.new("ShaderNodeTexImage")
    t_alb.image = img_alb
    t_nrm = nt.nodes.new("ShaderNodeTexImage")
    t_nrm.image = img_nrm
    t_msk = nt.nodes.new("ShaderNodeTexImage")
    t_msk.image = img_msk

    # Split MaskMap: R=Metallic, G=AO, B=Emission, A=Smoothness
    sep = nt.nodes.new("ShaderNodeSeparateColor")
    nt.links.new(t_msk.outputs["Color"], sep.inputs["Color"])

    # Multiply Albedo by subtle AO (strength 0.65) for rich Cycles preview shading
    ao_mix = nt.nodes.new("ShaderNodeMix")
    ao_mix.data_type = 'RGBA'
    ao_mix.blend_type = 'MULTIPLY'
    ao_mix.inputs["Factor"].default_value = 0.65
    nt.links.new(t_alb.outputs["Color"], ao_mix.inputs["A"])
    nt.links.new(sep.outputs["Green"], ao_mix.inputs["B"])
    nt.links.new(ao_mix.outputs["Result"], bsdf.inputs["Base Color"])

    # Metallic <- MaskMap.R
    nt.links.new(sep.outputs["Red"], bsdf.inputs["Metallic"])

    # Roughness <- 1.0 - MaskMap.A (Smoothness)
    inv = nt.nodes.new("ShaderNodeMath")
    inv.operation = 'SUBTRACT'
    inv.inputs[0].default_value = 1.0
    nt.links.new(t_msk.outputs["Alpha"], inv.inputs[1])
    nt.links.new(inv.outputs["Value"], bsdf.inputs["Roughness"])

    # Emission <- MaskMap.B * warm gold glow (visor slit)
    if slot_name == "Armor":
        bsdf.inputs["Emission Color"].default_value = (1.0, 0.72, 0.20, 1.0)
        em_mul = nt.nodes.new("ShaderNodeMath")
        em_mul.operation = 'MULTIPLY'
        em_mul.inputs[1].default_value = 4.5  # strong warm visor glow
        nt.links.new(sep.outputs["Blue"], em_mul.inputs[0])
        nt.links.new(em_mul.outputs["Value"], bsdf.inputs["Emission Strength"])

    # Normal Map (+Y OpenGL tangent space)
    nrm_node = nt.nodes.new("ShaderNodeNormalMap")
    nrm_node.inputs["Strength"].default_value = 1.0
    nt.links.new(t_nrm.outputs["Color"], nrm_node.inputs["Color"])
    nt.links.new(nrm_node.outputs["Normal"], bsdf.inputs["Normal"])


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    scene.unit_settings.scale_length = 1.0

    # 1. Append Humanoid_Rig from rig blend (exact 66 bones, untouched)
    with bpy.data.libraries.load(RIG_BLEND, link=False) as (data_from, data_to):
        data_to.objects = ["Humanoid_Rig"]
    arm_obj = bpy.data.objects["Humanoid_Rig"]
    scene.collection.objects.link(arm_obj)
    arm_obj.location = (0, 0, 0)
    arm_obj.rotation_euler = (0, 0, 0)
    arm_obj.scale = (1, 1, 1)

    # 2. Append Paladin_Game collection from paladin_game_v001.blend
    with bpy.data.libraries.load(GAME_BLEND, link=False) as (data_from, data_to):
        data_to.collections = ["Paladin_Game"]
    game_col = bpy.data.collections["Paladin_Game"]
    scene.collection.children.link(game_col)
    game_parts = list(game_col.objects)

    # 3. Skin every part cleanly
    for obj in game_parts:
        skin_part(obj, arm_obj)

    # 4. Wire baked 2048x2048 textures to the 3 materials
    for slot_name in ("Armor", "Cloth", "Leather"):
        m = bpy.data.materials.get(f"Paladin_{slot_name}")
        if m is not None:
            wire_textured_material(m, slot_name)

    # 5. Join all game parts into a single clean Unity-ready mesh 'Paladin_Mesh'
    bpy.ops.object.select_all(action='DESELECT')
    for obj in game_parts:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = game_parts[0]
    bpy.ops.object.join()
    paladin = bpy.context.view_layer.objects.active
    paladin.name = "Paladin_Mesh"
    paladin.data.name = "Paladin_Mesh"

    # Limit to 4 bone weights per vertex & normalize (Unity standard)
    bpy.ops.object.mode_set(mode='WEIGHT_PAINT')
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)
    bpy.ops.object.mode_set(mode='OBJECT')

    # Verify Root has NO vertex group and ZERO weights
    if "Root" in paladin.vertex_groups:
        paladin.vertex_groups.remove(paladin.vertex_groups["Root"])

    # Verify zero unweighted vertices and min_z == 0.0
    unweighted = 0
    min_z = 1e9
    max_z = -1e9
    for v in paladin.data.vertices:
        if len(v.groups) == 0 or sum(g.weight for g in v.groups) < 0.01:
            unweighted += 1
        min_z = min(min_z, v.co.z)
        max_z = max(max_z, v.co.z)

    assert unweighted == 0, f"Found {unweighted} unweighted vertices!"
    assert "Root" not in paladin.vertex_groups, "Root vertex group must not exist!"
    assert abs(min_z) < 1e-4, f"Expected soles at z=0.0, got min_z={min_z}"

    # Parent mesh to Humanoid_Rig with Armature modifier
    paladin.parent = arm_obj
    arm_mod = paladin.modifiers.new("Armature", 'ARMATURE')
    arm_mod.object = arm_obj
    arm_mod.use_vertex_groups = True

    # Save rigged + textured blend first, then make paths relative and re-save
    bpy.ops.wm.save_as_mainfile(filepath=RIGGED_BLEND)
    bpy.ops.file.make_paths_relative()
    bpy.ops.wm.save_as_mainfile(filepath=RIGGED_BLEND)

    # Export paladin_game_v001.fbx (EXACT rig export settings, embedded textures OFF)
    bpy.ops.object.select_all(action='DESELECT')
    arm_obj.select_set(True)
    paladin.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj

    bpy.ops.export_scene.fbx(
        filepath=OUT_FBX,
        use_selection=True,
        object_types={'ARMATURE', 'MESH'},
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        use_mesh_modifiers=False,
        mesh_smooth_type='FACE',
        add_leaf_bones=False,
        primary_bone_axis='Y',
        secondary_bone_axis='X',
        armature_nodetype='NULL',
        bake_anim=False,
        use_custom_props=True,
        path_mode='RELATIVE',
        embed_textures=False,
    )

    paladin.data.calc_loop_triangles()
    print(f"=== SKINNING & EXPORT COMPLETE ===")
    print(f"Mesh: {paladin.name}, Tris: {len(paladin.data.loop_triangles):,}, Verts: {len(paladin.data.vertices):,}")
    print(f"Materials ({len(paladin.data.materials)}): {[m.name for m in paladin.data.materials]}")
    print(f"Vertex groups: {len(paladin.vertex_groups)} (Root present: {'Root' in paladin.vertex_groups})")
    print(f"Unweighted verts: {unweighted}, min_z: {min_z:.5f} m, max_z: {max_z:.5f} m")
    print(f"FBX saved: {OUT_FBX} ({os.path.getsize(OUT_FBX)/1024:.1f} KB)")


if __name__ == "__main__":
    main()
