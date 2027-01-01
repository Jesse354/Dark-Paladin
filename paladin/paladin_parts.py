"""
Procedural geometry builder for Dark Paladin (Concept A Radiant v003).
Shared by build_paladin_high.py (high-detail sculpted/subdivided source for baking)
and build_paladin_game.py (40-60k triangle game mesh with clean UVs).

Conventions (matching RIG_SPEC.md):
- Blender Z-up, meters, character faces -Y, character's left is +X.
- T-pose, ~1.85 m tall, soles strictly at z = 0.000.
- 100% procedural (zero outside assets).
"""

import math
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def set_smooth(obj, smooth=True):
    mesh = obj.data
    mesh.polygons.foreach_set("use_smooth", [smooth] * len(mesh.polygons))
    mesh.update()


def add_bevel_and_subsurf(obj, bevel_width=0.002, bevel_segs=2, subsurf_levels=1, high_res=False):
    if bevel_width > 0:
        bev = obj.modifiers.new("Bevel", 'BEVEL')
        bev.width = bevel_width
        bev.segments = bevel_segs if high_res else max(1, bevel_segs - 1)
        bev.limit_method = 'ANGLE'
        bev.angle_limit = math.radians(32)
    if subsurf_levels > 0:
        sub = obj.modifiers.new("Subsurf", 'SUBSURF')
        sub.levels = subsurf_levels
        sub.render_levels = subsurf_levels


def apply_all_modifiers(obj):
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    for mod in list(obj.modifiers):
        try:
            bpy.ops.object.modifier_apply(modifier=mod.name)
        except Exception as e:
            print(f"Warn: modifier {mod.name} on {obj.name}: {e}")
    obj.select_set(False)


def create_mesh_object(name, bm, collection=None, part_tag="", mat_slot="Armor"):
    mesh = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    if collection is not None:
        collection.objects.link(obj)
    else:
        bpy.context.scene.collection.objects.link(obj)
    set_smooth(obj, True)
    obj["part_tag"] = part_tag
    obj["mat_slot"] = mat_slot
    return obj


def loft_rings(bm, rings, close_u=True, cap_bottom=False, cap_top=False):
    """Connect a list of rings (each a list of Vector of equal length) into quad strips."""
    vert_rings = []
    for ring in rings:
        vring = [bm.verts.new(p) for p in ring]
        vert_rings.append(vring)
    n_u = len(rings[0])
    for r_i in range(len(vert_rings) - 1):
        r0 = vert_rings[r_i]
        r1 = vert_rings[r_i + 1]
        end_u = n_u if close_u else (n_u - 1)
        for u in range(end_u):
            u_next = (u + 1) % n_u
            try:
                bm.faces.new((r0[u], r0[u_next], r1[u_next], r1[u]))
            except ValueError:
                pass
    if cap_bottom and close_u:
        try:
            bm.faces.new(list(reversed(vert_rings[0])))
        except ValueError:
            pass
    if cap_top and close_u:
        try:
            bm.faces.new(vert_rings[-1])
        except ValueError:
            pass
    return vert_rings


# ==============================================================================
# 1. GREAT HELM + GORGET + VISOR GLOW CORE
# ==============================================================================

