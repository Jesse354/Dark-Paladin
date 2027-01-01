"""
postprocess_textures.py
1. Procedurally renders razor-sharp gold Jerusalem Crosses (front surcoat chest + large back cloak)
   and ornate gold embroidered filigree borders onto the baked Cloth textures (Albedo, Normal, Metallic, Smoothness).
2. Packs all 3 material sets (Armor, Cloth, Leather) into Unity URP/HDRP-ready 2048x2048 PNGs:
   - Paladin_<Set>_Albedo.png   (RGB)
   - Paladin_<Set>_Normal.png   (RGB, OpenGL +Y)
   - Paladin_<Set>_MaskMap.png  (RGBA: R=Metallic, G=AO, B=Emission, A=Smoothness)

Run: python3 postprocess_textures.py
"""

import os
import math
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = os.path.join(HERE, "textures", "_raw")
OUT = os.path.join(HERE, "textures")
SIZE = 2048


def load_rgb(path):
    return np.asarray(Image.open(path).convert("RGB"), dtype=np.float32) / 255.0


def load_gray(path):
    return np.asarray(Image.open(path).convert("L"), dtype=np.float32) / 255.0


def draw_jerusalem_cross_mask(U, V, u0, v0, du, dv):
    """Returns (fill_mask, border_mask, height_map) in [0,1] for an ornate Jerusalem Cross
    (Cross Potent + 4 quadrant Greek crosses) centered at (u0, v0) with half-extents (du, dv)."""
    nx = (U - u0) / du  # [-1, 1] inside cross bounding box
    ny = (V - v0) / dv

    def box_sdf(cx, cy, hx, hy):
        dx = np.abs(nx - cx) - hx
        dy = np.abs(ny - cy) - hy
        return np.maximum(dx, dy)

    # Central Cross Potent
    arm_w = 0.125
    bar_w = 0.34
    bar_t = 0.088
    end = 0.88

    d = box_sdf(0.0, 0.0, arm_w, end)
    d = np.minimum(d, box_sdf(0.0, 0.0, end, arm_w))
    # 4 potent serifs
    d = np.minimum(d, box_sdf(0.0,  end, bar_w, bar_t))
    d = np.minimum(d, box_sdf(0.0, -end, bar_w, bar_t))
    d = np.minimum(d, box_sdf( end, 0.0, bar_t, bar_w))
    d = np.minimum(d, box_sdf(-end, 0.0, bar_t, bar_w))

    # 4 smaller Greek crosses in the quadrants
    q = 0.50
    q_len = 0.21
    q_w = 0.062
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            d = np.minimum(d, box_sdf(sx * q, sy * q, q_w, q_len))
            d = np.minimum(d, box_sdf(sx * q, sy * q, q_len, q_w))

    # Smooth anti-aliased masks from SDF
    fill = np.clip((0.008 - d) / 0.016, 0.0, 1.0)
    # Dark-gold recessed outline border right along edge
    outline = np.clip(1.0 - np.abs(d + 0.018) / 0.022, 0.0, 1.0) * fill
    # Inner raised highlight ridge
    inner = np.clip((-0.032 - d) / 0.025, 0.0, 1.0)
    height = fill * (0.55 + 0.45 * inner)
    return fill, outline, height


