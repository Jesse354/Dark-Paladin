"""
bake_paladin.py
Builds procedural Blender shader materials for Armor, Cloth, and Leather,
and bakes High-Res (paladin_high_v001.blend) -> Game Mesh (paladin_game_v001.blend)
at 2048x2048 using Cycles CPU:
  - Normal (Tangent space, OpenGL +Y, selected-to-active)
  - AO (Ambient Occlusion)
  - Albedo (BaseColor via Emit pass so metals bake accurately)
  - Metallic, Smoothness (1 - Roughness), Emission mask

Outputs raw bake layers into textures/_raw/ for postprocess_textures.py to pack
into final Unity-ready Albedo, Normal, and MaskMap (R=Met, G=AO, B=Emis, A=Smooth).

Run: blender -b --factory-startup --python bake_paladin.py
"""

import os
import sys
import time
import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
RAW_DIR = os.path.join(HERE, "textures", "_raw")
os.makedirs(RAW_DIR, exist_ok=True)

TEX_SIZE = 2048


def setup_cycles():
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.use_denoising = False
    scene.cycles.max_bounces = 2
    scene.cycles.diffuse_bounces = 1
    scene.cycles.glossy_bounces = 1
    scene.render.threads_mode = 'FIXED'
    scene.render.threads = 8
    scene.render.bake.margin = 16
    scene.render.bake.margin_type = 'EXTEND'
    scene.render.bake.use_clear = True
    # Linear for data maps, sRGB for Albedo handled per-image
    scene.view_settings.view_transform = 'Standard'
    scene.view_settings.look = 'None'


def append_collection_objects(blend_path, col_name):
    with bpy.data.libraries.load(blend_path, link=False) as (data_from, data_to):
        data_to.collections = [col_name]
    col = bpy.data.collections[col_name]
    bpy.context.scene.collection.children.link(col)
    return list(col.objects)