def build_helm(collection, high_res=False):
    objs = []
    n_u = 48 if high_res else 32
    n_v = 28 if high_res else 18

    # Outer great helm shell (domed knight barbute/great helm with sagittal ridge)
    bm = bmesh.new()
    rings = []
    # z from 1.565 (base rim) to 1.855 (crown top)
    for iv in range(n_v + 1):
        t = iv / n_v
        z = 1.565 + t * 0.290
        # Profile radii (rx, ry_front, ry_back)
        if t < 0.15:
            # Slight flare at neck rim
            flare = 1.0 + 0.10 * (1.0 - t / 0.15)
            rx = 0.098 * flare
            ry_f = 0.118 * flare
            ry_b = 0.112 * flare
        elif t < 0.65:
            # Face/jaw/brow section, subtly broadening toward temples
            u = (t - 0.15) / 0.50
            rx = 0.098 + 0.012 * math.sin(u * math.pi)
            ry_f = 0.118 + 0.010 * math.sin(u * math.pi * 0.8)
            ry_b = 0.112 + 0.008 * math.sin(u * math.pi)
        else:
            # Domed slightly pointed crown
            u = (t - 0.65) / 0.35
            c = math.cos(u * math.pi * 0.5)
            c = max(0.015, c ** 0.78)
            rx = 0.100 * c
            ry_f = 0.120 * c
            ry_b = 0.114 * c

        ring = []
        for iu in range(n_u):
            ang = 2.0 * math.pi * iu / n_u  # 0 = +X, -pi/2 = -Y (front)
            ca, sa = math.cos(ang), math.sin(ang)
            x = rx * ca
            y = (ry_f if sa < 0 else ry_b) * sa - 0.010

            # Angular knightly front keel (subtle prow along front centerline)
            if sa < 0:
                front_align = (-sa) ** 3
                keel = 0.014 * front_align * math.sin(min(1.0, t / 0.85) * math.pi)
                y -= keel

            # Sagittal crest ridge along top/front/back centerline
            center_align = abs(sa) ** 14
            if t > 0.58:
                crest_h = 0.016 * center_align * math.sin(((t - 0.58) / 0.42) * math.pi)
                z_off = crest_h * 0.85
                y += math.copysign(crest_h * 0.5, sa)
            else:
                z_off = 0.0

            # Brow band ridge around z = 1.755 (t ~ 0.655)
            brow_bump = 0.006 * math.exp(-((t - 0.66) / 0.032) ** 2) * (1.0 if sa < 0.2 else 0.4)
            x += ca * brow_bump
            y += sa * brow_bump

            # Recessed T-visor slit on front face (sa < -0.65)
            # Horizontal eye slit: z in [1.720, 1.744], |x| < 0.068
            # Vertical nasal slit: z in [1.615, 1.732], |x| < 0.013
            if sa < -0.55:
                in_horiz = (1.718 <= z <= 1.744) and (abs(x) < 0.066)
                in_vert = (1.612 <= z <= 1.735) and (abs(x) < 0.0135)
                if in_horiz or in_vert:
                    # Push inward deeply to create genuine physical visor recess
                    y += 0.024
                else:
                    # Raised visor trim lip right around the T-slit
                    near_h = (1.710 <= z <= 1.752) and (abs(x) < 0.074)
                    near_v = (1.605 <= z <= 1.742) and (abs(x) < 0.021)
                    if near_h or near_v:
                        y -= 0.0045

            # High-res rivets along brow & cheek rim
            if high_res:
                if abs(t - 0.66) < 0.018 or abs(t - 0.12) < 0.018:
                    riv = max(0.0, math.cos(ang * 12) ** 16)
                    x += ca * 0.0025 * riv
                    y += sa * 0.0025 * riv

            ring.append(Vector((x, y, z + z_off)))
        rings.append(ring)

    loft_rings(bm, rings, close_u=True, cap_bottom=True, cap_top=True)
    helm = create_mesh_object("Helm_Outer", bm, collection, part_tag="helm", mat_slot="Armor")
    if high_res:
        add_bevel_and_subsurf(helm, bevel_width=0.0, subsurf_levels=1, high_res=True)
        apply_all_modifiers(helm)
    objs.append(helm)

    # Inner glowing visor core sitting inside the T-visor recess
    bm_v = bmesh.new()
    bmesh.ops.create_uvsphere(
        bm_v, u_segments=24 if high_res else 16, v_segments=14 if high_res else 10, radius=0.088
    )
    for v in bm_v.verts:
        v.co.x *= 0.92
        v.co.y = v.co.y * 1.10 - 0.016
        v.co.z = v.co.z * 1.15 + 1.705
    visor_core = create_mesh_object("Helm_VisorCore", bm_v, collection, part_tag="visor_glow", mat_slot="Armor")
    objs.append(visor_core)

    # Gorget (layered steel neck collar at z = 1.46..1.58)
    bm_g = bmesh.new()
    g_rings = []
    n_gu = 36 if high_res else 24
    g_prof = [
        (1.455, 0.145, 0.132, 0.118),
        (1.485, 0.130, 0.118, 0.106),
        (1.515, 0.102, 0.098, 0.094),
        (1.548, 0.088, 0.090, 0.088),
        (1.578, 0.092, 0.094, 0.090),
    ]
    for z, rx, ry_f, ry_b in g_prof:
        ring = []
        for iu in range(n_gu):
            ang = 2.0 * math.pi * iu / n_gu
            ca, sa = math.cos(ang), math.sin(ang)
            x = rx * ca
            y = (ry_f if sa < 0 else ry_b) * sa - 0.008
            # Slight V dip in front
            z_mod = z - (0.018 * max(0.0, -sa) ** 2 if z < 1.50 else 0.0)
            ring.append(Vector((x, y, z_mod)))
        g_rings.append(ring)
    loft_rings(bm_g, g_rings, close_u=True, cap_bottom=True, cap_top=True)
    gorget = create_mesh_object("Gorget", bm_g, collection, part_tag="gorget", mat_slot="Armor")
    if high_res:
        add_bevel_and_subsurf(gorget, bevel_width=0.0, subsurf_levels=1, high_res=True)
        apply_all_modifiers(gorget)
    objs.append(gorget)

    return objs


# ==============================================================================
# 2. PAULDRONS (LAYERED SHOULDER ARMOR)
# ==============================================================================

def build_pauldrons(collection, high_res=False):
    objs = []
    n_u = 32 if high_res else 20
    n_v = 14 if high_res else 9

    for side, sgn in (("L", 1.0), ("R", -1.0)):
        bm = bmesh.new()
        # 3 overlapping curved lames from shoulder top (x=0.17..0.38, z=1.47)
        # Lame 0: main broad shoulder dome + upturned neck guard
        # Lame 1 & 2: stepped lower plates wrapping down upper arm
        lame_specs = [
            # (x_start, x_end, z_center, r_y, r_z, rim_flare, neck_guard)
            (0.165, 0.295, 1.480, 0.125, 0.118, 0.012, True),
            (0.245, 0.345, 1.472, 0.108, 0.100, 0.010, False),
            (0.300, 0.390, 1.468, 0.095, 0.088, 0.008, False),
        ]
        for li, (xs, xe, zc, ry, rz, flare, has_guard) in enumerate(lame_specs):
            rings = []
            for iv in range(n_v + 1):
                t = iv / n_v
                x = (xs + t * (xe - xs)) * sgn
                # Arch profile across top/front/back of shoulder (not closed under armpit)
                # angle from -0.68*pi (lower front) over 0 (top) to +0.68*pi (lower back)
                ring = []
                # Slight dome swell in the middle of the lame
                dome = 1.0 + 0.10 * math.sin(t * math.pi)
                # Raised edge lip at outer rim (t near 1) and inner rim (t near 0)
                lip = flare * (max(0.0, (t - 0.82) / 0.18) ** 2)
                if has_guard and t < 0.22:
                    guard_lift = 0.038 * ((1.0 - t / 0.22) ** 1.6)
                else:
                    guard_lift = 0.0

                for iu in range(n_u):
                    u = iu / (n_u - 1)
                    ang = -0.68 * math.pi + u * (1.36 * math.pi)
                    # ang=0 -> top (+Z), ang=-pi/2 -> front (-Y), ang=+pi/2 -> back (+Y)
                    sa = math.sin(ang)
                    ca = math.cos(ang)
                    # Pointed silhouette on outer rim
                    point = 1.0 + 0.08 * (1.0 - abs(sa)) * t
                    y = (ry * dome * point + lip) * sa
                    z = zc + (rz * dome * point + lip) * ca + guard_lift * max(0.0, ca)
                    # Subtle filigree rib relief in high-res
                    if high_res and li == 0:
                        rib = 0.003 * math.sin(u * math.pi * 6.0) * math.sin(t * math.pi)
                        y += sa * rib
                        z += ca * rib
                    ring.append(Vector((x, y, z)))
                rings.append(ring)
            loft_rings(bm, rings, close_u=False, cap_bottom=False, cap_top=False)

        pauldron = create_mesh_object(f"Pauldron_{side}", bm, collection, part_tag=f"pauldron_{side}", mat_slot="Armor")
        solid = pauldron.modifiers.new("Solidify", 'SOLIDIFY')
        solid.thickness = 0.007
        solid.offset = -1.0
        if high_res:
            add_bevel_and_subsurf(pauldron, bevel_width=0.0015, bevel_segs=2, subsurf_levels=1, high_res=True)
        apply_all_modifiers(pauldron)
        objs.append(pauldron)

    return objs