def draw_cloth_embroidery(albedo, normal, metallic, roughness, ao):
    """Overlay crisp gold Jerusalem Crosses and ornate filigree hem/split borders on Paladin_Cloth."""
    # Build UV coordinate grids (u left->right [0..1], v bottom->top [0..1])
    u_lin = np.linspace(0.0, 1.0, SIZE, dtype=np.float32)
    v_lin = np.linspace(1.0, 0.0, SIZE, dtype=np.float32)  # row 0 = top (v=1)
    U, V = np.meshgrid(u_lin, v_lin)

    # 1. Front Surcoat Chest Jerusalem Cross (EXACTLY ONE on front, centered at u=0.250, v=0.825)
    f_fill, f_out, f_h = draw_jerusalem_cross_mask(U, V, u0=0.250, v0=0.825, du=0.045, dv=0.074)

    # 2. Back Cloak LARGE Jerusalem Cross (centered on outer back at u=0.7575, v=0.680)
    b_fill, b_out, b_h = draw_jerusalem_cross_mask(U, V, u0=0.7575, v0=0.680, du=0.100, dv=0.148)
    # Clip strictly to outer cloak UV island (u >= 0.545)
    b_mask_island = (U >= 0.545).astype(np.float32)
    b_fill *= b_mask_island
    b_out *= b_mask_island
    b_h *= b_mask_island

    # 3. Ornate gold filigree bottom hem border (Surcoat u in [0.02, 0.48], Cloak u in [0.545, 0.97])
    in_surcoat = ((U >= 0.020) & (U <= 0.480)).astype(np.float32)
    in_cloak_outer = ((U >= 0.545) & (U <= 0.975)).astype(np.float32)

    # Surcoat hem band (v in [0.055, 0.118])
    sc_hem_band = ((V >= 0.055) & (V <= 0.118)).astype(np.float32) * in_surcoat
    # Double border lines + ornate sinusoidal scroll filigree inside the hem band
    sc_line1 = np.clip(1.0 - np.abs(V - 0.062) / 0.004, 0.0, 1.0) * in_surcoat
    sc_line2 = np.clip(1.0 - np.abs(V - 0.112) / 0.004, 0.0, 1.0) * in_surcoat
    # Scrollwork wave inside [0.066, 0.108]
    v_mid_sc = (V - 0.087) / 0.018
    scroll_sc = (
        np.clip(1.0 - np.abs(v_mid_sc - 0.65 * np.sin(U * 2.0 * math.pi * 28.0)) / 0.24, 0.0, 1.0) +
        np.clip(1.0 - np.abs(v_mid_sc + 0.65 * np.sin(U * 2.0 * math.pi * 28.0 + 1.2)) / 0.24, 0.0, 1.0)
    )
    scroll_sc = np.clip(scroll_sc, 0.0, 1.0) * sc_hem_band

    # Cloak hem band (v in [0.048, 0.112])
    cl_hem_band = ((V >= 0.048) & (V <= 0.112)).astype(np.float32) * in_cloak_outer
    cl_line1 = np.clip(1.0 - np.abs(V - 0.055) / 0.004, 0.0, 1.0) * in_cloak_outer
    cl_line2 = np.clip(1.0 - np.abs(V - 0.106) / 0.004, 0.0, 1.0) * in_cloak_outer
    v_mid_cl = (V - 0.080) / 0.018
    scroll_cl = (
        np.clip(1.0 - np.abs(v_mid_cl - 0.65 * np.sin(U * 2.0 * math.pi * 24.0)) / 0.24, 0.0, 1.0) +
        np.clip(1.0 - np.abs(v_mid_cl + 0.65 * np.sin(U * 2.0 * math.pi * 24.0 + 1.2)) / 0.24, 0.0, 1.0)
    )
    scroll_cl = np.clip(scroll_cl, 0.0, 1.0) * cl_hem_band

    # 4. Surcoat front split gold trim edges (below waist v < 0.655)
    # split_half_ang(z) = 0.035 + 0.34 * ((1.05 - z)/0.84)^0.9
    z_sc = 0.18 + ((V - 0.03) / 0.94) * 1.32
    u_below = np.clip((1.05 - z_sc) / 0.84, 0.0, 1.0)
    split_ang = 0.035 + 0.34 * (u_below ** 0.90)
    split_du = (split_ang / math.pi) * 0.225
    dist_split = np.abs(np.abs(U - 0.250) - (split_du + 0.007))
    split_trim = np.clip(1.0 - dist_split / 0.0055, 0.0, 1.0) * ((V >= 0.055) & (V <= 0.648)).astype(np.float32) * in_surcoat

    # 5. Surcoat collar gold trim (near top v ~ 0.945)
    collar_trim = np.clip(1.0 - np.abs(V - 0.945) / 0.006, 0.0, 1.0) * in_surcoat

    # Combine all gold embroidery masks
    cross_fill = np.clip(f_fill + b_fill, 0.0, 1.0)
    cross_out = np.clip(f_out + b_out, 0.0, 1.0)
    trim_mask = np.clip(sc_line1 + sc_line2 + scroll_sc + cl_line1 + cl_line2 + scroll_cl + split_trim + collar_trim, 0.0, 1.0)
    gold_mask = np.clip(cross_fill + trim_mask, 0.0, 1.0)
    gold_height = np.clip(f_h + b_h + 0.65 * trim_mask, 0.0, 1.0)

    # Rich antique gold thread color with subtle embroidery stitch shimmer
    stitch = 0.92 + 0.08 * np.sin((U + V) * 2.0 * math.pi * 240.0)
    gold_bright = np.array([0.78, 0.59, 0.21], dtype=np.float32)
    gold_dark = np.array([0.36, 0.24, 0.07], dtype=np.float32)

    gold_rgb = gold_bright[None, None, :] * stitch[:, :, None]
    # Darken outline border of crosses for crisp heraldic readability
    gold_rgb = gold_rgb * (1.0 - 0.72 * cross_out[:, :, None]) + gold_dark[None, None, :] * (0.72 * cross_out[:, :, None])

    albedo_out = albedo * (1.0 - gold_mask[:, :, None]) + gold_rgb * gold_mask[:, :, None]
    metallic_out = np.clip(metallic * (1.0 - gold_mask) + 0.85 * gold_mask, 0.0, 1.0)
    roughness_out = np.clip(roughness * (1.0 - gold_mask) + 0.34 * gold_mask, 0.0, 1.0)
    ao_out = np.clip(ao * (1.0 - 0.15 * cross_out), 0.0, 1.0)

    # Embossed height -> tangent-space normal perturbation (OpenGL +Y)
    gy, gx = np.gradient(gold_height)
    strength = 1.6
    # Unpack existing normal from [0,1] -> [-1,1]
    n_vec = normal * 2.0 - 1.0
    n_vec[:, :, 0] -= gx * strength
    n_vec[:, :, 1] += gy * strength  # +Y up in OpenGL (row increases downward, so +gy = +Y!)
    norm_len = np.sqrt(np.sum(n_vec * n_vec, axis=2, keepdims=True)) + 1e-6
    n_vec /= norm_len
    normal_out = np.clip(n_vec * 0.5 + 0.5, 0.0, 1.0)

    return albedo_out, normal_out, metallic_out, roughness_out, ao_out