def join_objects(objs, new_name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.hide_viewport = False
        o.hide_render = False
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    joined = bpy.context.view_layer.objects.active
    joined.name = new_name
    bpy.ops.object.select_all(action='DESELECT')
    return joined


# ==============================================================================
# PROCEDURAL MATERIALS FOR BAKING (100% GENERATED, ZERO DOWNLOADED TEXTURES)
# ==============================================================================

def make_armor_steel_mat(name="Mat_Steel", is_chainmail=False, is_visor=False, gold_trim=False):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    if is_visor:
        bsdf.inputs["Base Color"].default_value = (1.0, 0.76, 0.28, 1.0)
        bsdf.inputs["Metallic"].default_value = 0.0
        bsdf.inputs["Roughness"].default_value = 0.2
        bsdf.inputs["Emission Color"].default_value = (1.0, 0.76, 0.28, 1.0)
        bsdf.inputs["Emission Strength"].default_value = 1.0
        return mat

    tc = nt.nodes.new("ShaderNodeTexCoord")
    geom = nt.nodes.new("ShaderNodeNewGeometry")

    if is_chainmail:
        # Dark iron chainmail using Voronoi + Noise
        vor = nt.nodes.new("ShaderNodeTexVoronoi")
        vor.feature = 'DISTANCE_TO_EDGE'
        vor.inputs["Scale"].default_value = 190.0
        nt.links.new(tc.outputs["Object"], vor.inputs["Vector"])

        ramp = nt.nodes.new("ShaderNodeValToRGB")
        ramp.color_ramp.elements[0].position = 0.06
        ramp.color_ramp.elements[0].color = (0.04, 0.045, 0.052, 1.0)
        ramp.color_ramp.elements[1].position = 0.24
        ramp.color_ramp.elements[1].color = (0.20, 0.21, 0.23, 1.0)
        nt.links.new(vor.outputs["Distance"], ramp.inputs["Fac"])

        nt.links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
        bsdf.inputs["Metallic"].default_value = 0.85
        bsdf.inputs["Roughness"].default_value = 0.52
        return mat

    # Polished steel plate with subtle brushed scratches, edge wear, and optional gold filigree trim
    noise_fine = nt.nodes.new("ShaderNodeTexNoise")
    noise_fine.inputs["Scale"].default_value = 45.0
    noise_fine.inputs["Detail"].default_value = 8.0
    noise_fine.inputs["Roughness"].default_value = 0.65
    nt.links.new(tc.outputs["Object"], noise_fine.inputs["Vector"])

    noise_macro = nt.nodes.new("ShaderNodeTexNoise")
    noise_macro.inputs["Scale"].default_value = 6.5
    noise_macro.inputs["Detail"].default_value = 4.0
    nt.links.new(tc.outputs["Object"], noise_macro.inputs["Vector"])

    # Mix fine & macro for steel tone variation
    mix_n = nt.nodes.new("ShaderNodeMix")
    mix_n.data_type = 'FLOAT'
    mix_n.inputs["Factor"].default_value = 0.35
    nt.links.new(noise_fine.outputs["Fac"], mix_n.inputs["A"])
    nt.links.new(noise_macro.outputs["Fac"], mix_n.inputs["B"])

    steel_ramp = nt.nodes.new("ShaderNodeValToRGB")
    steel_ramp.color_ramp.elements[0].position = 0.25
    steel_ramp.color_ramp.elements[0].color = (0.24, 0.25, 0.28, 1.0)
    steel_ramp.color_ramp.elements[1].position = 0.78
    steel_ramp.color_ramp.elements[1].color = (0.48, 0.49, 0.52, 1.0)
    nt.links.new(mix_n.outputs["Result"], steel_ramp.inputs["Fac"])

    rough_map = nt.nodes.new("ShaderNodeMapRange")
    rough_map.inputs["From Min"].default_value = 0.2
    rough_map.inputs["From Max"].default_value = 0.8
    rough_map.inputs["To Min"].default_value = 0.24
    rough_map.inputs["To Max"].default_value = 0.42
    nt.links.new(mix_n.outputs["Result"], rough_map.inputs["Value"])

    if gold_trim:
        # Use geometry pointiness to catch ridges/rims/filigree edges in antique gold
        p_ramp = nt.nodes.new("ShaderNodeValToRGB")
        p_ramp.color_ramp.elements[0].position = 0.535
        p_ramp.color_ramp.elements[0].color = (0.0, 0.0, 0.0, 1.0)
        p_ramp.color_ramp.elements[1].position = 0.575
        p_ramp.color_ramp.elements[1].color = (1.0, 1.0, 1.0, 1.0)
        nt.links.new(geom.outputs["Pointiness"], p_ramp.inputs["Fac"])

        col_mix = nt.nodes.new("ShaderNodeMix")
        col_mix.data_type = 'RGBA'
        col_mix.inputs["B"].default_value = (0.76, 0.55, 0.19, 1.0)  # antique gold
        nt.links.new(p_ramp.outputs["Color"], col_mix.inputs["Factor"])
        nt.links.new(steel_ramp.outputs["Color"], col_mix.inputs["A"])
        nt.links.new(col_mix.outputs["Result"], bsdf.inputs["Base Color"])
    else:
        nt.links.new(steel_ramp.outputs["Color"], bsdf.inputs["Base Color"])

    bsdf.inputs["Metallic"].default_value = 0.94
    nt.links.new(rough_map.outputs["Result"], bsdf.inputs["Roughness"])
    return mat


def make_cloth_mat(name="Mat_Cloth"):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(tc.outputs["Object"], sep.inputs["Vector"])

    # Linen weave + macro weathering
    weave = nt.nodes.new("ShaderNodeTexNoise")
    weave.inputs["Scale"].default_value = 120.0
    weave.inputs["Detail"].default_value = 6.0
    nt.links.new(tc.outputs["Object"], weave.inputs["Vector"])

    dirt = nt.nodes.new("ShaderNodeTexNoise")
    dirt.inputs["Scale"].default_value = 5.5
    dirt.inputs["Detail"].default_value = 5.0
    nt.links.new(tc.outputs["Object"], dirt.inputs["Vector"])

    # Height gradient: slightly darker weathered hem near bottom (z < 0.45)
    hem_grad = nt.nodes.new("ShaderNodeMapRange")
    hem_grad.inputs["From Min"].default_value = 0.14
    hem_grad.inputs["From Max"].default_value = 0.55
    hem_grad.inputs["To Min"].default_value = 0.0
    hem_grad.inputs["To Max"].default_value = 1.0
    nt.links.new(sep.outputs["Z"], hem_grad.inputs["Value"])

    # Off-white heavy linen
    col_ramp = nt.nodes.new("ShaderNodeValToRGB")
    col_ramp.color_ramp.elements[0].position = 0.25
    col_ramp.color_ramp.elements[0].color = (0.56, 0.52, 0.45, 1.0)
    col_ramp.color_ramp.elements[1].position = 0.78
    col_ramp.color_ramp.elements[1].color = (0.76, 0.73, 0.67, 1.0)
    nt.links.new(dirt.outputs["Fac"], col_ramp.inputs["Fac"])

    # Darken slightly toward hem
    hem_mix = nt.nodes.new("ShaderNodeMix")
    hem_mix.data_type = 'RGBA'
    hem_mix.inputs["A"].default_value = (0.42, 0.37, 0.30, 1.0)
    nt.links.new(hem_grad.outputs["Result"], hem_mix.inputs["Factor"])
    nt.links.new(col_ramp.outputs["Color"], hem_mix.inputs["B"])

    # Subtle weave modulation
    weave_mix = nt.nodes.new("ShaderNodeMix")
    weave_mix.data_type = 'RGBA'
    weave_mix.blend_type = 'MULTIPLY'
    weave_mix.inputs["Factor"].default_value = 0.12
    nt.links.new(hem_mix.outputs["Result"], weave_mix.inputs["A"])
    nt.links.new(weave.outputs["Color"], weave_mix.inputs["B"])

    nt.links.new(weave_mix.outputs["Result"], bsdf.inputs["Base Color"])
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["Roughness"].default_value = 0.86
    return mat


def make_leather_mat(name="Mat_Leather", is_buckle=False):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    if is_buckle:
        bsdf.inputs["Base Color"].default_value = (0.68, 0.49, 0.18, 1.0)
        bsdf.inputs["Metallic"].default_value = 0.92
        bsdf.inputs["Roughness"].default_value = 0.30
        return mat

    tc = nt.nodes.new("ShaderNodeTexCoord")
    grain = nt.nodes.new("ShaderNodeTexNoise")
    grain.inputs["Scale"].default_value = 75.0
    grain.inputs["Detail"].default_value = 6.0
    nt.links.new(tc.outputs["Object"], grain.inputs["Vector"])

    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.25
    ramp.color_ramp.elements[0].color = (0.09, 0.045, 0.022, 1.0)
    ramp.color_ramp.elements[1].position = 0.78
    ramp.color_ramp.elements[1].color = (0.20, 0.11, 0.055, 1.0)
    nt.links.new(grain.outputs["Fac"], ramp.inputs["Fac"])

    nt.links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["Roughness"].default_value = 0.62
    return mat


def assign_procedural_mats(objs):
    m_steel = make_armor_steel_mat("Bake_Steel", gold_trim=False)
    m_steel_gold = make_armor_steel_mat("Bake_SteelGold", gold_trim=True)
    m_chain = make_armor_steel_mat("Bake_Chainmail", is_chainmail=True)
    m_visor = make_armor_steel_mat("Bake_VisorGlow", is_visor=True)
    m_cloth = make_cloth_mat("Bake_Cloth")
    m_leather = make_leather_mat("Bake_Leather", is_buckle=False)
    m_buckle = make_leather_mat("Bake_Buckle", is_buckle=True)

    for obj in objs:
        tag = obj.get("part_tag", "")
        slot = obj.get("mat_slot", "Armor")
        obj.data.materials.clear()
        if slot == "Cloth":
            obj.data.materials.append(m_cloth)
        elif slot == "Leather":
            obj.data.materials.append(m_buckle if "buckle" in tag else m_leather)
        else:
            if "visor" in tag:
                obj.data.materials.append(m_visor)
            elif "chainmail" in tag or "upperleg" in tag or "torso_core" in tag:
                obj.data.materials.append(m_chain)
            elif any(k in tag for k in ("pauldron", "helm", "gorget", "couter", "vambrace", "poleyn", "greave")):
                obj.data.materials.append(m_steel_gold)
            else:
                obj.data.materials.append(m_steel)


def reroute_channel_to_emit(mat, channel_name):
    """Temporarily route a Principled BSDF input (Base Color, Metallic, Roughness, Emission Strength)
    into an Emission node so Cycles EMIT bake outputs exact values for both metals and dielectrics."""
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL')

    emit = nt.nodes.get("_TempEmit")
    if emit is None:
        emit = nt.nodes.new("ShaderNodeEmission")
        emit.name = "_TempEmit"

    # Clear existing links to emit.inputs["Color"]
    for l in list(emit.inputs["Color"].links):
        nt.links.remove(l)

    inp = bsdf.inputs[channel_name]
    if inp.is_linked:
        src_sock = inp.links[0].from_socket
        nt.links.new(src_sock, emit.inputs["Color"])
    else:
        val = inp.default_value
        if isinstance(val, float):
            emit.inputs["Color"].default_value = (val, val, val, 1.0)
        else:
            emit.inputs["Color"].default_value = tuple(val)

    emit.inputs["Strength"].default_value = 1.0
    for l in list(out.inputs["Surface"].links):
        nt.links.remove(l)
    nt.links.new(emit.outputs["Emission"], out.inputs["Surface"])


def restore_bsdf_output(mat):
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL')
    for l in list(out.inputs["Surface"].links):
        nt.links.remove(l)
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])