# ==============================================================================
# 3. ARMS: CHAINMAIL SLEEVES, REREBRACES, COUTERS, VAMBRACES, GAUNTLETS
# ==============================================================================

def build_tube_along_x(bm, x_samples, y_centers, z_centers, r_y_list, r_z_list, n_u=24, high_res=False, flutes=0, ridges=None):
    rings = []
    for i, x in enumerate(x_samples):
        yc, zc = y_centers[i], z_centers[i]
        ry, rz = r_y_list[i], r_z_list[i]
        ring = []
        for iu in range(n_u):
            ang = 2.0 * math.pi * iu / n_u
            ca, sa = math.cos(ang), math.sin(ang)
            r_mod = 1.0
            if flutes > 0 and high_res:
                r_mod += 0.025 * math.cos(ang * flutes)
            if ridges:
                for rx_pos, r_amp, r_w in ridges:
                    r_mod += r_amp * math.exp(-((abs(x) - rx_pos) / r_w) ** 2)
            ring.append(Vector((x, yc + ry * r_mod * sa, zc + rz * r_mod * ca)))
        rings.append(ring)
    loft_rings(bm, rings, close_u=True, cap_bottom=True, cap_top=True)


def build_arms_and_gauntlets(collection, high_res=False):
    objs = []
    n_u = 32 if high_res else 20

    # Finger bone data from RIG_SPEC.md (L side, R mirrors X)
    fingers_L = [
        ("Index",  [(0.845, -0.035, 1.460), (0.890, -0.038, 1.460), (0.918, -0.039, 1.460), (0.940, -0.041, 1.460)], 0.0115),
        ("Middle", [(0.850, -0.011, 1.460), (0.898, -0.011, 1.460), (0.928, -0.011, 1.460), (0.951, -0.011, 1.460)], 0.0120),
        ("Ring",   [(0.845,  0.013, 1.460), (0.890,  0.015, 1.460), (0.918,  0.017, 1.460), (0.940,  0.018, 1.460)], 0.0112),
        ("Little", [(0.835,  0.035, 1.460), (0.871,  0.039, 1.460), (0.893,  0.042, 1.460), (0.911,  0.044, 1.460)], 0.0098),
        ("Thumb",  [(0.775, -0.025, 1.450), (0.800, -0.062, 1.446), (0.826, -0.085, 1.444), (0.851, -0.099, 1.444)], 0.0125),
    ]

    for side, sgn in (("L", 1.0), ("R", -1.0)):
        # 3a. Chainmail inner arm sleeve (shoulder to elbow)
        bm_cm = bmesh.new()
        n_seg = 18 if high_res else 12
        xs, ys, zs, rys, rzs = [], [], [], [], []
        for i in range(n_seg + 1):
            t = i / n_seg
            ax = 0.16 + t * 0.36  # 0.16 to 0.52
            xs.append(ax * sgn)
            # Follow UpperArm -> LowerArm bend (elbow y=+0.02 at x=0.49)
            u_e = min(1.0, max(0.0, (ax - 0.19) / 0.30))
            ys.append(0.02 * u_e)
            zs.append(1.470 - 0.005 * u_e)
            r = 0.066 - 0.012 * t
            rys.append(r)
            rzs.append(r * 0.96)
        build_tube_along_x(bm_cm, xs, ys, zs, rys, rzs, n_u=n_u, high_res=high_res, flutes=16 if high_res else 0)
        cm_obj = create_mesh_object(f"Arm_Chainmail_{side}", bm_cm, collection, part_tag=f"arm_chainmail_{side}", mat_slot="Armor")
        objs.append(cm_obj)

        # 3b. Rerebrace (upper arm plate, x=0.31..0.46)
        bm_rr = bmesh.new()
        xs, ys, zs, rys, rzs = [], [], [], [], []
        for i in range(11 if high_res else 7):
            t = i / (10 if high_res else 6)
            ax = 0.31 + t * 0.15
            xs.append(ax * sgn)
            u_e = (ax - 0.19) / 0.30
            ys.append(0.02 * u_e)
            zs.append(1.470 - 0.005 * u_e)
            r = 0.068 - 0.006 * t + 0.004 * math.sin(t * math.pi)
            rys.append(r)
            rzs.append(r)
        build_tube_along_x(bm_rr, xs, ys, zs, rys, rzs, n_u=n_u, high_res=high_res,
                           ridges=[(0.32, 0.06, 0.008), (0.45, 0.06, 0.008)])
        rr_obj = create_mesh_object(f"Rerebrace_{side}", bm_rr, collection, part_tag=f"rerebrace_{side}", mat_slot="Armor")
        objs.append(rr_obj)

        # 3c. Couter (winged elbow cop at x=0.49, y=0.02, z=1.465)
        bm_ct = bmesh.new()
        bmesh.ops.create_uvsphere(bm_ct, u_segments=24 if high_res else 16, v_segments=14 if high_res else 10, radius=0.068)
        for v in bm_ct.verts:
            # Elongate slightly along X, push back (+Y) for pointed elbow cup
            x_loc = v.co.x * 1.15
            y_loc = v.co.y * 1.18 + (0.022 if v.co.y > 0 else 0.0)
            z_loc = v.co.z * 0.96
            # Winged flange flaring toward inner/outer sides
            if v.co.y > 0.01:
                z_loc *= 1.18
            v.co = Vector((0.49 * sgn + x_loc, 0.02 + y_loc, 1.465 + z_loc))
        ct_obj = create_mesh_object(f"Couter_{side}", bm_ct, collection, part_tag=f"couter_{side}", mat_slot="Armor")
        objs.append(ct_obj)

        # 3d. Vambrace (forearm plate, x=0.51..0.75)
        bm_vb = bmesh.new()
        n_vs = 16 if high_res else 10
        xs, ys, zs, rys, rzs = [], [], [], [], []
        for i in range(n_vs + 1):
            t = i / n_vs
            ax = 0.51 + t * 0.245  # 0.51 to 0.755
            xs.append(ax * sgn)
            u_f = (ax - 0.49) / 0.26
            ys.append(0.02 * (1.0 - u_f))
            zs.append(1.465 - 0.005 * u_f)
            # Broad near elbow, tapering to wrist, slight cuff flare at wrist
            flare = 0.009 * max(0.0, (t - 0.80) / 0.20) ** 2
            r_y = 0.060 - 0.018 * t + flare
            r_z = 0.056 - 0.019 * t + flare
            rys.append(r_y)
            rzs.append(r_z)
        build_tube_along_x(bm_vb, xs, ys, zs, rys, rzs, n_u=n_u, high_res=high_res, flutes=6 if high_res else 0,
                           ridges=[(0.525, 0.06, 0.009), (0.740, 0.08, 0.010)])
        vb_obj = create_mesh_object(f"Vambrace_{side}", bm_vb, collection, part_tag=f"vambrace_{side}", mat_slot="Armor")
        objs.append(vb_obj)

        # 3e. Gauntlet Palm & Backplate (x=0.745..0.850)
        bm_gp = bmesh.new()
        xs = [0.745 * sgn, 0.775 * sgn, 0.810 * sgn, 0.848 * sgn]
        ys = [0.0, -0.002, -0.002, -0.001]
        zs = [1.460, 1.460, 1.460, 1.460]
        rys = [0.044, 0.050, 0.052, 0.048]
        rzs = [0.028, 0.025, 0.024, 0.019]
        build_tube_along_x(bm_gp, xs, ys, zs, rys, rzs, n_u=20 if high_res else 14, high_res=high_res,
                           ridges=[(0.840, 0.14, 0.008)])
        gp_obj = create_mesh_object(f"Gauntlet_Palm_{side}", bm_gp, collection, part_tag=f"gauntlet_palm_{side}", mat_slot="Armor")
        objs.append(gp_obj)

        # 3f. Gauntlet Articulated Fingers (3 segments per finger, tagged per finger)
        for fname, pts, rad in fingers_L:
            bm_f = bmesh.new()
            for seg_i in range(3):
                p0 = Vector((pts[seg_i][0] * sgn, pts[seg_i][1], pts[seg_i][2]))
                p1 = Vector((pts[seg_i + 1][0] * sgn, pts[seg_i + 1][1], pts[seg_i + 1][2]))
                d = p1 - p0
                length = d.length
                r0 = rad * (1.0 - 0.14 * seg_i)
                r1 = rad * (1.0 - 0.14 * (seg_i + 1))
                # Build small tapered plated cylinder oriented along d
                z_axis = d.normalized()
                up = Vector((0, 0, 1))
                x_axis = up.cross(z_axis).normalized()
                y_axis = z_axis.cross(x_axis).normalized()
                n_fu = 12 if high_res else 8
                f_rings = []
                for k in range(3):
                    tk = k / 2.0
                    c = p0 + d * (0.04 + 0.92 * tk)
                    r = r0 * (1.0 - tk) + r1 * tk
                    if k == 1:
                        r *= 1.08  # knuckle/plate swell
                    ring = []
                    for iu in range(n_fu):
                        ang = 2.0 * math.pi * iu / n_fu
                        ring.append(c + x_axis * (r * math.cos(ang)) + y_axis * (r * 0.88 * math.sin(ang)))
                    f_rings.append(ring)
                loft_rings(bm_f, f_rings, close_u=True, cap_bottom=True, cap_top=True)
            f_obj = create_mesh_object(f"Gauntlet_{fname}_{side}", bm_f, collection,
                                       part_tag=f"finger_{fname}_{side}", mat_slot="Armor")
            objs.append(f_obj)

    return objs