def save_rgb(arr, path):
    u8 = np.clip(np.round(arr * 255.0), 0, 255).astype(np.uint8)
    Image.fromarray(u8, mode="RGB").save(path, optimize=True)


def save_rgba(arr, path):
    u8 = np.clip(np.round(arr * 255.0), 0, 255).astype(np.uint8)
    Image.fromarray(u8, mode="RGBA").save(path, optimize=True)


def main():
    total_bytes = 0
    for slot in ("Armor", "Cloth", "Leather"):
        albedo = load_rgb(os.path.join(RAW, f"{slot}_Albedo.png"))
        normal = load_rgb(os.path.join(RAW, f"{slot}_Normal.png"))
        ao = load_gray(os.path.join(RAW, f"{slot}_AO.png"))
        metallic = load_gray(os.path.join(RAW, f"{slot}_Metallic.png"))
        roughness = load_gray(os.path.join(RAW, f"{slot}_Roughness.png"))
        emission = load_gray(os.path.join(RAW, f"{slot}_Emission.png"))

        if slot == "Cloth":
            albedo, normal, metallic, roughness, ao = draw_cloth_embroidery(
                albedo, normal, metallic, roughness, ao
            )
            emission = np.zeros_like(emission)

        # Unity URP/HDRP MaskMap: R=Metallic, G=AO, B=Emission mask, A=Smoothness (1 - Roughness)
        smoothness = np.clip(1.0 - roughness, 0.0, 1.0)
        maskmap = np.stack([metallic, ao, emission, smoothness], axis=2)

        p_alb = os.path.join(OUT, f"Paladin_{slot}_Albedo.png")
        p_nrm = os.path.join(OUT, f"Paladin_{slot}_Normal.png")
        p_msk = os.path.join(OUT, f"Paladin_{slot}_MaskMap.png")

        save_rgb(albedo, p_alb)
        save_rgb(normal, p_nrm)
        save_rgba(maskmap, p_msk)

        for p in (p_alb, p_nrm, p_msk):
            sz = os.path.getsize(p)
            total_bytes += sz
            print(f"  {os.path.basename(p)}: {sz/1024:.1f} KB")

        if slot == "Armor":
            em_px = int(np.sum(emission > 0.5))
            print(f"    (Armor visor emission pixels > 0.5: {em_px:,})")

    print(f"=== PACKED 9 TEXTURES TOTAL: {total_bytes / (1024*1024):.2f} MB ===")


if __name__ == "__main__":
    main()