def ensure_bake_image_node(target_obj, img):
    for mat in target_obj.data.materials:
        nt = mat.node_tree
        img_node = nt.nodes.get("_BakeTargetImg")
        if img_node is None:
            img_node = nt.nodes.new("ShaderNodeTexImage")
            img_node.name = "_BakeTargetImg"
        img_node.image = img
        for n in nt.nodes:
            n.select = False
        img_node.select = True
        nt.nodes.active = img_node


def bake_pass(target_obj, high_obj, bake_type, out_path, samples=1, is_srgb=False, selected_to_active=False):
    t0 = time.time()
    scene = bpy.context.scene
    scene.cycles.samples = samples

    img = bpy.data.images.new("BakeTmp", width=TEX_SIZE, height=TEX_SIZE, alpha=False)
    img.colorspace_settings.name = 'sRGB' if is_srgb else 'Non-Color'
    ensure_bake_image_node(target_obj, img)

    bpy.ops.object.select_all(action='DESELECT')
    if selected_to_active and high_obj is not None:
        high_obj.hide_render = False
        high_obj.hide_viewport = False
        high_obj.select_set(True)
    target_obj.hide_render = False
    target_obj.hide_viewport = False
    target_obj.select_set(True)
    bpy.context.view_layer.objects.active = target_obj

    scene.render.bake.use_selected_to_active = selected_to_active
    scene.render.bake.cage_extrusion = 0.018
    scene.render.bake.max_ray_distance = 0.045
    scene.render.bake.normal_space = 'TANGENT'
    scene.render.bake.normal_r = 'POS_X'
    scene.render.bake.normal_g = 'POS_Y'  # OpenGL / Unity convention (+Y)
    scene.render.bake.normal_b = 'POS_Z'

    bpy.ops.object.bake(type=bake_type)

    img.filepath_raw = out_path
    img.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGB'
    scene.render.image_settings.color_depth = '8'
    img.save_render(out_path) if is_srgb else img.save()
    bpy.data.images.remove(img)
    print(f"  Baked {os.path.basename(out_path)} ({bake_type}, {samples} spp) in {time.time() - t0:.1f}s")


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    setup_cycles()

    high_blend = os.path.join(HERE, "paladin_high_v001.blend")
    game_blend = os.path.join(HERE, "paladin_game_v001.blend")

    high_objs = append_collection_objects(high_blend, "Paladin_High")
    game_objs = append_collection_objects(game_blend, "Paladin_Game")

    # Assign procedural materials to game objects (and high objects)
    assign_procedural_mats(game_objs)
    assign_procedural_mats(high_objs)

    # Pre-group by material slot before joining removes merged objects
    game_by_slot = {s: [o for o in game_objs if o.get("mat_slot") == s] for s in ("Armor", "Cloth", "Leather")}
    high_by_slot = {s: [o for o in high_objs if o.get("mat_slot") == s] for s in ("Armor", "Cloth", "Leather")}

    for slot in ("Armor", "Cloth", "Leather"):
        print(f"=== BAKING SLOT: {slot} ===")
        g_list = game_by_slot[slot]
        h_list = high_by_slot[slot]

        target = join_objects(g_list, f"BakeTarget_{slot}")
        high = join_objects(h_list, f"BakeHigh_{slot}")

        # Hide everything except what we're baking
        for o in bpy.context.scene.objects:
            o.hide_render = True
            o.hide_viewport = True

        # 1. High -> Game Normal Map (Tangent Space, OpenGL +Y)
        bake_pass(target, high, 'NORMAL', os.path.join(RAW_DIR, f"{slot}_Normal.png"),
                  samples=1, is_srgb=False, selected_to_active=True)

        # 2. Ambient Occlusion (baked on game mesh with self-occlusion; fast & clean)
        high.hide_render = True
        bake_pass(target, None, 'AO', os.path.join(RAW_DIR, f"{slot}_AO.png"),
                  samples=16, is_srgb=False, selected_to_active=False)

        # 3. Albedo, Metallic, Roughness, Emission via EMIT pass (exact for metals & dielectrics)
        for ch_name, suffix, srgb in (
            ("Base Color", "Albedo", True),
            ("Metallic", "Metallic", False),
            ("Roughness", "Roughness", False),
            ("Emission Strength", "Emission", False),
        ):
            for m in target.data.materials:
                reroute_channel_to_emit(m, ch_name)
            bake_pass(target, None, 'EMIT', os.path.join(RAW_DIR, f"{slot}_{suffix}.png"),
                      samples=1, is_srgb=srgb, selected_to_active=False)

        for m in target.data.materials:
            restore_bsdf_output(m)

    print("=== ALL RAW BAKES COMPLETE ===")


if __name__ == "__main__":
    main()