# ==============================================================================
# 4. LEGS: CHAINMAIL THIGHS, POLEYNS (KNEES), GREAVES (SHINS), SABATONS (BOOTS)
# ==============================================================================

def build_legs_and_boots(collection, high_res=False):
    objs = []
    n_u = 32 if high_res else 20

    for side, sgn in (("L", 1.0), ("R", -1.0)):
        # 4a. Upper leg chainmail/cuisses (z = 0.50..0.98)
        bm_ul = bmesh.new()
        rings = []
        n_v = 14 if high_res else 9
        for iv in range(n_v + 1):
            t = iv / n_v
            z = 0.50 + t * 0.48
            yc = -0.02 * (1.0 - t)
            xc = 0.105 * sgn
            r = 0.068 + 0.024 * t
            ring = []
            for iu in range(n_u):
                ang = 2.0 * math.pi * iu / n_u
                ring.append(Vector((xc + r * 0.96 * math.cos(ang), yc + r * 1.04 * math.sin(ang), z)))
            rings.append(ring)
        loft_rings(bm_ul, rings, close_u=True, cap_bottom=True, cap_top=True)
        ul_obj = create_mesh_object(f"UpperLeg_Mail_{side}", bm_ul, collection, part_tag=f"upperleg_{side}", mat_slot="Armor")
        objs.append(ul_obj)

        # 4b. Poleyn (sculpted knee cop at z = 0.52)
        bm_kn = bmesh.new()
        bmesh.ops.create_uvsphere(bm_kn, u_segments=24 if high_res else 16, v_segments=14 if high_res else 10, radius=0.072)
        for v in bm_kn.verts:
            x_loc = v.co.x * 1.06
            y_loc = v.co.y * 1.12 - (0.022 if v.co.y < 0 else 0.0)
            z_loc = v.co.z * 1.18
            # Lateral fan wing on outer side of knee
            if v.co.x * sgn > 0.02:
                x_loc += 0.018 * sgn
            v.co = Vector((0.105 * sgn + x_loc, -0.022 + y_loc, 0.52 + z_loc))
        kn_obj = create_mesh_object(f"Poleyn_{side}", bm_kn, collection, part_tag=f"poleyn_{side}", mat_slot="Armor")
        objs.append(kn_obj)

        # 4c. Greave (fluted steel shin armor, z = 0.085..0.50)
        bm_gr = bmesh.new()
        rings = []
        n_v = 18 if high_res else 12
        for iv in range(n_v + 1):
            t = iv / n_v
            z = 0.085 + t * 0.415
            yc = -0.02 * t
            xc = 0.102 * sgn
            # Calf swell around t = 0.65, narrow at ankle
            r_x = 0.048 + 0.020 * math.sin(t * math.pi * 0.85) + 0.008 * t
            r_y = 0.052 + 0.022 * math.sin(t * math.pi * 0.85) + 0.008 * t
            ring = []
            for iu in range(n_u):
                ang = 2.0 * math.pi * iu / n_u
                ca, sa = math.cos(ang), math.sin(ang)
                # Sharp vertical shin ridge along front (-Y, sa < 0)
                shin_ridge = 0.010 * (max(0.0, -sa) ** 6)
                flute = (0.0025 * math.cos(ang * 8)) if high_res else 0.0
                ring.append(Vector((xc + (r_x + flute) * ca, yc + (r_y + shin_ridge + flute) * sa, z)))
            rings.append(ring)
        loft_rings(bm_gr, rings, close_u=True, cap_bottom=True, cap_top=True)
        gr_obj = create_mesh_object(f"Greave_{side}", bm_gr, collection, part_tag=f"greave_{side}", mat_slot="Armor")
        objs.append(gr_obj)

        # 4d. Sabaton (articulated armored boot, SOLES STRICTLY AT Z = 0.000!)
        bm_sb = bmesh.new()
        n_len = 18 if high_res else 12
        n_su = 24 if high_res else 16
        # Loft along Y from heel (+0.058) to toe tip (-0.258)
        rings = []
        for iv in range(n_len + 1):
            t = iv / n_len  # 0 = heel (+0.058), 1 = toe tip (-0.258)
            y = 0.058 - t * 0.316
            xc = 0.102 * sgn
            # Width profile: heel 0.044, ball of foot 0.056, rounded toe tip
            if t < 0.12:
                w = 0.046 * math.sin((t / 0.12) * math.pi * 0.5 + 0.25)
            elif t < 0.72:
                w = 0.046 + 0.012 * math.sin(((t - 0.12) / 0.60) * math.pi)
            else:
                u = (t - 0.72) / 0.28
                w = 0.052 * max(0.08, math.cos(u * math.pi * 0.5) ** 0.7)

            # Height profile: ankle 0.108 at t~0.18, sloping down over instep to toe 0.036
            if t < 0.18:
                h = 0.095 + 0.015 * (t / 0.18)
            elif t < 0.78:
                u = (t - 0.18) / 0.60
                h = 0.110 * (1.0 - 0.62 * u) + 0.012 * math.sin(u * math.pi)
            else:
                u = (t - 0.78) / 0.22
                h = 0.046 * max(0.15, math.cos(u * math.pi * 0.5) ** 0.7)

            # Articulated overlapping lame ridges across top of sabaton
            lame_bump = 0.0045 * abs(math.sin(t * math.pi * 5.0)) if (0.25 < t < 0.85) else 0.0

            ring = []
            for iu in range(n_su):
                ang = 2.0 * math.pi * iu / n_su  # 0 = +X, pi/2 = top, 3pi/2 = sole
                ca, sa = math.cos(ang), math.sin(ang)
                x = xc + w * ca
                if sa >= 0:
                    # Arch top of boot
                    z = 0.014 + (h - 0.014 + lame_bump) * (sa ** 0.85)
                else:
                    # Flat sole sitting strictly at z = 0.000
                    z = max(0.0, 0.014 * (1.0 + sa))
                ring.append(Vector((x, y, z)))
            rings.append(ring)

        loft_rings(bm_sb, rings, close_u=True, cap_bottom=True, cap_top=True)
        # Hard clamp: guarantee minimum Z is strictly 0.000
        min_z = min(v.co.z for v in bm_sb.verts)
        for v in bm_sb.verts:
            v.co.z = max(0.0, v.co.z - min_z)
        sb_obj = create_mesh_object(f"Sabaton_{side}", bm_sb, collection, part_tag=f"sabaton_{side}", mat_slot="Armor")
        objs.append(sb_obj)

    return objs


