# Dark Paladin: shared humanoid rig, DRAFT v001

Status: **DRAFT**. Placeholder only. Not approved by Jesse, and not for final in-game use until he approves it.
Made from scratch procedurally by `build_rig.py`. No downloaded rigs, models, Mixamo or marketplace assets.
Built with Blender 4.2.3 LTS (headless).

Shared skeleton intended for the paladin, cultists, mid-boss and priest.

## Files
| File | Purpose |
|---|---|
| `build_rig.py` | Procedurally builds the rig, placeholder body, .blend, .fbx and preview passes. |
| `composite_previews.py` | Composites the body and bone preview passes (run with system python3, which has PIL). |
| `verify_rig.py` | Re-imports the FBX into a fresh Blender scene and checks it. |
| `Humanoid_Rig_draft_v001.blend` | Source scene: armature `Humanoid_Rig`, mesh `PLACEHOLDER_ProxyBody`, hidden preview-only bone display, preview camera. |
| `Humanoid_Rig_draft_v001.fbx` | Unity export: armature + placeholder mesh. |
| `previews/rig_front.png`, `previews/rig_side.png` | 1600x1200 Workbench previews, bones drawn over the X-ray proxy. |

Rebuild: `blender -b --factory-startup --python build_rig.py && python3 composite_previews.py`
Verify: `blender -b --factory-startup --python verify_rig.py`

## Conventions
- Blender: Z-up, meters (unit scale 1.0), character faces **-Y**, T-pose. Character's left is **+X**.
- Adult male proportions, about **1.85 m** tall (Head tail at z = 1.85; placeholder mesh top at 1.85 m).
- Armature object `Humanoid_Rig` at origin, rotation 0, scale 1. `Root` sits at the floor (0, 0, 0) and points forward.
- T-pose: arms straight out along X, palms facing down, fingers spread. Thumbs angle forward (-Y).
- IK bend hints: knees sit 2 cm forward (-Y) of the hip-ankle line; elbows sit 2 cm behind (+Y) the shoulder-wrist line.
- Bone rolls: spine/head local +Z points forward; arms, hands and fingers local +Z points up (dorsal side of the hand); left leg local +Z points forward (-Y); the right leg chain is rolled 180 degrees, so its local +Z points backward (+Y) and mirrors the left. Left/right pairs are mirrored: arm, hand and finger rolls mirror automatically, and the right leg chain and `Hip_R_Prop` are rolled 180 degrees so their frames mirror the left side. Left/right joint positions are exactly symmetric (checked).
- Bone collections in the .blend: `Deform_Humanoid`, `Helpers_Props`, `Helpers_Cloth`. The five `*Prop*` bones have Deform turned off (sockets only).
- **66 bones**: 53 map to Mecanim humanoid slots, 13 are helpers.

## Placeholder body
`PLACEHOLDER_ProxyBody`: a low-poly segmented proxy (8-sided tubes, one segment per deform bone, 848 verts, 530 faces), parented to the armature with an Armature modifier. Each segment is rigidly weighted 1.0 to its bone. It exists only so the rig can be previewed and the Unity Humanoid Avatar configured. It is **not** final art and carries a custom property `placeholder = true`.

## FBX export settings (Blender 4.2 FBX exporter)
- Exported objects: armature + placeholder mesh only (preview bone display excluded)
- Forward: **-Z Forward**, Up: **Y Up**
- Apply Scalings: **FBX All** (`apply_scale_options='FBX_SCALE_ALL'`), Apply Unit on, Scale 1.00
- **Add Leaf Bones: OFF**
- Armature FBX Node Type: Null, Primary Bone Axis Y, Secondary Bone Axis X
- Bake Animation: off
- Checked in the FBX header: UpAxis = Y, FrontAxis = Z (sign +1), UnitScaleFactor = 100 (FBX centimetres; Unity converts to metres with Convert Units on). The armature and mesh nodes carry a -90 degree X rotation, which turns Blender Z-up into Y-up. Blender's -Y forward becomes +Z.

