# Dark Paladin — offline Humanoid rig check

**No live Unity import was done.** This report is based on the raw binary FBX and, when available, a read-only Blender cross-check. Unity coordinates below are predictions.

- Generated: 2026-12-31T23:21:06-07:00
- FBX: `/workspace/dark-paladin/art/rig/Humanoid_Rig_draft_v001.fbx`
- Blender source: `/workspace/dark-paladin/art/rig/Humanoid_Rig_draft_v001.blend`
- FBX SHA-256: `fb4f80f5f4ddc5c5aea2fec7c7ad673a4354c27698db9fd74621459f46aa2197`
- Creator: Blender (stable FBX IO) - 4.2.3 LTS - 5.12.4; binary FBX version 7400.
- Bones: 66 total; 53 intended Humanoid mappings; 13 helpers.
- Unity Editor detection: No Unity Editor found.
- Results: **26 PASS, 0 FAIL, 2 UNVERIFIED**.

The rig is still a draft placeholder. Its low-poly proxy body and this check do not constitute Jesse's approval of final art.

## Checks

| Status | Check | Evidence |
|---|---|---|
| PASS | Binary FBX parsing and unique bone names | Parsed FBX 7400: 68 model nodes, 66 LimbNode bones. |
| PASS | 15 required Humanoid bones | Found 15/15 required bones. |
| PASS | Optional Humanoid bones | Found 38/40 optional bones. Absent: LeftEye, RightEye. Eyes and the other optional bones are not required for a valid Humanoid avatar. |
| PASS | Humanoid parent chains and single Root | Checked nearest mapped Humanoid ancestor for every mapped bone. Root bones: Root. |
| PASS | Helper bones remain outside Humanoid chains | 13 helper bones: Root, Hand_Prop_L, Hand_Prop_R, Spine_Back_Prop, Cloak_01, Cloak_02, Cloak_03, Hip_L_Prop, Hip_R_Prop, Tabard_F_01, Tabard_F_02, Tabard_B_01, Tabard_B_02. Leaf-bone naming matches: none. All detected helpers branch away from the mapped chains. |
| PASS | Skin weights and bind pose consistency | 66 skin clusters, 1 saved pose(s). Max bind-position difference 0.000001 m; max linear-transform difference 0.000001. Max influences 1; unweighted vertices 0. |
| PASS | Root bone does not deform the mesh | Root has 0 nonzero FBX skin weights. Weighted helpers: none. Root has 1 direct child object(s). Unity's mapper can promote a weighted or branching ancestor above Hips into the Hips slot, so Root must remain unweighted. |
| PASS | Weapon socket helpers carry no skin weights | Checked exported weights of helper bones containing 'Prop'. |
| PASS | Raw FBX agrees with Blender reimport | Blender 4.2.3 LTS. Maximum position difference 0.000003 m; maximum axis difference 0.0014 degrees. |
| PASS | Source .blend matches FBX and is in rest pose | Maximum position difference 0.000001 m; maximum axis difference 0.0001 degrees. Source units: METRIC, scale 1.0. Actions: none. Constrained bones: none. |
| PASS | Independent bone-direction comparison in Blender space | Compared 66 source head-to-tail vectors with the reimported FBX directly in Blender, without Unity conversion. Maximum difference 0.0009 degrees; 41 connected joint directions differ by at most 0.0009 degrees. Maximum Blender X/Y/Z axis differences: 0.0013 / 0.0009 / 0.0014 degrees. |
| PASS | Uniform, positive unit-scale transforms | Checked all 68 FBX model nodes. World singular-value scale range 0.99999958 to 1.00002068; non-uniformity tolerance 0.0001, unit-scale tolerance 0.001. |
| PASS | Source meters and FBX unit metadata | UnitScaleFactor = 100, meaning 1 m per FBX unit (FBX metadata is relative to centimeters). |
| PASS | Character height and floor placement | Target 1.850 m ± 0.010 m. mesh_min_y = -0.0075 m, mesh_max_y = 1.8500 m, mesh_extent = 1.8575 m, source_head_tail_y = 1.8500 m, hips_y = 1.0000 m, head_joint_y = 1.6000 m |
| PASS | Nonzero bone lengths | 66 source bones checked, including terminal bones; minimum source length 0.0190 m. FBX parent-child joint distances also checked. |
| PASS | FBX global axis convention | Team convention: Up +Y, Front +Z, Coord +X. Actual: UpAxis=1, UpAxisSign=1, FrontAxis=2, FrontAxisSign=1, CoordAxis=0, CoordAxisSign=1 |
| PASS | Predicted Unity facing and left/right sides | Predicted body forward (0.0000, 0.0000, 1.0000); deviation from +Z 0.000°. Conversion applied to FBX coordinates: X negated for left-handed Unity coordinates. |
| PASS | T-pose arm angles | Angles measured between exported joint positions; see T-pose table. |
| PASS | Palms face downward | Derived from wrist, index and little-finger positions. Left dorsal differs from +Y by 0.000°; Right dorsal differs from +Y by 0.000° |
| PASS | Left/right joint symmetry | Maximum mirrored joint-position difference 0.000002 m (tolerance 0.001 m). |
| PASS | Bone orientation and left/right roll consistency | Local +Y alignment, team roll convention and mirrored frames checked. Large relative roll changes between mapped bones: Head -> Jaw (-180.0°), Hips -> UpperLeg_L (180.0°). These occur where a bone changes direction and are consistent with the authored roll convention; they are not by themselves deformation errors. |
| PASS | Descriptive names and left/right tokens | 46 paired mapped bones match the side-detection expressions in Unity 6000.2.10f1 AvatarAutoMapper. This checks name tokens only; a successful live auto-map is not implied. |
| PASS | Hips ancestor promotion risk | Estimated ancestors Unity would promote over Hips: none. Root is estimated as not an active skin bone. |
| PASS | Exported animation curves | No animation stacks or curves are embedded. The file contains a static rest pose. |
| PASS | Offline execution of Unity reference automapper | 53/53 expected mappings agree with the unmodified Unity 6000.2.10f1 AvatarAutoMapper.cs compiled against minimal offline stubs. Source SHA-256 52a27c9fea366f4002a8b89a72a89deac771c04c8f912d375cf110bfa4e08833. |
| UNVERIFIED | Live Unity Humanoid auto-mapping | No live Unity import was done. Confirm every Body, Head and Hand slot in Rig > Configure. |
| UNVERIFIED | Live Unity scale, facing, deformation and root motion | Requires the Unity 6000.2 Editor and actual animation clips. |
| PASS | Input art files unchanged | SHA-256 comparison across 62 input files. |