# ==============================================================================
# 5. INNER TORSO / BREASTPLATE UNDER-CORE + FULL BELTED SURCOAT (WITH SPLIT)
# ==============================================================================

def build_torso_and_surcoat(collection, high_res=False):
    objs = []

    # 5a. Dark chainmail/armor inner torso shell (prevents any hollow gap at armholes/split)
    bm_core = bmesh.new()
    n_u = 32 if high_res else 20
    core_prof = [
        (0.88, 0.160, 0.115, 0.115),
        (1.02, 0.150, 0.110, 0.110),
        (1.18, 0.168, 0.125, 0.118),
        (1.36, 0.195, 0.135, 0.125),
        (1.48, 0.170, 0.118, 0.112),
    ]
    c_rings = []
    for z, rx, ry_f, ry_b in core_prof:
        ring = []
        for iu in range(n_u):
            ang = 2.0 * math.pi * iu / n_u
            ca, sa = math.cos(ang), math.sin(ang)
            ring.append(Vector((rx * ca, (ry_f if sa < 0 else ry_b) * sa, z)))
        c_rings.append(ring)
    loft_rings(bm_core, c_rings, close_u=True, cap_bottom=True, cap_top=True)
    core_obj = create_mesh_object("Torso_UnderArmor", bm_core, collection, part_tag="torso_core", mat_slot="Armor")
    objs.append(core_obj)

    # 5b. Full-length Sleeveless Belted Surcoat with Front Split (z = 0.22..1.50)
    # Parameterized around angle theta from -pi/2 (front split right edge) around back to +3*pi/2 (front split left edge)
    # Above waist (z >= 1.05): closed around torso; below waist (z < 1.05): open front split!
    bm_sc = bmesh.new()
    n_u_sc = 72 if high_res else 48
    n_v_sc = 56 if high_res else 36

    # We construct the surcoat as an open wrap from front-left edge (ang_start) around +X, back (+Y), -X, to front-right edge (ang_end)
    # Above waist (z >= 1.05), ang_start and ang_end meet at front centerline (ang = -pi/2), so it is seamless across the chest!
    rings = []
    for iv in range(n_v_sc + 1):
        tv = iv / n_v_sc  # 0 = bottom hem (z=0.21), 1 = collar/shoulder (z=1.495)
        z = 0.21 + tv * 1.285

        # Base cross-section (rx, ry_front, ry_back)
        if z < 1.05:
            # Skirt flares dramatically from waist (z=1.05) to hem (z=0.21)
            u = (1.05 - z) / 0.84  # 0 at waist, 1 at hem
            rx = 0.168 + 0.135 * (u ** 0.85)
            ry_f = 0.130 + 0.088 * (u ** 0.85)
            ry_b = 0.130 + 0.095 * (u ** 0.85)
            # Front split angle widens smoothly below belt
            split_half_ang = 0.035 + 0.34 * (u ** 0.90)
            fold_amp = (0.008 + 0.022 * u) * (1.25 if high_res else 1.0)
        else:
            # Upper torso (waist z=1.05 to shoulders z=1.495)
            u = (z - 1.05) / 0.445  # 0 at waist, 1 at collar
            if u < 0.72:
                # Broadens over armored breastplate
                s = u / 0.72
                rx = 0.168 + 0.044 * math.sin(s * math.pi * 0.65)
                ry_f = 0.130 + 0.030 * math.sin(s * math.pi * 0.75)
                ry_b = 0.130 + 0.018 * math.sin(s * math.pi * 0.75)
            else:
                # Tapers to collar/neck
                s = (u - 0.72) / 0.28
                rx = 0.205 * (1.0 - 0.30 * s)
                ry_f = 0.152 * (1.0 - 0.18 * s)
                ry_b = 0.142 * (1.0 - 0.16 * s)
            split_half_ang = 0.002  # closed across chest
            fold_amp = 0.004 * (1.0 - u)

        # Waist cinch pinch right under belt (z ~ 1.06)
        cinch = 1.0 - 0.075 * math.exp(-((z - 1.06) / 0.045) ** 2)
        rx *= cinch
        ry_f *= cinch
        ry_b *= cinch

        ring = []
        # Sweep from front-right of split (-pi/2 + split) around +X -> +Y (back) -> -X -> (-pi/2 + 2*pi - split)
        ang_start = -math.pi * 0.5 + split_half_ang
        ang_end = 1.5 * math.pi - split_half_ang
        for iu in range(n_u_sc + 1):
            tu = iu / n_u_sc
            ang = ang_start + tu * (ang_end - ang_start)
            ca, sa = math.cos(ang), math.sin(ang)

            # Heavy vertical cloth folds (stronger on skirt, calm on chest so cross reads cleanly!)
            chest_calm = 0.18 if (z > 1.12 and sa < -0.25) else 1.0
            fold = fold_amp * chest_calm * (
                0.60 * math.sin(ang * 7.0 + 0.4) +
                0.30 * math.sin(ang * 13.0 - 0.7) +
                0.15 * math.cos(ang * 21.0)
            )
            # Subtle V-scalloped hem points at bottom like concept
            z_hem_mod = 0.0
            if tv < 0.10:
                hem_w = 1.0 - tv / 0.10
                z_hem_mod = -0.025 * hem_w * abs(math.sin(ang * 2.0))

            # Armhole cutaway on sides near shoulders (z > 1.34, |ca| > 0.75)
            x_base = (rx + fold) * ca
            y_base = ((ry_f if sa < 0 else ry_b) + fold) * sa
            if z > 1.33 and abs(ca) > 0.72:
                # Tuck slightly inward under pauldrons
                tuck = ((z - 1.33) / 0.165) * ((abs(ca) - 0.72) / 0.28)
                x_base *= (1.0 - 0.16 * tuck)

            ring.append(Vector((x_base, y_base, z + z_hem_mod)))
        rings.append(ring)

    loft_rings(bm_sc, rings, close_u=False, cap_bottom=False, cap_top=False)
    surcoat = create_mesh_object("Surcoat", bm_sc, collection, part_tag="surcoat", mat_slot="Cloth")
    solid = surcoat.modifiers.new("Solidify", 'SOLIDIFY')
    solid.thickness = 0.006
    solid.offset = -1.0
    apply_all_modifiers(surcoat)
    objs.append(surcoat)

    return objs