## Unity import steps (Unity 6000.2.10f1)
1. Copy `Humanoid_Rig_draft_v001.fbx` into the project's Assets.
2. Model tab: Scale Factor 1, Convert Units on. Leave "Bake Axis Conversion" off unless the model imports lying down.
3. Rig tab: Animation Type **Humanoid**, Avatar Definition **Create From This Model**. Click Apply, then Configure.
4. Expected auto-map: all 15 required bones (Hips, Spine, Head, Left/Right UpperLeg, LowerLeg, Foot, UpperArm, LowerArm, Hand) plus optional Chest, UpperChest, Neck, Jaw, Shoulders, Toes and all 30 finger bones, for 53 mapped bones. `Root`, the `*Prop*` sockets, `Cloak_*` and `Tabard_*` should stay unmapped (they are extra transforms).
5. Check the avatar's T-pose is green (muscles in range), the character faces +Z and stands about 1.85 m tall, then click Done.
6. Naming note: bones use the `_L` / `_R` suffix the team asked for (e.g. `UpperArm_L`). Unity's auto-mapper usually recognises side suffixes like `_L`/`_R`, but this has **not** been checked in Unity. If a side fails to auto-map, drag the bone into its slot in the mapping table, or switch to `LeftUpperArm` style names in a later version.

## Verification (FBX re-imported into a fresh Blender 4.2 scene)
- Objects: 1 armature (`Humanoid_Rig`), 1 mesh (`PLACEHOLDER_ProxyBody`, parented, Armature modifier). Preview-only bone display is not in the FBX.
- Bone count 66. Single root bone: `Root`. No `*_end` leaf bones.
- Object scale 1,1,1 and rotation 0 on armature and mesh.
- Height: placeholder mesh z from -0.0075 m (sole thickness) to 1.85 m. Head bone tail reaches 1.85 m in the source.
- T-pose: hand tails within 1 cm of shoulder height, arms along X. Left/right symmetry exact.
- Facing: toes point to -Y.
- Bone rolls survive the round trip unchanged.

## Unity setup notes (from rig check, Dec 31)
- Keep `Root` unweighted and leave it unmapped in the Humanoid avatar.
- Animations are in-place: clip Root Motion Node = None, Animator Apply Root Motion = off.
- Final meshes must put the soles exactly on the floor (the draft proxy sat 7.5 mm below).
- Caveat: FBX does not store bone tails. On re-import into Blender, bones with no children (fingertips, toes, jaw, props, chain ends, Head) get a display length chosen by the importer, and Head's tail is drawn at 1.70 m instead of 1.85 m. Joint positions and orientations are unaffected. Unity uses joint transforms, not bone lengths.

## Helper bones
| Bone | Purpose |
|---|---|
| `Root` | Root-motion bone at the floor, origin of the rig. Reference for root motion / character movement. |
| `Hand_Prop_L` | Left palm weapon socket. Bone points out of the palm (downward in T-pose, palm faces down). |
| `Hand_Prop_R` | Right palm weapon socket. Bone points out of the palm (downward in T-pose, palm faces down). |
| `Spine_Back_Prop` | Back-mounted weapon/shield socket, parented to UpperChest, on the back (+Y side). |
| `Hip_L_Prop` | Left hip socket for a sheathed weapon, pouch or hanging gear. |
| `Hip_R_Prop` | Right hip socket for a sheathed weapon, pouch or hanging gear. |
| `Cloak_01` | Cloak chain start, off UpperChest at the shoulders/upper back. For later cloth or jiggle. |
| `Cloak_02` | Cloak chain middle. |
| `Cloak_03` | Cloak chain end (lower back / hem). |
| `Tabard_F_01` | Front tabard chain start, off Hips. |
| `Tabard_F_02` | Front tabard chain end. |
| `Tabard_B_01` | Back tabard chain start, off Hips. |
| `Tabard_B_02` | Back tabard chain end. |

## Mecanim mapping summary
Required (15): Hips, Spine, Head, UpperLeg_L/R, LowerLeg_L/R, Foot_L/R, UpperArm_L/R, LowerArm_L/R, Hand_L/R.
Optional mapped (38): Chest, UpperChest, Neck, Jaw, Shoulder_L/R, Toes_L/R, and 3 joints x 5 fingers x 2 hands (Thumb, Index, Middle, Ring, Little; `_01` = Proximal, `_02` = Intermediate, `_03` = Distal).
Not mapped (13): Root, Hand_Prop_L/R, Spine_Back_Prop, Hip_L_Prop, Hip_R_Prop, Cloak_01..03, Tabard_F_01..02, Tabard_B_01..02.
Eyes are not included (not requested).