## Fixes for Epsilon

No rig or export change is required. Keep the current bone names, including the `_L` and `_R` suffixes, the hierarchy, and the export settings.

1. Documentation only: correct the roll description in `RIG_SPEC.md`. The left legs' local +Z points forward; the right legs are rolled 180° to mirror them. The existing bone rolls do not need to change.

## FBX global settings

| Setting | Value | Meaning |
|---|---:|---|
| UpAxis | 1 | +Y |
| UpAxisSign | 1 |  |
| FrontAxis | 2 | +Z |
| FrontAxisSign | 1 |  |
| CoordAxis | 0 | +X |
| CoordAxisSign | 1 |  |
| OriginalUpAxis | -1 |  |
| OriginalUpAxisSign | 1 |  |
| UnitScaleFactor | 100.0 | Relative to centimeters; 1 m per file unit |
| OriginalUnitScaleFactor | 100.0 |  |
| DefaultCamera | Producer Perspective |  |
| TimeMode | 11 |  |
| TimeSpanStart | 0 |  |
| TimeSpanStop | 46186158000 |  |
| CustomFrameRate | 24.0 |  |

UnitScaleFactor 100 is correct for this export convention. Blender stores one FBX unit as 100 centimeters, while the raw coordinates remain in meters and object scales stay at 1. Unity's Convert Units reads the file units. It corresponds to `ModelImporter.useFileScale`; the resulting multiplier is exposed by `ModelImporter.fileScale`.

## Non-bone objects

| Object | Type | Parent | Local translation (FBX) | Local rotation (degrees) | Local scale | World position (predicted Unity, m) |
|---|---|---|---|---|---|---|
| Humanoid_Rig | Null | — | (0.0000, 0.0000, 0.0000) | (-90.000, 0.000, 0.000) | (1.0000, 1.0000, 1.0000) | (0.0000, 0.0000, 0.0000) |
| PLACEHOLDER_ProxyBody | Mesh | — | (0.0000, 0.0000, 0.0000) | (-90.000, 0.000, 0.000) | (1.0000, 1.0000, 1.0000) | (0.0000, 0.0000, 0.0000) |

## Measurements

- mesh_min_y: -0.0075 m
- mesh_max_y: 1.8500 m
- mesh_extent: 1.8575 m
- source_head_tail_y: 1.8500 m
- hips_y: 1.0000 m
- head_joint_y: 1.6000 m
- Mesh `PLACEHOLDER_ProxyBody`: 848 vertices; predicted Unity bounds (-0.9510, -0.0075, -0.1484) to (0.9510, 1.8500, 0.2512) m.

### T-pose

| Segment | Deviation from outward horizontal | Elevation | Forward angle | Length | Tolerance |
|---|---:|---:|---:|---:|---:|
| LeftShoulder -> LeftUpperArm | 6.235° | 5.185° | -3.454° | 0.1660 m | 20.0° |
| LeftUpperArm -> LeftLowerArm | 3.931° | -0.953° | -3.814° | 0.3007 m | 5.0° |
| LeftLowerArm -> LeftHand | 4.534° | -1.098° | 4.398° | 0.2608 m | 5.0° |
| LeftUpperArm -> LeftHand | 1.023° | -1.023° | -0.000° | 0.5601 m | 5.0° |
| LeftHand -> LeftMiddleProximal | 6.277° | 0.000° | 6.277° | 0.1006 m | 10.0° |
| RightShoulder -> RightUpperArm | 6.235° | 5.185° | -3.454° | 0.1660 m | 20.0° |
| RightUpperArm -> RightLowerArm | 3.931° | -0.953° | -3.813° | 0.3007 m | 5.0° |
| RightLowerArm -> RightHand | 4.534° | -1.099° | 4.398° | 0.2608 m | 5.0° |
| RightUpperArm -> RightHand | 1.023° | -1.023° | 0.000° | 0.5601 m | 5.0° |
| RightHand -> RightMiddleProximal | 6.277° | -0.000° | 6.277° | 0.1006 m | 10.0° |