# ==============================================================================
# 6. LONG BACK CLOAK (WITH LARGE JERUSALEM CROSS ON BACK)
# ==============================================================================

def build_cloak(collection, high_res=False):
    bm = bmesh.new()
    n_u = 48 if high_res else 32
    n_v = 44 if high_res else 28

    rings = []
    for iv in range(n_v + 1):
        tv = iv / n_v  # 0 = bottom hem (z=0.14), 1 = shoulders/collar (z=1.485)
        z = 0.14 + tv * 1.345
        u_down = 1.0 - tv  # 0 at shoulders, 1 at hem

        # Width flares from 0.22 m half-width at shoulders to 0.42 m at hem
        half_w = 0.205 + 0.215 * (u_down ** 0.85)
        # Depth curve: starts behind shoulders (y=+0.125), sweeps out over back to y=+0.265 at hem
        y_center = 0.135 + 0.125 * (u_down ** 0.82)
        # Wrap curvature around shoulders at top, flatter wide drape at bottom
        wrap_depth = 0.055 * (1.0 - 0.55 * u_down)

        ring = []
        for iu in range(n_u + 1):
            tu = iu / n_u  # 0 = right edge (-X), 0.5 = center (0), 1 = left edge (+X)
            s = (tu - 0.5) * 2.0  # -1 to +1
            x = half_w * s
            # Gentle convex curve so edges wrap slightly forward
            y = y_center - wrap_depth * (s * s)

            # Heavy vertical cloak folds (calmer across upper-mid cross area so cross reads cleanly!)
            cross_zone = math.exp(-((z - 1.06) / 0.24) ** 2) * math.exp(-(s / 0.55) ** 2)
            fold_scale = (0.006 + 0.024 * u_down) * (1.0 - 0.55 * cross_zone)
            fold = fold_scale * (
                0.65 * math.cos(s * math.pi * 3.5) +
                0.25 * math.sin(s * math.pi * 7.0) +
                0.10 * math.cos(s * math.pi * 11.0)
            )
            y += fold

            # Slight swallowtail/arched hem at very bottom
            z_mod = 0.0
            if tv < 0.08:
                z_mod = 0.022 * (1.0 - tv / 0.08) * (s * s)

            ring.append(Vector((x, y, z + z_mod)))
        rings.append(ring)

    loft_rings(bm, rings, close_u=False, cap_bottom=False, cap_top=False)
    cloak = create_mesh_object("Cloak", bm, collection, part_tag="cloak", mat_slot="Cloth")
    solid = cloak.modifiers.new("Solidify", 'SOLIDIFY')
    solid.thickness = 0.006
    solid.offset = 1.0
    apply_all_modifiers(cloak)
    return [cloak]