## Every bone
| # | Bone | Parent | Connected | Deform | Head (Blender m) | Tail (Blender m) | Mecanim slot |
|---|---|---|---|---|---|---|---|
| 1 | `Root` | - | no | yes | (0.0, 0.0, 0.0) | (0.0, -0.25, 0.0) | not a Mecanim bone |
| 2 | `Hips` | `Root` | no | yes | (0.0, 0.01, 1.0) | (0.0, 0.005, 1.1) | Hips |
| 3 | `Spine` | `Hips` | yes | yes | (0.0, 0.005, 1.1) | (0.0, -0.005, 1.22) | Spine |
| 4 | `Chest` | `Spine` | yes | yes | (0.0, -0.005, 1.22) | (0.0, -0.01, 1.36) | Chest (optional) |
| 5 | `UpperChest` | `Chest` | yes | yes | (0.0, -0.01, 1.36) | (0.0, 0.0, 1.5) | UpperChest (optional) |
| 6 | `Neck` | `UpperChest` | yes | yes | (0.0, 0.0, 1.5) | (0.0, -0.01, 1.6) | Neck (optional) |
| 7 | `Head` | `Neck` | yes | yes | (0.0, -0.01, 1.6) | (0.0, -0.01, 1.85) | Head |
| 8 | `Jaw` | `Head` | no | yes | (0.0, -0.02, 1.7) | (0.0, -0.1, 1.655) | Jaw (optional) |
| 9 | `Shoulder_L` | `UpperChest` | no | yes | (0.025, -0.01, 1.455) | (0.19, 0.0, 1.47) | LeftShoulder (optional) |
| 10 | `UpperArm_L` | `Shoulder_L` | yes | yes | (0.19, 0.0, 1.47) | (0.49, 0.02, 1.465) | LeftUpperArm |
| 11 | `LowerArm_L` | `UpperArm_L` | yes | yes | (0.49, 0.02, 1.465) | (0.75, 0.0, 1.46) | LeftLowerArm |
| 12 | `Hand_L` | `LowerArm_L` | yes | yes | (0.75, 0.0, 1.46) | (0.85, 0.0, 1.46) | LeftHand |
| 13 | `Index_01_L` | `Hand_L` | no | yes | (0.845, -0.035, 1.46) | (0.89, -0.038, 1.46) | Left Index Proximal (optional) |
| 14 | `Index_02_L` | `Index_01_L` | yes | yes | (0.89, -0.038, 1.46) | (0.918, -0.039, 1.46) | Left Index Intermediate (optional) |
| 15 | `Index_03_L` | `Index_02_L` | yes | yes | (0.918, -0.039, 1.46) | (0.94, -0.041, 1.46) | Left Index Distal (optional) |
| 16 | `Middle_01_L` | `Hand_L` | no | yes | (0.85, -0.011, 1.46) | (0.898, -0.011, 1.46) | Left Middle Proximal (optional) |
| 17 | `Middle_02_L` | `Middle_01_L` | yes | yes | (0.898, -0.011, 1.46) | (0.928, -0.011, 1.46) | Left Middle Intermediate (optional) |
| 18 | `Middle_03_L` | `Middle_02_L` | yes | yes | (0.928, -0.011, 1.46) | (0.951, -0.011, 1.46) | Left Middle Distal (optional) |
| 19 | `Ring_01_L` | `Hand_L` | no | yes | (0.845, 0.013, 1.46) | (0.89, 0.015, 1.46) | Left Ring Proximal (optional) |
| 20 | `Ring_02_L` | `Ring_01_L` | yes | yes | (0.89, 0.015, 1.46) | (0.918, 0.017, 1.46) | Left Ring Intermediate (optional) |
| 21 | `Ring_03_L` | `Ring_02_L` | yes | yes | (0.918, 0.017, 1.46) | (0.94, 0.018, 1.46) | Left Ring Distal (optional) |
| 22 | `Little_01_L` | `Hand_L` | no | yes | (0.835, 0.035, 1.46) | (0.871, 0.039, 1.46) | Left Little Proximal (optional) |
| 23 | `Little_02_L` | `Little_01_L` | yes | yes | (0.871, 0.039, 1.46) | (0.893, 0.042, 1.46) | Left Little Intermediate (optional) |
| 24 | `Little_03_L` | `Little_02_L` | yes | yes | (0.893, 0.042, 1.46) | (0.911, 0.044, 1.46) | Left Little Distal (optional) |
| 25 | `Thumb_01_L` | `Hand_L` | no | yes | (0.775, -0.025, 1.45) | (0.8, -0.062, 1.446) | Left Thumb Proximal (optional) |
| 26 | `Thumb_02_L` | `Thumb_01_L` | yes | yes | (0.8, -0.062, 1.446) | (0.826, -0.085, 1.444) | Left Thumb Intermediate (optional) |
| 27 | `Thumb_03_L` | `Thumb_02_L` | yes | yes | (0.826, -0.085, 1.444) | (0.851, -0.099, 1.444) | Left Thumb Distal (optional) |
| 28 | `Hand_Prop_L` | `Hand_L` | no | no | (0.8, -0.005, 1.435) | (0.8, -0.005, 1.355) | not a Mecanim bone |
| 29 | `Shoulder_R` | `UpperChest` | no | yes | (-0.025, -0.01, 1.455) | (-0.19, 0.0, 1.47) | RightShoulder (optional) |
| 30 | `UpperArm_R` | `Shoulder_R` | yes | yes | (-0.19, 0.0, 1.47) | (-0.49, 0.02, 1.465) | RightUpperArm |
| 31 | `LowerArm_R` | `UpperArm_R` | yes | yes | (-0.49, 0.02, 1.465) | (-0.75, 0.0, 1.46) | RightLowerArm |
| 32 | `Hand_R` | `LowerArm_R` | yes | yes | (-0.75, 0.0, 1.46) | (-0.85, 0.0, 1.46) | RightHand |
| 33 | `Index_01_R` | `Hand_R` | no | yes | (-0.845, -0.035, 1.46) | (-0.89, -0.038, 1.46) | Right Index Proximal (optional) |
| 34 | `Index_02_R` | `Index_01_R` | yes | yes | (-0.89, -0.038, 1.46) | (-0.918, -0.039, 1.46) | Right Index Intermediate (optional) |
| 35 | `Index_03_R` | `Index_02_R` | yes | yes | (-0.918, -0.039, 1.46) | (-0.94, -0.041, 1.46) | Right Index Distal (optional) |
| 36 | `Middle_01_R` | `Hand_R` | no | yes | (-0.85, -0.011, 1.46) | (-0.898, -0.011, 1.46) | Right Middle Proximal (optional) |
| 37 | `Middle_02_R` | `Middle_01_R` | yes | yes | (-0.898, -0.011, 1.46) | (-0.928, -0.011, 1.46) | Right Middle Intermediate (optional) |
| 38 | `Middle_03_R` | `Middle_02_R` | yes | yes | (-0.928, -0.011, 1.46) | (-0.951, -0.011, 1.46) | Right Middle Distal (optional) |
| 39 | `Ring_01_R` | `Hand_R` | no | yes | (-0.845, 0.013, 1.46) | (-0.89, 0.015, 1.46) | Right Ring Proximal (optional) |
| 40 | `Ring_02_R` | `Ring_01_R` | yes | yes | (-0.89, 0.015, 1.46) | (-0.918, 0.017, 1.46) | Right Ring Intermediate (optional) |
| 41 | `Ring_03_R` | `Ring_02_R` | yes | yes | (-0.918, 0.017, 1.46) | (-0.94, 0.018, 1.46) | Right Ring Distal (optional) |
| 42 | `Little_01_R` | `Hand_R` | no | yes | (-0.835, 0.035, 1.46) | (-0.871, 0.039, 1.46) | Right Little Proximal (optional) |
| 43 | `Little_02_R` | `Little_01_R` | yes | yes | (-0.871, 0.039, 1.46) | (-0.893, 0.042, 1.46) | Right Little Intermediate (optional) |
| 44 | `Little_03_R` | `Little_02_R` | yes | yes | (-0.893, 0.042, 1.46) | (-0.911, 0.044, 1.46) | Right Little Distal (optional) |
| 45 | `Thumb_01_R` | `Hand_R` | no | yes | (-0.775, -0.025, 1.45) | (-0.8, -0.062, 1.446) | Right Thumb Proximal (optional) |
| 46 | `Thumb_02_R` | `Thumb_01_R` | yes | yes | (-0.8, -0.062, 1.446) | (-0.826, -0.085, 1.444) | Right Thumb Intermediate (optional) |
| 47 | `Thumb_03_R` | `Thumb_02_R` | yes | yes | (-0.826, -0.085, 1.444) | (-0.851, -0.099, 1.444) | Right Thumb Distal (optional) |
| 48 | `Hand_Prop_R` | `Hand_R` | no | no | (-0.8, -0.005, 1.435) | (-0.8, -0.005, 1.355) | not a Mecanim bone |
| 49 | `Spine_Back_Prop` | `UpperChest` | no | no | (0.0, 0.1, 1.44) | (0.0, 0.2, 1.3) | not a Mecanim bone |
| 50 | `Cloak_01` | `UpperChest` | no | yes | (0.0, 0.09, 1.49) | (0.0, 0.13, 1.27) | not a Mecanim bone |
| 51 | `Cloak_02` | `Cloak_01` | yes | yes | (0.0, 0.13, 1.27) | (0.0, 0.15, 1.02) | not a Mecanim bone |
| 52 | `Cloak_03` | `Cloak_02` | yes | yes | (0.0, 0.15, 1.02) | (0.0, 0.16, 0.72) | not a Mecanim bone |
| 53 | `UpperLeg_L` | `Hips` | no | yes | (0.1, 0.0, 0.96) | (0.1, -0.02, 0.52) | LeftUpperLeg |
| 54 | `LowerLeg_L` | `UpperLeg_L` | yes | yes | (0.1, -0.02, 0.52) | (0.1, 0.0, 0.09) | LeftLowerLeg |
| 55 | `Foot_L` | `LowerLeg_L` | yes | yes | (0.1, 0.0, 0.09) | (0.1, -0.14, 0.025) | LeftFoot |
| 56 | `Toes_L` | `Foot_L` | yes | yes | (0.1, -0.14, 0.025) | (0.1, -0.25, 0.02) | LeftToes (optional) |
| 57 | `UpperLeg_R` | `Hips` | no | yes | (-0.1, 0.0, 0.96) | (-0.1, -0.02, 0.52) | RightUpperLeg |
| 58 | `LowerLeg_R` | `UpperLeg_R` | yes | yes | (-0.1, -0.02, 0.52) | (-0.1, 0.0, 0.09) | RightLowerLeg |
| 59 | `Foot_R` | `LowerLeg_R` | yes | yes | (-0.1, 0.0, 0.09) | (-0.1, -0.14, 0.025) | RightFoot |
| 60 | `Toes_R` | `Foot_R` | yes | yes | (-0.1, -0.14, 0.025) | (-0.1, -0.25, 0.02) | RightToes (optional) |
| 61 | `Hip_L_Prop` | `Hips` | no | no | (0.17, 0.0, 1.02) | (0.17, 0.0, 0.9) | not a Mecanim bone |
| 62 | `Hip_R_Prop` | `Hips` | no | no | (-0.17, 0.0, 1.02) | (-0.17, 0.0, 0.9) | not a Mecanim bone |
| 63 | `Tabard_F_01` | `Hips` | no | yes | (0.0, -0.11, 1.02) | (0.0, -0.12, 0.8) | not a Mecanim bone |
| 64 | `Tabard_F_02` | `Tabard_F_01` | yes | yes | (0.0, -0.12, 0.8) | (0.0, -0.125, 0.56) | not a Mecanim bone |
| 65 | `Tabard_B_01` | `Hips` | no | yes | (0.0, 0.11, 1.02) | (0.0, 0.12, 0.8) | not a Mecanim bone |
| 66 | `Tabard_B_02` | `Tabard_B_01` | yes | yes | (0.0, 0.12, 0.8) | (0.0, 0.125, 0.56) | not a Mecanim bone |