- Left hand dorsal: (0.000, 1.000, 0.000), 0.000° from +Y.
- Right hand dorsal: (0.000, 1.000, 0.000), 0.000° from +Y.
- Joint bends: Left elbow 8.213°; Left knee 5.266°; Right elbow 8.213°; Right knee 5.266°.
- Arm tolerances follow the shoulder, upper-arm, forearm and hand values in Unity 6000.2.10f1 [AvatarSetupTool.cs](https://github.com/Unity-Technologies/UnityCsReference/blob/6000.2.10f1/Editor/Mono/Inspector/Avatar/AvatarSetupTool.cs) (5° for upper and lower arms; 20° for shoulders).

### Facing and coordinate conversion

- body_forward_unity: (0.0000, 0.0000, 1.0000)
- body_forward_angle_to_plus_z_deg: 0.0000
- body_up_angle_to_plus_y_deg: 1.9091
- Left_toe_angle_to_plus_z_deg: 0.0000
- Right_toe_angle_to_plus_z_deg: 0.0000
- jaw_offset_from_head_unity: (0.0000, 0.1000, 0.0100)
- root_local_y_unity: (0.0000, 0.0000, 1.0000)

For the team's -Z Forward / Y Up export, the standard coordinate conversion is:

```text
Blender (x, y, z) -> FBX (x, z, -y) -> Unity (-x, z, -y)
Blender forward -Y -> FBX +Z -> Unity +Z
Blender up +Z      -> FBX +Y -> Unity +Y
Blender left +X    -> FBX +X -> Unity -X
```

The X sign change converts right-handed coordinates into Unity's left-handed system. Unity's [mapper source](https://github.com/Unity-Technologies/UnityCsReference/blob/6000.2.10f1/Editor/Mono/Inspector/Avatar/AvatarAutoMapper.cs) independently defines the character's right as `Vector3.right` and its left as negative X, and [AvatarSetupTool.cs](https://github.com/Unity-Technologies/UnityCsReference/blob/6000.2.10f1/Editor/Mono/Inspector/Avatar/AvatarSetupTool.cs) computes forward from the cross product of right and up. The FBX FrontAxis field describes the file's coordinate system; the toe and body measurements establish where the character itself points.

## Notes

- **Eyes:** LeftEye and RightEye are absent. Both are optional, so there is no need to add them.
- **Soles:** The proxy mesh extends 7.5 mm below the floor (Y = -0.0075 m). Its top is 1.8500 m high. The offset is within the checker's 20 mm floor tolerance. When creating the final mesh, align the soles with Y = 0 and verify foot placement in Unity.
- **Root:** Root must remain unweighted in this rig and in every future character mesh. Unity's auto-mapper can promote a weighted ancestor of Hips into the Hips slot.

## Orientation verification

The source bone directions and the reimported FBX were compared directly in Blender space, using each bone's tail minus its head. This comparison does not use the Unity conversion.

- Bones compared: 66.
- Maximum head-to-tail direction difference: 0.0009°.
- Maximum difference across 41 connected parent-child joint directions: 0.0009°.
- Local X: direct Blender difference at most 0.0013°; comparing against the conjugated Unity transform basis gives at most 180.0000°, with 66 bone(s) reversed.
- Local Y: direct Blender difference at most 0.0009°; comparing against the conjugated Unity transform basis gives at most 0.0001°, with 0 bone(s) reversed.
- Local Z: direct Blender difference at most 0.0014°; comparing against the conjugated Unity transform basis gives at most 0.0001°, with 0 bone(s) reversed.

Unity-style coordinate conversion preserves the determinant by changing both the world and local bases of the transform. With the standard X reflection, this also reverses the transform's local X basis. The earlier checker compared that basis with Blender's authored axes and incorrectly reported 180° differences. The authored axes themselves are converted to Unity by changing only their world-space direction, which is what the corrected checker uses. `rig_dump.json` stores those authored directions in `world_axes_unity` and the conjugated Unity basis in `unity_transform_basis_axes`.

## Bone hierarchy

Depth-first order. Full local transforms, rotations, scales and weights are in `rig_dump.json`.

| # | Bone (indented) | Parent | Humanoid slot | Rest position, predicted Unity (m) | Rest position, Blender (m) | Source length (m) | Weighted vertices |
|---:|---|---|---|---|---|---:|---:|
| 1 | `Root` | Humanoid_Rig | helper | (0.0000, 0.0000, 0.0000) | (0.0000, 0.0000, 0.0000) | 0.2500 | 0 |
| 2 | &nbsp;&nbsp;`Hips` | Root | Hips | (0.0000, 1.0000, -0.0100) | (0.0000, 0.0100, 1.0000) | 0.1001 | 16 |
| 3 | &nbsp;&nbsp;&nbsp;&nbsp;`Spine` | Hips | Spine | (0.0000, 1.1000, -0.0050) | (0.0000, 0.0050, 1.1000) | 0.1204 | 16 |
| 4 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Chest` | Spine | Chest | (0.0000, 1.2200, 0.0050) | (0.0000, -0.0050, 1.2200) | 0.1401 | 16 |
| 5 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`UpperChest` | Chest | UpperChest | (0.0000, 1.3600, 0.0100) | (0.0000, -0.0100, 1.3600) | 0.1404 | 16 |
| 6 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Neck` | UpperChest | Neck | (0.0000, 1.5000, 0.0000) | (0.0000, 0.0000, 1.5000) | 0.1005 | 16 |
| 7 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Head` | Neck | Head | (0.0000, 1.6000, 0.0100) | (0.0000, -0.0100, 1.6000) | 0.2500 | 16 |
| 8 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Jaw` | Head | Jaw | (0.0000, 1.7000, 0.0200) | (0.0000, -0.0200, 1.7000) | 0.0918 | 16 |
| 9 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Shoulder_L` | UpperChest | LeftShoulder | (-0.0250, 1.4550, 0.0100) | (0.0250, -0.0100, 1.4550) | 0.1660 | 16 |
| 10 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`UpperArm_L` | Shoulder_L | LeftUpperArm | (-0.1900, 1.4700, 0.0000) | (0.1900, 0.0000, 1.4700) | 0.3007 | 16 |
| 11 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`LowerArm_L` | UpperArm_L | LeftLowerArm | (-0.4900, 1.4650, -0.0200) | (0.4900, 0.0200, 1.4650) | 0.2608 | 16 |
| 12 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Hand_L` | LowerArm_L | LeftHand | (-0.7500, 1.4600, 0.0000) | (0.7500, 0.0000, 1.4600) | 0.1000 | 16 |
| 13 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Index_01_L` | Hand_L | LeftIndexProximal | (-0.8450, 1.4600, 0.0350) | (0.8450, -0.0350, 1.4600) | 0.0450 | 16 |
| 14 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Index_02_L` | Index_01_L | LeftIndexIntermediate | (-0.8899, 1.4600, 0.0377) | (0.8899, -0.0377, 1.4600) | 0.0280 | 16 |
| 15 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Index_03_L` | Index_02_L | LeftIndexDistal | (-0.9179, 1.4600, 0.0394) | (0.9179, -0.0394, 1.4600) | 0.0220 | 16 |
| 16 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Middle_01_L` | Hand_L | LeftMiddleProximal | (-0.8500, 1.4600, 0.0110) | (0.8500, -0.0110, 1.4600) | 0.0480 | 16 |
| 17 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Middle_02_L` | Middle_01_L | LeftMiddleIntermediate | (-0.8980, 1.4600, 0.0110) | (0.8980, -0.0110, 1.4600) | 0.0300 | 16 |
| 18 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Middle_03_L` | Middle_02_L | LeftMiddleDistal | (-0.9280, 1.4600, 0.0110) | (0.9280, -0.0110, 1.4600) | 0.0230 | 16 |
| 19 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Ring_01_L` | Hand_L | LeftRingProximal | (-0.8450, 1.4600, -0.0130) | (0.8450, 0.0130, 1.4600) | 0.0450 | 16 |
| 20 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Ring_02_L` | Ring_01_L | LeftRingIntermediate | (-0.8899, 1.4600, -0.0152) | (0.8899, 0.0152, 1.4600) | 0.0280 | 16 |
| 21 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Ring_03_L` | Ring_02_L | LeftRingDistal | (-0.9179, 1.4600, -0.0166) | (0.9179, 0.0166, 1.4600) | 0.0220 | 16 |
| 22 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Little_01_L` | Hand_L | LeftLittleProximal | (-0.8350, 1.4600, -0.0350) | (0.8350, 0.0350, 1.4600) | 0.0360 | 16 |
| 23 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Little_02_L` | Little_01_L | LeftLittleIntermediate | (-0.8707, 1.4600, -0.0393) | (0.8707, 0.0393, 1.4600) | 0.0220 | 16 |
| 24 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Little_03_L` | Little_02_L | LeftLittleDistal | (-0.8926, 1.4600, -0.0419) | (0.8926, 0.0419, 1.4600) | 0.0190 | 16 |
| 25 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Thumb_01_L` | Hand_L | LeftThumbProximal | (-0.7750, 1.4500, 0.0250) | (0.7750, -0.0250, 1.4500) | 0.0450 | 16 |
| 26 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Thumb_02_L` | Thumb_01_L | LeftThumbIntermediate | (-0.7997, 1.4455, 0.0623) | (0.7997, -0.0623, 1.4455) | 0.0350 | 16 |
| 27 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Thumb_03_L` | Thumb_02_L | LeftThumbDistal | (-0.8260, 1.4438, 0.0854) | (0.8260, -0.0854, 1.4438) | 0.0280 | 16 |
| 28 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Hand_Prop_L` | Hand_L | helper | (-0.8000, 1.4350, 0.0050) | (0.8000, -0.0050, 1.4350) | 0.0800 | 0 |
| 29 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Shoulder_R` | UpperChest | RightShoulder | (0.0250, 1.4550, 0.0100) | (-0.0250, -0.0100, 1.4550) | 0.1660 | 16 |
| 30 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`UpperArm_R` | Shoulder_R | RightUpperArm | (0.1900, 1.4700, 0.0000) | (-0.1900, 0.0000, 1.4700) | 0.3007 | 16 |
| 31 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`LowerArm_R` | UpperArm_R | RightLowerArm | (0.4900, 1.4650, -0.0200) | (-0.4900, 0.0200, 1.4650) | 0.2608 | 16 |
| 32 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Hand_R` | LowerArm_R | RightHand | (0.7500, 1.4600, 0.0000) | (-0.7500, 0.0000, 1.4600) | 0.1000 | 16 |
| 33 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Index_01_R` | Hand_R | RightIndexProximal | (0.8450, 1.4600, 0.0350) | (-0.8450, -0.0350, 1.4600) | 0.0450 | 16 |
| 34 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Index_02_R` | Index_01_R | RightIndexIntermediate | (0.8899, 1.4600, 0.0377) | (-0.8899, -0.0377, 1.4600) | 0.0280 | 16 |
| 35 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Index_03_R` | Index_02_R | RightIndexDistal | (0.9179, 1.4600, 0.0394) | (-0.9179, -0.0394, 1.4600) | 0.0220 | 16 |
| 36 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Middle_01_R` | Hand_R | RightMiddleProximal | (0.8500, 1.4600, 0.0110) | (-0.8500, -0.0110, 1.4600) | 0.0480 | 16 |
| 37 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Middle_02_R` | Middle_01_R | RightMiddleIntermediate | (0.8980, 1.4600, 0.0110) | (-0.8980, -0.0110, 1.4600) | 0.0300 | 16 |
| 38 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Middle_03_R` | Middle_02_R | RightMiddleDistal | (0.9280, 1.4600, 0.0110) | (-0.9280, -0.0110, 1.4600) | 0.0230 | 16 |
| 39 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Ring_01_R` | Hand_R | RightRingProximal | (0.8450, 1.4600, -0.0130) | (-0.8450, 0.0130, 1.4600) | 0.0450 | 16 |
| 40 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Ring_02_R` | Ring_01_R | RightRingIntermediate | (0.8899, 1.4600, -0.0152) | (-0.8899, 0.0152, 1.4600) | 0.0280 | 16 |
| 41 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Ring_03_R` | Ring_02_R | RightRingDistal | (0.9179, 1.4600, -0.0166) | (-0.9179, 0.0166, 1.4600) | 0.0220 | 16 |
| 42 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Little_01_R` | Hand_R | RightLittleProximal | (0.8350, 1.4600, -0.0350) | (-0.8350, 0.0350, 1.4600) | 0.0360 | 16 |
| 43 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Little_02_R` | Little_01_R | RightLittleIntermediate | (0.8707, 1.4600, -0.0393) | (-0.8707, 0.0393, 1.4600) | 0.0220 | 16 |
| 44 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Little_03_R` | Little_02_R | RightLittleDistal | (0.8926, 1.4600, -0.0419) | (-0.8926, 0.0419, 1.4600) | 0.0190 | 16 |
| 45 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Thumb_01_R` | Hand_R | RightThumbProximal | (0.7750, 1.4500, 0.0250) | (-0.7750, -0.0250, 1.4500) | 0.0450 | 16 |
| 46 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Thumb_02_R` | Thumb_01_R | RightThumbIntermediate | (0.7997, 1.4455, 0.0623) | (-0.7997, -0.0623, 1.4455) | 0.0350 | 16 |
| 47 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Thumb_03_R` | Thumb_02_R | RightThumbDistal | (0.8260, 1.4438, 0.0854) | (-0.8260, -0.0854, 1.4438) | 0.0280 | 16 |
| 48 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Hand_Prop_R` | Hand_R | helper | (0.8000, 1.4350, 0.0050) | (-0.8000, -0.0050, 1.4350) | 0.0800 | 0 |
| 49 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Spine_Back_Prop` | UpperChest | helper | (0.0000, 1.4400, -0.1000) | (0.0000, 0.1000, 1.4400) | 0.1720 | 0 |
| 50 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Cloak_01` | UpperChest | helper | (0.0000, 1.4900, -0.0900) | (0.0000, 0.0900, 1.4900) | 0.2236 | 0 |
| 51 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Cloak_02` | Cloak_01 | helper | (0.0000, 1.2700, -0.1300) | (0.0000, 0.1300, 1.2700) | 0.2508 | 0 |
| 52 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Cloak_03` | Cloak_02 | helper | (0.0000, 1.0200, -0.1500) | (0.0000, 0.1500, 1.0200) | 0.3002 | 0 |
| 53 | &nbsp;&nbsp;&nbsp;&nbsp;`UpperLeg_L` | Hips | LeftUpperLeg | (-0.1000, 0.9600, 0.0000) | (0.1000, 0.0000, 0.9600) | 0.4405 | 16 |
| 54 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`LowerLeg_L` | UpperLeg_L | LeftLowerLeg | (-0.1000, 0.5200, 0.0200) | (0.1000, -0.0200, 0.5200) | 0.4305 | 16 |
| 55 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Foot_L` | LowerLeg_L | LeftFoot | (-0.1000, 0.0900, 0.0000) | (0.1000, 0.0000, 0.0900) | 0.1544 | 16 |
| 56 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Toes_L` | Foot_L | LeftToes | (-0.1000, 0.0250, 0.1400) | (0.1000, -0.1400, 0.0250) | 0.1101 | 16 |
| 57 | &nbsp;&nbsp;&nbsp;&nbsp;`UpperLeg_R` | Hips | RightUpperLeg | (0.1000, 0.9600, 0.0000) | (-0.1000, 0.0000, 0.9600) | 0.4405 | 16 |
| 58 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`LowerLeg_R` | UpperLeg_R | RightLowerLeg | (0.1000, 0.5200, 0.0200) | (-0.1000, -0.0200, 0.5200) | 0.4305 | 16 |
| 59 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Foot_R` | LowerLeg_R | RightFoot | (0.1000, 0.0900, 0.0000) | (-0.1000, 0.0000, 0.0900) | 0.1544 | 16 |
| 60 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Toes_R` | Foot_R | RightToes | (0.1000, 0.0250, 0.1400) | (-0.1000, -0.1400, 0.0250) | 0.1101 | 16 |
| 61 | &nbsp;&nbsp;&nbsp;&nbsp;`Hip_L_Prop` | Hips | helper | (-0.1700, 1.0200, 0.0000) | (0.1700, 0.0000, 1.0200) | 0.1200 | 0 |
| 62 | &nbsp;&nbsp;&nbsp;&nbsp;`Hip_R_Prop` | Hips | helper | (0.1700, 1.0200, 0.0000) | (-0.1700, 0.0000, 1.0200) | 0.1200 | 0 |
| 63 | &nbsp;&nbsp;&nbsp;&nbsp;`Tabard_F_01` | Hips | helper | (0.0000, 1.0200, 0.1100) | (0.0000, -0.1100, 1.0200) | 0.2202 | 0 |
| 64 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Tabard_F_02` | Tabard_F_01 | helper | (0.0000, 0.8000, 0.1200) | (0.0000, -0.1200, 0.8000) | 0.2401 | 0 |
| 65 | &nbsp;&nbsp;&nbsp;&nbsp;`Tabard_B_01` | Hips | helper | (0.0000, 1.0200, -0.1100) | (0.0000, 0.1100, 1.0200) | 0.2202 | 0 |
| 66 | &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;`Tabard_B_02` | Tabard_B_01 | helper | (0.0000, 0.8000, -0.1200) | (0.0000, 0.1200, 0.8000) | 0.2401 | 0 |

## Humanoid mapping

Unity requires at least 15 bones and describes the natural hip–spine–chest–shoulder–arm and hip–leg–foot chains in [Creating models for animation](https://docs.unity3d.com/6000.2/Documentation/Manual/UsingHumanoidChars.html). The full list of slots is in [HumanBodyBones](https://docs.unity3d.com/6000.2/Documentation/ScriptReference/HumanBodyBones.html). The optional flags used here come from the [6000.2.10f1 mapper](https://github.com/Unity-Technologies/UnityCsReference/blob/6000.2.10f1/Editor/Mono/Inspector/Avatar/AvatarAutoMapper.cs).

Required: Hips, Spine, Head, and both sides of UpperLeg, LowerLeg, Foot, UpperArm, LowerArm and Hand. Optional: Chest, UpperChest, Neck, Jaw, both eyes, shoulders, toes, and three joints for each of the ten fingers.

| Unity slot | Requirement | Expected FBX bone by name | Offline Unity mapper result |
|---|---|---|---|
| Hips | required | Hips | Hips |
| Spine | required | Spine | Spine |
| Chest | optional | Chest | Chest |
| UpperChest | optional | UpperChest | UpperChest |
| Neck | optional | Neck | Neck |
| Head | required | Head | Head |
| Jaw | optional | Jaw | Jaw |
| LeftShoulder | optional | Shoulder_L | Shoulder_L |
| LeftUpperArm | required | UpperArm_L | UpperArm_L |
| LeftLowerArm | required | LowerArm_L | LowerArm_L |
| LeftHand | required | Hand_L | Hand_L |
| LeftUpperLeg | required | UpperLeg_L | UpperLeg_L |
| LeftLowerLeg | required | LowerLeg_L | LowerLeg_L |
| LeftFoot | required | Foot_L | Foot_L |
| LeftToes | optional | Toes_L | Toes_L |
| LeftEye | optional | absent | unmapped |
| LeftThumbProximal | optional | Thumb_01_L | Thumb_01_L |
| LeftThumbIntermediate | optional | Thumb_02_L | Thumb_02_L |
| LeftThumbDistal | optional | Thumb_03_L | Thumb_03_L |
| LeftIndexProximal | optional | Index_01_L | Index_01_L |
| LeftIndexIntermediate | optional | Index_02_L | Index_02_L |
| LeftIndexDistal | optional | Index_03_L | Index_03_L |
| LeftMiddleProximal | optional | Middle_01_L | Middle_01_L |
| LeftMiddleIntermediate | optional | Middle_02_L | Middle_02_L |
| LeftMiddleDistal | optional | Middle_03_L | Middle_03_L |
| LeftRingProximal | optional | Ring_01_L | Ring_01_L |
| LeftRingIntermediate | optional | Ring_02_L | Ring_02_L |
| LeftRingDistal | optional | Ring_03_L | Ring_03_L |
| LeftLittleProximal | optional | Little_01_L | Little_01_L |
| LeftLittleIntermediate | optional | Little_02_L | Little_02_L |
| LeftLittleDistal | optional | Little_03_L | Little_03_L |
| RightShoulder | optional | Shoulder_R | Shoulder_R |
| RightUpperArm | required | UpperArm_R | UpperArm_R |
| RightLowerArm | required | LowerArm_R | LowerArm_R |
| RightHand | required | Hand_R | Hand_R |
| RightUpperLeg | required | UpperLeg_R | UpperLeg_R |
| RightLowerLeg | required | LowerLeg_R | LowerLeg_R |
| RightFoot | required | Foot_R | Foot_R |
| RightToes | optional | Toes_R | Toes_R |
| RightEye | optional | absent | unmapped |
| RightThumbProximal | optional | Thumb_01_R | Thumb_01_R |
| RightThumbIntermediate | optional | Thumb_02_R | Thumb_02_R |
| RightThumbDistal | optional | Thumb_03_R | Thumb_03_R |
| RightIndexProximal | optional | Index_01_R | Index_01_R |
| RightIndexIntermediate | optional | Index_02_R | Index_02_R |
| RightIndexDistal | optional | Index_03_R | Index_03_R |
| RightMiddleProximal | optional | Middle_01_R | Middle_01_R |
| RightMiddleIntermediate | optional | Middle_02_R | Middle_02_R |
| RightMiddleDistal | optional | Middle_03_R | Middle_03_R |
| RightRingProximal | optional | Ring_01_R | Ring_01_R |
| RightRingIntermediate | optional | Ring_02_R | Ring_02_R |
| RightRingDistal | optional | Ring_03_R | Ring_03_R |
| RightLittleProximal | optional | Little_01_R | Little_01_R |
| RightLittleIntermediate | optional | Little_02_R | Little_02_R |
| RightLittleDistal | optional | Little_03_R | Little_03_R |

### Name matching and left/right detection

Unity's [avatar import manual](https://docs.unity3d.com/6000.2/Documentation/Manual/ConfiguringtheAvatar.html) says Unity tries to match the bone structure by analyzing connections and recommends descriptive names such as “LeftArm” and “RightForearm”. [Creating models for animation](https://docs.unity3d.com/6000.2/Documentation/Manual/UsingHumanoidChars.html) explicitly gives **“arm_L” for the left arm and “arm_R” for the right arm** as a consistent naming convention.

Unity's public [AvatarAutoMapper.cs at 6000.2.10f1](https://github.com/Unity-Technologies/UnityCsReference/blob/6000.2.10f1/Editor/Mono/Inspector/Avatar/AvatarAutoMapper.cs) matches the words `left` and `right`, and also matches a single `l` or `r` delimited by the start/end of the name or by space, `.`, `:`, `_` or `-`. Matching sides add 15 points; conflicting sides subtract 1000. It combines these scores with substring keywords, hierarchy, direction and relative bone lengths. Examples from that file: `shoulder`, `up`, `lo`/ `fore`/ `elbow`, `hand`/ `wrist`, `foot`/ `ankle`, and finger keywords such as `thu`, `ind`, `mid`, `rin`, `lit`.

Therefore `_L`/`_R` names are likely to auto-map, and renaming to `LeftUpperArm` style is not necessary on this evidence. This is still not a live Unity result.

The optional offline run compiled the unmodified mapper from Unity's 6000.2.10f1 reference source against small standalone replacements for Unity math and Transform types. It used an estimated list of active skin bones and a synthetic prefab root. Unity's importer could produce a slightly different hierarchy. Unity reference source is not redistributed with this tool.

Diagnostic rerun treating `Root` as an active skin bone: the mapper assigned the Hips slot to **Root**. After body mapping, Unity walks upward from Hips and promotes consecutive ancestors that are active bones. Keep Root free of skin weights and avoid adding extra branches directly under Root.

## Rolls and helpers

Unity Humanoid retargeting uses the mapped joint hierarchy and the T-pose, so a mirrored bone frame is not automatically an error. The right-leg chain has mirrored local axes. Animators writing explicit local-axis keyframes should test both legs.

| Left | Right | Left local +Z (predicted Unity) | Right local +Z (predicted Unity) | Mirror error | Mirror correction axis |
|---|---|---|---|---:|---|
| Shoulder_L | Shoulder_R | (0.090, 0.996, 0.005) | (-0.090, 0.996, 0.005) | 0.000° | X |
| UpperArm_L | UpperArm_R | (-0.017, 1.000, -0.001) | (0.017, 1.000, -0.001) | 0.000° | X |
| LowerArm_L | LowerArm_R | (-0.019, 1.000, 0.002) | (0.019, 1.000, 0.002) | 0.000° | X |
| Hand_L | Hand_R | (0.000, 1.000, 0.000) | (0.000, 1.000, 0.000) | 0.000° | X |
| Hand_Prop_L | Hand_Prop_R | (0.000, 0.000, 1.000) | (0.000, 0.000, 1.000) | 0.000° | X |
| UpperLeg_L | UpperLeg_R | (0.000, 0.045, 0.999) | (0.000, -0.045, -0.999) | 0.000° | Z |
| LowerLeg_L | LowerLeg_R | (0.000, -0.046, 0.999) | (0.000, 0.046, -0.999) | 0.000° | Z |
| Foot_L | Foot_R | (0.000, 0.907, 0.421) | (0.000, -0.907, -0.421) | 0.000° | Z |
| Toes_L | Toes_R | (0.000, 0.999, 0.045) | (0.000, -0.999, -0.045) | 0.000° | Z |
| Hip_L_Prop | Hip_R_Prop | (0.000, 0.000, 1.000) | (0.000, 0.000, -1.000) | 0.000° | Z |

Largest relative roll changes between parent and child bones. This measure is less meaningful when the parent and child point in very different directions, such as Hips-to-leg:

| Parent → bone | Direction change | Relative twist |
|---|---:|---:|
| Root → Hips | 87.14° | 180.00° |
| Head → Jaw | 119.36° | -180.00° |
| Hips → UpperLeg_L | 174.53° | 180.00° |
| Hips → Tabard_F_01 | 174.53° | -180.00° |
| Hips → Hip_L_Prop | 177.14° | 180.00° |
| Hand_L → Hand_Prop_L | 90.00° | -90.00° |
| Hand_R → Hand_Prop_R | 90.00° | 90.00° |
| UpperChest → Shoulder_L | 84.58° | 82.81° |

## Export and import settings

No offline settings can absolutely guarantee Unity's result; verify with the first Editor import. The following combination matches the files and the documentation.

**Blender 4.2**

- Scene Units: Metric, Unit Scale **1.0**. Character upright along +Z, facing **-Y**, with its left on +X. Apply object rotation and scale so both armature and mesh have rotation 0 and scale 1; keep the armature at the origin.
- File > Export > FBX (.fbx): Selected Objects; Object Types **Armature** and **Mesh**.
- Transform: Scale **1.0**, Apply Scalings **FBX All**, Forward **-Z Forward**, Up **Y Up**, Apply Unit **on**, Use Space Transform **on**, Apply Transform **off**.
- Armature: Primary Bone Axis **Y**, Secondary Bone Axis **X**, Armature FBXNode Type **Null**, Only Deform Bones **off** (otherwise the non-deforming weapon sockets can be omitted), Add Leaf Bones **off**.
- Base rig: Bake Animation **off**. Animation files: enable Bake Animation and export the intended in-place actions with the same transform and armature settings.

Blender's [FBX manual](https://docs.blender.org/manual/en/4.2/addons/import_export/scene_fbx.html) says Y-up applications commonly need **-Z Forward, Y Up**. The manual leaves several exporter entries as TODO; the installed Blender 4.2 exporter definitions fill in those details. `FBX_SCALE_ALL` applies custom and unit scaling to the FBX scale. Blender describes Apply Transform (`bake_space_transform`) as experimental and “known to be broken with armatures/animations”, so leave it off for this rig. Those definitions are in Blender's `io_scene_fbx/__init__.py` and `export_fbx_bin.py`.

**Unity 6000.2**

- Import the `.fbx`, not the `.blend`. Model tab: **Scale Factor 1**, **Convert Units on**, **Bake Axis Conversion off**, **Preserve Hierarchy on**. Leave the instantiated model's transform at rotation 0 and scale 1; do not zero out child-bone rotations.
- Preserve Hierarchy keeps the same transform paths between the base character and separate animation exports. Use identical settings for every animation FBX.
- Rig tab: **Animation Type Humanoid**, **Avatar Definition Create From This Model**, Apply, then **Configure**. Check Body, Head, Left Hand and Right Hand. Leave Root and all helper bones unmapped.
- Turn **Strip Bones off** and **Optimize Game Object off** while proving the rig, so weapon sockets remain available. If optimization is enabled later, expose the five prop sockets and any cloth bones the game needs.
- Save the verified mapping with Mapping > Save as a Human Template, or reuse it through **Copy From Other Avatar** for animation-only files using the same skeleton.

Unity's [Model tab](https://docs.unity3d.com/6000.2/Documentation/Manual/FBXImporter-Model.html) documents Scale Factor, Convert Units, Preserve Hierarchy and Bake Axis Conversion. Bake Axis Conversion determines whether conversion is stored in asset data or compensated on the root Transform; it is not a separate control for turning the character around. [Unity Support](https://support.unity.com/hc/en-us/articles/10706367652756-Why-does-the-imported-FBX-model-look-different-from-other-applications) advises leaving Bake Axis Conversion off for models already exported Y-up, because enabling it can add a -90° rotation. This FBX uses the Y-up export convention. Its armature and mesh child nodes store their own conversion rotations, which should be preserved.

## Root-motion policy

**Unity 6000.2 documents the Rig tab's “Root node” setting only for Generic rigs.** The Humanoid section of the [Rig tab](https://docs.unity3d.com/6000.2/Documentation/Manual/FBXImporter-Rig.html) has no Root node field. Keep this asset as Humanoid and map **Hips** to `Hips`. Leave `Root` as an unmapped parent transform.

- In Animation tab > **Motion > Root Motion Node**, choose **None (designated node)**, not `Root`. Unity's [Motion documentation](https://docs.unity3d.com/6000.2/Documentation/Manual/AnimationRootMotionNodeOnImportedClips.html) says selecting another node overrides and hides the per-clip Root Transform settings.
- In Blender, leave `Root` at its rest transform in every clip. Author locomotion in place; retain natural hip bob and upper-body motion, but remove net horizontal travel and net turning from locomotion cycles.
- For each clip, enable **Bake Into Pose** for Root Transform Rotation, Root Transform Position (Y), and Root Transform Position (XZ). Start with **Based Upon: Original** for keyframed clips, then adjust Y to Feet if needed to prevent floating or sinking. Offsets should start at 0. Enable Loop Time and Loop Pose for locomotion loops.
- Put the Animator on the imported character beneath the movement-controller object. Disable **Animator > Apply Root Motion**. The controller alone moves and turns the player parent. Do not also apply `Animator.deltaPosition` in `OnAnimatorMove`; Unity notes that Apply Root Motion has no effect when a script implements `OnAnimatorMove`.
- If combat later includes a lunge, the controller should drive that displacement too.

Unity's [How Root Motion works](https://docs.unity3d.com/6000.2/Documentation/Manual/RootMotion.html) explains that Humanoid root motion is derived from the body's center of mass, not necessarily from a bone named Root. Keeping `Root` stationary therefore does not by itself eliminate all extracted motion; the clip settings and disabled Apply Root Motion are also needed. See also [Animator.applyRootMotion](https://docs.unity3d.com/6000.2/Documentation/ScriptReference/Animator-applyRootMotion.html).

## Still needs a real Unity 6000.2 Editor

1. Confirm the Avatar is valid and Humanoid (`avatar.isValid` and `avatar.isHuman`), and inspect every intended assignment, especially Hips versus Root, Chest versus UpperChest, and fingers.
2. Compare the imported character with a 1 m cube; confirm height near 1.85 m, feet near the floor, and no 100× or 0.01× scales.
3. Confirm the character faces +Z with the model root unrotated, and inspect imported root and child transforms.
4. Confirm Unity accepts the T-pose and inspect muscle previews for twisted elbows, wrists, fingers and both knees.
5. Import and play actual in-place locomotion and sword, axe and bow clips; check drift, looping, foot sliding, and that only the controller moves the player.
6. Attach test weapons to `Hand_Prop_L` and `Hand_Prop_R` and verify helper transforms survive import and remain available at runtime.

Re-exporting a final high-resolution mesh will also require rerunning the skin-weight check; the current mesh is only a proxy.

## Rerun

```sh
python3 /workspace/dark-paladin/engy-unity/tools/rig-check/rig_check.py /workspace/dark-paladin/art/rig/Humanoid_Rig_draft_v002.fbx
```

The script looks for a `.blend` with the same basename. Use `--blend PATH` or `--no-blend` to change that, `--latest` to select the newest numbered draft, and `--output DIR` to keep separate reports. Use `--no-blender` for parsing without Blender. Exit status is 1 if any check fails and 2 on an input or parsing error.

For the optional offline mapper run, download `AvatarAutoMapper.cs` from the Unity reference link above into a temporary directory and pass `--unity-mapper /path/to/AvatarAutoMapper.cs`. Mono and `mcs` are required.