# ==============================================================================
# 7. LEATHER BELT, BUCKLE & HANGING STRAP
# ==============================================================================

def build_belt(collection, high_res=False):
    objs = []
    n_u = 48 if high_res else 32

    # 7a. Main leather waist belt (z = 1.035..1.090)
    bm = bmesh.new()
    rings = []
    z_vals = [1.032, 1.040, 1.060, 1.080, 1.088]
    r_bulge = [0.985, 1.005, 1.012, 1.005, 0.985]
    for z, rb in zip(z_vals, r_bulge):
        ring = []
        for iu in range(n_u):
            ang = 2.0 * math.pi * iu / n_u
            ca, sa = math.cos(ang), math.sin(ang)
            rx = 0.168 * rb
            ry = 0.132 * rb
            ring.append(Vector((rx * ca, ry * sa, z)))
        rings.append(ring)
    loft_rings(bm, rings, close_u=True, cap_bottom=True, cap_top=True)
    belt = create_mesh_object("Belt_Main", bm, collection, part_tag="belt", mat_slot="Leather")
    solid = belt.modifiers.new("Solidify", 'SOLIDIFY')
    solid.thickness = 0.012
    solid.offset = 1.0
    apply_all_modifiers(belt)
    objs.append(belt)

    # 7b. Brass/Gold Rectangular Buckle at front center (x=0, y=-0.145, z=1.060)
    bm_bk = bmesh.new()
    # Frame built from 4 beveled bars + center prong
    bar_specs = [
        ((0.0, -0.146, 1.091), (0.042, 0.009, 0.008)),  # top bar
        ((0.0, -0.146, 1.029), (0.042, 0.009, 0.008)),  # bottom bar
        ((-0.036, -0.146, 1.060), (0.008, 0.009, 0.036)),  # right bar
        ((0.036, -0.146, 1.060), (0.008, 0.009, 0.036)),   # left bar
        ((0.0, -0.149, 1.060), (0.004, 0.005, 0.032)),     # center pin
        ((0.056, -0.138, 1.060), (0.010, 0.014, 0.034)),   # keeper loop
    ]
    for loc, scale in bar_specs:
        ret = bmesh.ops.create_cube(bm_bk, size=2.0)
        for v in ret["verts"]:
            v.co = Vector((v.co.x * scale[0] + loc[0], v.co.y * scale[1] + loc[1], v.co.z * scale[2] + loc[2]))
    buckle = create_mesh_object("Belt_Buckle", bm_bk, collection, part_tag="belt_buckle", mat_slot="Leather")
    if high_res:
        add_bevel_and_subsurf(buckle, bevel_width=0.002, bevel_segs=2, subsurf_levels=0, high_res=True)
        apply_all_modifiers(buckle)
    objs.append(buckle)

    # 7c. Hanging leather belt strap (paladin's left = +X, viewer's right in concept)
    bm_st = bmesh.new()
    n_sv = 16 if high_res else 10
    rings = []
    for iv in range(n_sv + 1):
        t = iv / n_sv  # 0 = belt (z=1.045), 1 = tip (z=0.62)
        z = 1.045 - t * 0.425
        # Hangs from x=+0.058 at belt, drifts subtly outward to +0.085 following surcoat flare
        xc = 0.058 + 0.028 * t
        yc = -0.148 - 0.045 * (t ** 0.9)
        hw = 0.022 * (1.0 - 0.15 * max(0.0, (t - 0.85) / 0.15))
        thick = 0.006
        # Rectangular cross-section
        ring = [
            Vector((xc - hw, yc - thick, z)),
            Vector((xc + hw, yc - thick, z)),
            Vector((xc + hw, yc + thick, z)),
            Vector((xc - hw, yc + thick, z)),
        ]
        rings.append(ring)
    loft_rings(bm_st, rings, close_u=True, cap_bottom=True, cap_top=True)
    strap = create_mesh_object("Belt_Strap", bm_st, collection, part_tag="belt_strap", mat_slot="Leather")
    if high_res:
        add_bevel_and_subsurf(strap, bevel_width=0.0015, bevel_segs=2, subsurf_levels=0, high_res=True)
        apply_all_modifiers(strap)
    objs.append(strap)

    return objs


# ==============================================================================
# 8. HIGH-RES PHYSICAL RELIEF DETAILS (JERUSALEM CROSSES + TRIM) FOR NORMAL BAKE
# ==============================================================================

def create_jerusalem_cross_mesh(name, center, normal_dir, size, depth, collection):
    """Build a 3D embossed Jerusalem cross (Cross Potent + 4 quadrant Greek crosses)
    oriented on a plane for high-res normal/AO baking onto the cloth."""
    bm = bmesh.new()
    s = size * 0.5  # half-extent

    def add_box(cx, cz, hx, hz):
        ret = bmesh.ops.create_cube(bm, size=2.0)
        for v in ret["verts"]:
            # Local: X = horizontal, Y = thickness along normal, Z = vertical
            lx = cx + v.co.x * hx
            ly = v.co.y * (depth * 0.5)
            lz = cz + v.co.z * hz
            if normal_dir < 0:  # front (-Y)
                v.co = Vector((center[0] + lx, center[1] - ly, center[2] + lz))
            else:  # back (+Y)
                v.co = Vector((center[0] + lx, center[1] + ly, center[2] + lz))

    # Central Cross Potent
    arm_w = s * 0.14
    bar_w = s * 0.36
    bar_t = s * 0.10
    add_box(0.0, 0.0, arm_w, s * 0.92)   # vertical shaft
    add_box(0.0, 0.0, s * 0.92, arm_w)   # horizontal shaft
    # 4 potent end-bars (serifs)
    add_box(0.0,  s * 0.92, bar_w, bar_t)
    add_box(0.0, -s * 0.92, bar_w, bar_t)
    add_box( s * 0.92, 0.0, bar_t, bar_w)
    add_box(-s * 0.92, 0.0, bar_t, bar_w)

    # 4 smaller Greek crosses in the quadrants
    q_off = s * 0.52
    q_len = s * 0.22
    q_w = s * 0.065
    for sx in (-1.0, 1.0):
        for sz in (-1.0, 1.0):
            add_box(sx * q_off, sz * q_off, q_w, q_len)
            add_box(sx * q_off, sz * q_off, q_len, q_w)

    obj = create_mesh_object(name, bm, collection, part_tag="cross_relief", mat_slot="Cloth")
    add_bevel_and_subsurf(obj, bevel_width=depth * 0.22, bevel_segs=2, subsurf_levels=0, high_res=True)
    apply_all_modifiers(obj)
    return obj


# ==============================================================================
# MASTER BUILD ENTRYPOINT
# ==============================================================================

def build_all_parts(collection, high_res=False):
    parts = []
    parts.extend(build_helm(collection, high_res=high_res))
    parts.extend(build_pauldrons(collection, high_res=high_res))
    parts.extend(build_arms_and_gauntlets(collection, high_res=high_res))
    parts.extend(build_legs_and_boots(collection, high_res=high_res))
    parts.extend(build_torso_and_surcoat(collection, high_res=high_res))
    parts.extend(build_cloak(collection, high_res=high_res))
    parts.extend(build_belt(collection, high_res=high_res))

    if high_res:
        # Add physical 3D relief for the front chest cross and back cloak cross
        # (sits right on the cloth surface so Cycles normal bake captures crisp embroidered relief)
        parts.append(create_jerusalem_cross_mesh(
            "High_Cross_Front", center=(0.0, -0.156, 1.30), normal_dir=-1, size=0.19, depth=0.006, collection=collection
        ))
        parts.append(create_jerusalem_cross_mesh(
            "High_Cross_Back", center=(0.0, 0.196, 1.08), normal_dir=1, size=0.38, depth=0.007, collection=collection
        ))

    return parts
