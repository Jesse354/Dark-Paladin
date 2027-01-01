# Dark Paladin: Jan 4 pipeline-test animation spec

Author: Gamma (weapons/combat), for Epsilon (animation). Date: Jan 1, 2027 (MT).
Sources: `combat/Scripts/Data/AttackDefinition.cs`, `combat/Scripts/Data/BowDefinition.cs`, `combat/Scripts/CombatController.cs`, Engy's `ThirdPersonController`, [combat-design.md](combat-design.md), [technique-research.md](technique-research.md), `art/rig/RIG_SPEC.md`, `art/paladin/PALADIN_NOTES.md`.

## Scope and import rules
Animate on the **66-bone `Humanoid_Rig`** (1.855 m character, same proportions in the successor). Sword and axe attach to **`Hand_Prop_R`**, bow to **`Hand_Prop_L`**, stowed weapons to **`Spine_Back_Prop`**. `art/paladin/paladin_game_v005_2.fbx` is only the **current reference mesh**: it is being rebuilt, and the successor keeps the same rig, sockets and proportions. Do not bake anything that depends on that particular mesh. **Re-run every clipping check on the rebuilt mesh.**

Direction: **over-powered crusader, not clunky tank.** Heavy armor, augmented speed. The body moves on the first frame after input, strikes are crisp, and every plant is grounded. The armor shows in how firmly the feet land and how quickly the body stops, not in slow, floaty wind-ups or bouncing.

- All clips: 60 fps, **in-place**, `Animator.applyRootMotion` off, Motion node = None. `Root` stays unmapped and unkeyed at the origin. Import the animation's avatar with **Copy From Other Avatar**, pointing at the character's avatar.
- Body displacement comes only from code: melee through `ICombatMotor.ApplyCombatMotion`, dash through Engy's controller. Never add both. This supersedes the older root-motion wording in section 14 of `combat-design.md`.
- A clip of **N frames** is keyed from **frame 0 to frame N** (duration N/60 s). In Blender, if the timeline starts at 1, add 1 to every frame and set the export range to include both end poses. Do not duplicate the first pose as an extra frame.
- Phase windows are half-open: "frames 10–14" means from the 10 mark up to, but not including, the 14 mark.
- Use linear interpolation, or bake every frame, on planted feet. Unity Humanoid retargeting can still shift feet slightly; check in Unity.

### Conventions
- Coordinates below are **Unity character space** in metres: **+X = character's right, +Y = up, +Z = forward**. Blender conversion: `Blender X = -Unity X`, `Blender Y = -Unity Z`, `Blender Z = Unity Y`.
- **World** foot positions are measured from where the character stood at frame 0, along the fixed starting axes. **Local** positions are what to key into the in-place clip. For every planted foot: **local = world − displacement(frame)**, with the sole at floor height.
- Foot coordinates are `(X, Z)` of the ankle (`Foot_L` / `Foot_R`, rig rest height 0.09 m). The v005.2 reference sabatons sit farther outward than the rig bones; judge contact by the visible sole.
- Yaw: **0°** faces the target; **positive** turns toward the character's right, **negative** toward the left. Chest and hip values are both absolute, not relative to each other.
- Weapon angle: **elevation** of the weapon from the grip toward its tip/head (0° = horizontal forward, +90° = straight up, negative = down), plus the horizontal bearing where needed.
- Weight is given as **left % / right %**. Pose angles, foot placement and weight are animation direction; the gameplay frame counts and distances come from the code and design values listed next.

### Timing values to configure
`AttackDefinition` has generic class defaults (`10 / 4 / 16` frames, `rootMotionDistance = 0.5`, `breaksGuard = false`). There are no saved per-move attack assets yet. Sword light 1 frame counts match those class defaults; its distance, and all axe values, are the per-move values in the tables of `combat-design.md`. **Create the test assets with exactly these values**, or the feet keyed below will slide.

| Clip | Frames | Asset / settings |
|---|---|---|
| `Sword_Light1_Oberhau` | **30** = 10 + 4 + 16 | `Weapon = Sword`, `lightCombo[0]`; `startupFrames 10`, `activeFrames 4`, `recoveryFrames 16`, `rootMotionDistance 0.6`, `breaksGuard false`, `comboWindowStart 0`, `dodgeCancelStart 8`, `switchCancelStart 8` |
| `Axe_Heavy_Overhead` | **74** = 30 + 6 + 38 | `Weapon = Axe`, `heavy`, `strength = Heavy`; `startupFrames 30`, `activeFrames 6`, `recoveryFrames 38`, `rootMotionDistance 0.9`, `breaksGuard true`, `trackingDegrees 15`, `dodgeCancelStart 19`, `switchCancelStart 19` |
| Bow set | **94** for aim-to-exit with no hold, split below | `BowDefinition` defaults |
| Dash, 4 clips | **15** each | Engy's `ThirdPersonController`; `CombatController.dodgeFallbackFrames = 15` |
| Additive hit reaction | **12** (animation-only; code defines no length) | no data asset |

The bow, dash and sword-light timing values are taken from code defaults; check any existing serialized assets, which keep their saved values. `AttackIndex` has no fixed assignments in code: this spec proposes **0** for sword light 1 and **1** for the axe heavy. Set `AttackDefinition.animationIndex` to match.

Melee displacement in `CombatController.TickAttack` is **linear** over startup + active, then zero during recovery:
`D(f) = rootMotionDistance × clamp(f / (startupFrames + activeFrames), 0, 1)`.
While the body is moving, only one foot may be on the ground at a time, and that foot must travel backward in the clip by exactly the distance the code moves the body. A foot marked as lifting leaves the floor immediately after the listed frame; a foot marked as landing is down from that frame onward.

If a melee attack is blocked or parried, `bounceRecoveryFrames` adds **10** frames to recovery (default). This is a gameplay-only extension: hold or stretch the recovery pose for those frames rather than lengthening the base clip.

## Shared guards
**Sword guard G (compact right Vom Tag).** Use this exact pose, copied key for key, at the start and end of every sword clip and at the start and end of all four sword dashes.
- Feet: left `(-0.15, +0.22)`, right `(+0.15, -0.22)`, both flat. Left foot points at the target; right foot turned 45° outward. Knees bent, hips at about 0.93 m. Weight **50 / 50**.
- Hips **+20°**, chest **+35°** (Liechtenauer: turned, with the left side leading). Head turned back so the visor faces the target.
- Sword on **`Hand_Prop_R`**: right hand just under the crossguard, left hand just below the right near the pommel (longsword grip). Hands beside the right shoulder at about 1.55 m, elbows slightly away from the pauldrons. Shoulders relaxed and down.
- Weapon: elevation **+65°**, tip up and slightly back over the right shoulder (bearing about +160°), outside the right pauldron and clear of the helm and cloak. Main edge toward the target.
- Set sword `startGuard` and `endGuard` to `GuardPose.VomTag` for this test clip (the class default `endGuard` is `Pflug`).

**Axe guard A.** Two-handed Dane-axe style, haft attached to `Hand_Prop_R`.
- Feet: left `(-0.16, +0.24)`, right `(+0.16, -0.24)`, wider stance, hips about 0.91 m. Weight **50 / 50**. Hips **+15°**, chest **+25°**.
- Right hand at the butt end; left hand about 0.35 m farther up the haft. Haft runs diagonally up across the front-right of the body, head above and outside the right shoulder. Elevation **+55°**, bearing **+10°**, edge facing forward.

---

## 1. Sword light 1: right Oberhau with passing step
**Clip:** `Sword_Light1_Oberhau`. **Purpose:** first light attack; right high diagonal cut from guard to guard. **Length: 30 frames (0.500 s)**: startup 0–10, active 10–14, recovery 14–30. No loop.

The rear (right) foot passes the left foot as the cut comes down, as in the Oberhau described by Colton in [technique-research.md](technique-research.md). Hips start the turn, chest and shoulders follow, then the arms extend. Because the bound sword has no mass, the reversal is quick, but the body still drives the cut. The clip finishes the cut low on the left, then steps the feet back into the shared sword guard G during recovery, without moving the character backward.

| Frame | Pose | Description | Planted foot | Hip / chest yaw | Weight L/R |
|---:|---|---|---|---|---|
| 0 | Guard G | Exact shared sword guard. | Both | +20° / +35° | 50 / 50 |
| 2 | Drive | Left foot drives into the floor; right foot lifts straight away and starts forward. Hips begin turning toward the target. Left shoulder leads slightly; sword stays beside the right shoulder, wrists turn the edge onto the diagonal. Elevation +75°, bearing +150°. No separate backward wind-up. | Left | +12° / +28° | 100 / 0 |
| 5 | Pass | Right foot passes outside the left, about 6 cm off the floor. Hips and chest square up. Both elbows move forward and away from the pauldrons; hands bring the sword over the right side of the helm, not behind it. Elevation +90°, edge toward −X/−Y diagonal. | Left | 0° / +8° | 100 / 0 |
| 8 | Cut begins | Right foot reaches forward, still off the floor. Chest follows the hips; arms start to extend. Blade at +60°, bearing +45°, above the right shoulder line. | Left | −10° / −5° | 100 / 0 |
| 10 | Pass plant / hit start | Right foot plants firmly in front. Left foot stays back. Hands at upper-chest height, arms mostly extended. Blade **+25°**, bearing **+20°**, true edge leading. | Both | −20° / −18° | 40 / 60 |
| 12 | Through centre | Left foot stays flat on the floor; weight goes onto the right front foot. Arms extended along the cut. Blade crosses the target's centre: **0°**, bearing **0°**. Shoulders down and loose; no shrugging into the helm. | Both | −30° / −35° | 25 / 75 |
| 14 | Finish low left | Blade ends low beside the left knee, **−50°**, bearing **−45°**, hands in front of the left hip and clear of the surcoat. Hips a little lower, about 0.88 m. Right knee bent over the right foot. | Both | −35° / −45° | 20 / 80 |
| 16 | Settle | Torso starts back. Hands draw the sword up along the front, left of centre, clear of the chest: elevation −10°, bearing −20°. | Both | −25° / −30° | 30 / 70 |
| 19 | Left foot forward | Left foot lifts and comes forward, passing to the outside left of the right foot. Sword rises in front of the right shoulder: elevation +40°, bearing +10°. | Right | −10° / −10° | 0 / 100 |
| 21 | Left plant | Left foot plants at its final forward position. Hands continue toward the right shoulder; elevation +70°. | Both | 0° / +5° | 50 / 50 |
| 24 | Right foot reset | Right foot lifts and steps back 0.50 m to its final rear position. Left supports. Sword rotates up and back over the outside of the right shoulder. | Left | +12° / +22° | 100 / 0 |
| 27 | Regather | Right foot planted; both knees settle. Sword at guard angle +65°. | Both | +20° / +33° | 50 / 50 |
| 30 | Guard G | Exact shared sword guard, translated 0.600 m forward in the world; identical to frame 0 in the clip. | Both | +20° / +35° | 50 / 50 |

**Displacement:** `D(f) = 0.600 × f / 14` = **0.04286 m per frame** for frames 0–14; **0.600 m** from 14 to 30. Forward only.

**Foot contacts:**
- **Left:** planted frames **0–16** at world `(-0.15, +0.220)`. Lift after 16; land on **21** at `(-0.15, +0.820)`; planted to **30**.
- **Right:** planted at frame **0** at `(+0.15, −0.220)`, lifts immediately after 0. Land on **10** at `(+0.15, +0.880)`, the passing-step plant, and stay planted through **21**. Lift after 21; land on **27** at `(+0.15, +0.380)`; planted to **30**.
- Between the end of one contact and the start of the next, keep the moving foot clearly off the floor (recommended 4–8 cm).

| Frame | Code displacement D (m) | Left foot: state, world (X, Z) | Left foot: key in clip Z | Right foot: state, world (X, Z) | Right foot: key in clip Z |
|---|---:|---|---:|---|---:|
| 0 | 0.000 | P: (-0.15, +0.220) | +0.220 | P → lifts after this frame: (+0.15, -0.220) | -0.220 |
| 1 | 0.043 | P: (-0.15, +0.220) | +0.177 | air: (+0.15, -0.189) | -0.232 |
| 2 | 0.086 | P: (-0.15, +0.220) | +0.134 | air: (+0.15, -0.106) | -0.191 |
| 3 | 0.129 | P: (-0.15, +0.220) | +0.091 | air: (+0.15, +0.018) | -0.111 |
| 4 | 0.171 | P: (-0.15, +0.220) | +0.049 | air: (+0.15, +0.167) | -0.004 |
| 5 | 0.214 | P: (-0.15, +0.220) | +0.006 | air: (+0.15, +0.330) | +0.116 |
| 6 | 0.257 | P: (-0.15, +0.220) | -0.037 | air: (+0.15, +0.493) | +0.236 |
| 7 | 0.300 | P: (-0.15, +0.220) | -0.080 | air: (+0.15, +0.642) | +0.342 |
| 8 | 0.343 | P: (-0.15, +0.220) | -0.123 | air: (+0.15, +0.766) | +0.423 |
| 9 | 0.386 | P: (-0.15, +0.220) | -0.166 | air: (+0.15, +0.849) | +0.463 |
| 10 | 0.429 | P: (-0.15, +0.220) | -0.209 | **lands**: (+0.15, +0.880) | +0.451 |
| 11 | 0.471 | P: (-0.15, +0.220) | -0.251 | P: (+0.15, +0.880) | +0.409 |
| 12 | 0.514 | P: (-0.15, +0.220) | -0.294 | P: (+0.15, +0.880) | +0.366 |
| 13 | 0.557 | P: (-0.15, +0.220) | -0.337 | P: (+0.15, +0.880) | +0.323 |
| 14 | 0.600 | P: (-0.15, +0.220) | -0.380 | P: (+0.15, +0.880) | +0.280 |
| 15 | 0.600 | P: (-0.15, +0.220) | -0.380 | P: (+0.15, +0.880) | +0.280 |
| 16 | 0.600 | P → lifts after this frame: (-0.15, +0.220) | -0.380 | P: (+0.15, +0.880) | +0.280 |
| 17 | 0.600 | air: (-0.15, +0.282) | -0.318 | P: (+0.15, +0.880) | +0.280 |
| 18 | 0.600 | air: (-0.15, +0.431) | -0.169 | P: (+0.15, +0.880) | +0.280 |
| 19 | 0.600 | air: (-0.15, +0.609) | +0.009 | P: (+0.15, +0.880) | +0.280 |
| 20 | 0.600 | air: (-0.15, +0.758) | +0.158 | P: (+0.15, +0.880) | +0.280 |
| 21 | 0.600 | **lands**: (-0.15, +0.820) | +0.220 | P → lifts after this frame: (+0.15, +0.880) | +0.280 |
| 22 | 0.600 | P: (-0.15, +0.820) | +0.220 | air: (+0.15, +0.843) | +0.243 |
| 23 | 0.600 | P: (-0.15, +0.820) | +0.220 | air: (+0.15, +0.750) | +0.150 |
| 24 | 0.600 | P: (-0.15, +0.820) | +0.220 | air: (+0.15, +0.630) | +0.030 |
| 25 | 0.600 | P: (-0.15, +0.820) | +0.220 | air: (+0.15, +0.510) | -0.090 |
| 26 | 0.600 | P: (-0.15, +0.820) | +0.220 | air: (+0.15, +0.417) | -0.183 |
| 27 | 0.600 | P: (-0.15, +0.820) | +0.220 | **lands**: (+0.15, +0.380) | -0.220 |
| 28 | 0.600 | P: (-0.15, +0.820) | +0.220 | P: (+0.15, +0.380) | -0.220 |
| 29 | 0.600 | P: (-0.15, +0.820) | +0.220 | P: (+0.15, +0.380) | -0.220 |
| 30 | 0.600 | P: (-0.15, +0.820) | +0.220 | P: (+0.15, +0.380) | -0.220 |

The airborne positions in this table are a suggested arc; the animator may adjust them as long as the foot clears the floor and lands on the stated frame. Planted rows must stay exact.

- **Hitbox:** active **10 ≤ f < 14**: enabled at 10, disabled at 14 (4 frames). Blade crosses the centre at about 12.
- **Cancels:** no cancels during startup or active (0–14). **Combo** into sword light 2 or a heavy finisher: **14–30**. **Dash:** **22–30**. **Weapon switch:** **22–30**. **Parry:** **22–30**. Input buffer is 12 frames. At 30, return to idle.
- **Animator:** `Weapon` = 0, `AttackIndex` = 0, `ComboIndex` = 0, trigger **`AttackTrigger`**. `CombatState` = 1 (startup), 2 (active), 3 (recovery), then 0 (idle). `AttackPhase` = 0, 1, 2. Enter with a 0-frame or very short transition for this test so the feet start in sync. A combo or dash exits through the next action's trigger.

---

## 2. Axe heavy overhead: guard-breaking cleave
**Clip:** `Axe_Heavy_Overhead`. **Purpose:** committed two-handed overhead cleave that breaks a frontal guard. **Length: 74 frames (1.233 s)**: startup 0–30, active 30–36, recovery 36–74. No loop.

Based on the Dane-axe overhead in [technique-research.md](technique-research.md): the body drives the haft through a long vertical arc. The 30-frame startup is still forward pressure: the paladin raises the axe while stepping in, and does not hang at the top. The axe asset is held by `Hand_Prop_R`; the left hand slides along the haft, which can be done with left-hand two-bone IK to a child transform on the haft.

| Frame | Pose | Description | Planted foot | Hip / chest yaw | Weight L/R |
|---:|---|---|---|---|---|
| 0 | Axe guard A | Exact axe guard. | Both | +15° / +25° | 50 / 50 |
| 4 | First drive | Left foot pushes; right foot lifts and moves forward. Hips and chest turn slightly right. Both hands start lifting the haft on the right side of the body. Elevation +70°. | Left | +18° / +30° | 100 / 0 |
| 12 | Right plant | Right foot lands nearly beside where the body will pass, still to the right. Left hand slides down the haft toward the right hand, leaving about 15–20 cm between them. Hands at forehead height; axe head above, elevation +90°. | Both | +15° / +30° | 40 / 60 |
| 20 | Raise | Left foot is travelling forward. Right leg supports a slightly lowered body. Axe head goes up and a little behind the head, to the **right** of the helm, elevation +115° (past vertical), bearing +10°. Keep the haft outside the right pauldron and in front of the cloak. Torso upright, only a slight backward arch. | Right | +10° / +25° | 0 / 100 |
| 26 | Top, already falling | No hold at the top: hips begin driving forward while the axe is still high. Hands above the forehead, elbows bent outward. Axe at +100°, edge pointing down the cutting plane. | Right | 0° / +12° | 0 / 100 |
| 30 | Committed plant / hit start | Left foot stamps down hard in front. Right foot lifts immediately after this frame to avoid sliding. Hips drop to about 0.84 m. Arms extend; axe head **+55°**, bearing 0°, on the centre line. | Both at 30, then left | −5° / 0° | 60 / 40 at 30 |
| 33 | Impact | Core reaches full extension. Torso leans forward about 20°; chest square. Axe **0°**, bearing **0°**, edge aligned vertically, at about chest height of a target. Left knee bent, not past the toes by much. | Left | −10° / −5° | 100 / 0 |
| 36 | Low finish | Right foot lands at its final rear position. Axe continues down to **−65°**, bearing 0°; head stops about 0.25–0.35 m above the floor in front, without striking it. Hips about 0.82 m; shoulders down. | Both | −10° / −8° | 65 / 35 |
| 42 | Absorb | Brief grounded stop; knees absorb the impact, axe stays low. No bounce upward. | Both | −8° / −5° | 60 / 40 |
| 50 | Recover | Hips and chest rise; hands pull the haft back and upward. Left hand begins sliding up the haft. Axe **−30°**. | Both | 0° / +5° | 55 / 45 |
| 60 | Restore grip | Axe back to about +25°, bearing +5°, in front-right of the body. Left hand reaches its guard position. | Both | +10° / +15° | 50 / 50 |
| 68 | Near guard | Axe +50°, shoulders level, hips nearly at 0.91 m. | Both | +15° / +23° | 50 / 50 |
| 74 | Axe guard A | Exact axe guard, 0.900 m forward in the world; identical to frame 0 in the clip. | Both | +15° / +25° | 50 / 50 |

**Displacement:** `D(f) = 0.900 × f / 36` = **0.025 m per frame** for frames 0–36; **0.900 m** from 36 to 74. Forward only.

**Foot contacts:**
- **Left:** planted frames **0–12** at `(-0.16, +0.240)`. Lift after 12; land hard on **30** at `(-0.16, +1.140)`; planted through **74**.
- **Right:** planted at frame **0** at `(+0.16, −0.240)`; lift immediately after 0. Land on **12** at `(+0.16, +0.400)`; planted through **30**. Lift after 30; land on **36** at `(+0.16, +0.660)`; planted through **74**.
- This is a gathering sequence: the feet overlap in forward position only while moving, and always keep separate left and right tracks.

| Frame | Code displacement D (m) | Left foot: state, world (X, Z) | Left foot: key in clip Z | Right foot: state, world (X, Z) | Right foot: key in clip Z |
|---|---:|---|---:|---|---:|
| 0 | 0.000 | P: (-0.16, +0.240) | +0.240 | P → lifts after this frame: (+0.16, -0.240) | -0.240 |
| 1 | 0.025 | P: (-0.16, +0.240) | +0.215 | air: (+0.16, -0.227) | -0.252 |
| 2 | 0.050 | P: (-0.16, +0.240) | +0.190 | air: (+0.16, -0.193) | -0.243 |
| 3 | 0.075 | P: (-0.16, +0.240) | +0.165 | air: (+0.16, -0.140) | -0.215 |
| 4 | 0.100 | P: (-0.16, +0.240) | +0.140 | air: (+0.16, -0.074) | -0.174 |
| 5 | 0.125 | P: (-0.16, +0.240) | +0.115 | air: (+0.16, +0.001) | -0.124 |
| 6 | 0.150 | P: (-0.16, +0.240) | +0.090 | air: (+0.16, +0.080) | -0.070 |
| 7 | 0.175 | P: (-0.16, +0.240) | +0.065 | air: (+0.16, +0.159) | -0.016 |
| 8 | 0.200 | P: (-0.16, +0.240) | +0.040 | air: (+0.16, +0.234) | +0.034 |
| 9 | 0.225 | P: (-0.16, +0.240) | +0.015 | air: (+0.16, +0.300) | +0.075 |
| 10 | 0.250 | P: (-0.16, +0.240) | -0.010 | air: (+0.16, +0.353) | +0.103 |
| 11 | 0.275 | P: (-0.16, +0.240) | -0.035 | air: (+0.16, +0.387) | +0.112 |
| 12 | 0.300 | P → lifts after this frame: (-0.16, +0.240) | -0.060 | **lands**: (+0.16, +0.400) | +0.100 |
| 13 | 0.325 | air: (-0.16, +0.248) | -0.077 | P: (+0.16, +0.400) | +0.075 |
| 14 | 0.350 | air: (-0.16, +0.271) | -0.079 | P: (+0.16, +0.400) | +0.050 |
| 15 | 0.375 | air: (-0.16, +0.307) | -0.068 | P: (+0.16, +0.400) | +0.025 |
| 16 | 0.400 | air: (-0.16, +0.354) | -0.046 | P: (+0.16, +0.400) | 0.000 |
| 17 | 0.425 | air: (-0.16, +0.410) | -0.015 | P: (+0.16, +0.400) | -0.025 |
| 18 | 0.450 | air: (-0.16, +0.473) | +0.023 | P: (+0.16, +0.400) | -0.050 |
| 19 | 0.475 | air: (-0.16, +0.542) | +0.067 | P: (+0.16, +0.400) | -0.075 |
| 20 | 0.500 | air: (-0.16, +0.615) | +0.115 | P: (+0.16, +0.400) | -0.100 |
| 21 | 0.525 | air: (-0.16, +0.690) | +0.165 | P: (+0.16, +0.400) | -0.125 |
| 22 | 0.550 | air: (-0.16, +0.765) | +0.215 | P: (+0.16, +0.400) | -0.150 |
| 23 | 0.575 | air: (-0.16, +0.838) | +0.263 | P: (+0.16, +0.400) | -0.175 |
| 24 | 0.600 | air: (-0.16, +0.907) | +0.307 | P: (+0.16, +0.400) | -0.200 |
| 25 | 0.625 | air: (-0.16, +0.970) | +0.345 | P: (+0.16, +0.400) | -0.225 |
| 26 | 0.650 | air: (-0.16, +1.026) | +0.376 | P: (+0.16, +0.400) | -0.250 |
| 27 | 0.675 | air: (-0.16, +1.073) | +0.398 | P: (+0.16, +0.400) | -0.275 |
| 28 | 0.700 | air: (-0.16, +1.109) | +0.409 | P: (+0.16, +0.400) | -0.300 |
| 29 | 0.725 | air: (-0.16, +1.132) | +0.407 | P: (+0.16, +0.400) | -0.325 |
| 30 | 0.750 | **lands**: (-0.16, +1.140) | +0.390 | P → lifts after this frame: (+0.16, +0.400) | -0.350 |
| 31 | 0.775 | P: (-0.16, +1.140) | +0.365 | air: (+0.16, +0.419) | -0.356 |
| 32 | 0.800 | P: (-0.16, +1.140) | +0.340 | air: (+0.16, +0.467) | -0.333 |
| 33 | 0.825 | P: (-0.16, +1.140) | +0.315 | air: (+0.16, +0.530) | -0.295 |
| 34 | 0.850 | P: (-0.16, +1.140) | +0.290 | air: (+0.16, +0.593) | -0.257 |
| 35 | 0.875 | P: (-0.16, +1.140) | +0.265 | air: (+0.16, +0.641) | -0.234 |
| 36 | 0.900 | P: (-0.16, +1.140) | +0.240 | **lands**: (+0.16, +0.660) | -0.240 |
| 37 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 38 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 39 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 40 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 41 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 42 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 43 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 44 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 45 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 46 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 47 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 48 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 49 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 50 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 51 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 52 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 53 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 54 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 55 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 56 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 57 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 58 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 59 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 60 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 61 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 62 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 63 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 64 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 65 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 66 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 67 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 68 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 69 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 70 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 71 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 72 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 73 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |
| 74 | 0.900 | P: (-0.16, +1.140) | +0.240 | P: (+0.16, +0.660) | -0.240 |

As with the sword, airborne positions may be adjusted; planted rows are exact.

- **Hitbox:** active **30 ≤ f < 36**: enabled at 30, disabled at 36 (6 frames), with `breaksGuard = true`.
- **Cancels:** no cancels during **0–36**, and a heavy attack has no combo window. **Dash: 55–74. Weapon switch: 55–74. Parry: 55–74**, using the configured 19-frame offsets (half of 38). Note: if the axe asset is left at the class-default `dodgeCancelStart = 8` and `switchCancelStart = 8`, dash and switch would open at frame **44** instead; parry would still open at 55. At 74, return to idle.
- **Animator:** `Weapon` = 1, `AttackIndex` = 1, `ComboIndex` = 0, trigger **`AttackTrigger`**. `CombatState` = 1, 2, 3, then 0. `AttackPhase` = 0, 1, 2.

---

## 3. Bow: draw, anchor, hold, release, recover
**Purpose:** left-handed bow hold, right-handed draw, on `Hand_Prop_L`. Side-on stance, steady bow arm, fixed anchor at the face, and a release in which the drawing hand opens and continues backward ([technique-research.md](technique-research.md), archery sources).

Deliver separate clips so the hold can last as long as the player holds the trigger:

| Clip | Length (frames) | Timeline frame | Source |
|---|---:|---|---|
| `Bow_EnterAim` | **12** | 0–12 | `enterAimFrames` |
| `Bow_Nock` | **10** | 12–22 | `nockFrames` |
| **`Bow_Draw`** | **48 (0.800 s)** | 22–70 | `fullDrawFrames` |
| `Bow_Hold` | **24** loop (animation-only) | variable | no code duration; cosmetic sway grows after `steadyHoldSeconds` = 4 s (240 f) |
| `Bow_Release` | **14** = 2 + 12 | 70–84 before hold | `releaseFrames` + `followThroughFrames` |
| `Bow_ExitAim` | **10** | 84–94 before hold | `exitAimFrames` |

Full sequence with no hold: **94 frames**, of which draw + release + follow-through + exit = **72 frames**. The main draw-to-recover set is `Bow_Draw`, `Bow_Hold`, `Bow_Release` and `Bow_ExitAim`. `AimToFullDrawFrames` = 12 + 10 + 48 = **70**.

### Bow stance and two-bone IK
- Both feet stay planted for the whole shot. World = local. Left foot **`(-0.13, +0.22)`**, right foot **`(+0.17, −0.20)`**; knees soft, weight **50 / 50**. Hips **+55°**, chest **+75°** when aiming, so the **left shoulder points at the target**. Head turns back toward the target.
- Bow-ready pose at the start and end: same feet, hips **+20°**, chest **+25°**, bow hanging in the left hand beside the left thigh, outside the surcoat. Turn into the aiming stance during `Bow_EnterAim` by rotating hips and chest only, with a small pivot of each foot over its ball if needed; do not translate the feet.
- All IK coordinates below are starting positions for the aiming pose. Measure them on `Humanoid_Rig` and adjust to fit the helm. Chain and target names below are **proposed test objects**, not existing code.

| Target | Two-bone chain | Position and behaviour |
|---|---|---|
| `IK_BowHand` | `UpperArm_L → LowerArm_L → Hand_L` | Left arm almost straight toward the target, elbow still slightly soft. Place the wrist so that **`Hand_Prop_L`**, and therefore the bow grip, is at about **(−0.03, 1.55, +0.62)**. Bow vertical, upper limb up; the bow remains parented to `Hand_Prop_L`. Elbow hint: below and slightly outside the left elbow, about (−0.35, 1.35, +0.35). |
| `Bow_StringNock` | drives `IK_StringHand` | Child transform on the bow. At rest it is about 0.17 m behind the grip, toward the paladin: **(−0.03, 1.55, +0.45)**. Previous superseded/provisional path (provisional — pending Jesse approval of side-on poses): move it toward the anchor by `BowDraw` (t = f / 48) on the curved path in Unity character space: `string = lerp(rest, anchor, t) + (0.035, 0, 0) * 4 * t * (1 - t)`. At mid-draw this is 3.5 cm toward the character's right (bow-local +Y). The arrow nock follows this point; the arrow runs from here past the bow hand toward the target. |
| `IK_StringHand` | `UpperArm_R → LowerArm_R → Hand_R` | Right index, middle and ring fingers hook the string. Offset the wrist target so the **fingertips/hook**, not the wrist, meet `Bow_StringNock`. `Hand_Prop_R` is roughly 5 cm beyond `Hand_R`. Elbow hint: behind and slightly outside the right shoulder, about **(+0.55, 1.55, −0.30)**, keeping the right elbow near arrow height. |

**Anchor point:** the right draw hand ends clear of the right side of the great helm. Parent `IK_BowAnchor` to **`Head`**. **Superseded/provisional anchor (Jan 1, 2027; provisional — pending Jesse approval of side-on poses):** **(+0.235, 1.565, +0.11)** in character space while aiming, from Epsilon's art commit `fd7b00b`. It replaces (+0.115, 1.565, +0.03), where the v006 gauntlet penetrated the helm. On v006 the gauntlet now clears the helm by about 22 mm. In bow-root space the full-draw nock is (0.510, 0.265, 0.015) m: 0.431 m from the resting string, within `maxDrawLength` 0.65 m and `maxDrawFromGrip` 0.80 m, with an outer limb bend of about 19.914°. Hold stays at this anchor, while the bow hand breathes by up to 3 mm. At frame 48 of the draw, the string, arrow nock and anchor coincide. Keep the nock close to the bow plane (bow-local y ≈ 0); the y offsets of this and earlier anchors were an alignment error. Do not treat this anchor or the side-on key poses in art `349327b` as approved.

The right arm from shoulder to wrist is about 0.56 m (0.30 + 0.26 m), so check both hands can reach their targets without locking or stretching. Set `BowController.arrowSpawn` to a child at the bow's arrow rest, (0, −0.035, 0) m local to `Hand_Prop_L`, so the spawned arrow matches the visual one.

**Bow attachment (art commit `bcb9934`, Jan 1, 2027):** the backwards bow came from the baked left-hand animation, which Epsilon corrected. The rig is unchanged. Attach the bow to `Hand_Prop_L` with identity local rotation; do not add a 180° rotation. The upper limb is socket +Z, the target direction is −X, and the string rest is at (+0.17, 0, 0) m. The arrow rest is at (0, −0.035, 0) m, 3.5 cm to the archer's left of the riser. The nock contact point is the midpoint of `Index_03_R` and `Middle_03_R`. These values are set by the pipeline-test presets and are the defaults of `BowStringRig`.

| Clip frame | Pose | Description | Planted feet | Hip / chest yaw | Weight L/R |
|---|---|---|---|---|---|
| EnterAim 0 | Bow ready | Bow in left hand at the left side; right hand relaxed near the right hip. | Both | +20° / +25° | 50 / 50 |
| EnterAim 12 | Aim raised | Left arm rises forward to shoulder height; chest turns side-on. Bow vertical (+90°). Right hand moves toward the string in front of the chest. Bow-hand IK 0 → 1. | Both | +55° / +75° | 50 / 50 |
| Nock 5 | Nocking | Right hand brings the arrow to the string. Shoulders level and down. | Both | +55° / +75° | 50 / 50 |
| Nock 10 / Draw 0 | Nocked | Right fingers on `Bow_StringNock` at rest. String-hand IK reaches 1 by this frame. `BowDraw` = 0. Left arm steady. | Both | +55° / +75° | 50 / 50 |
| Draw 12 | Early draw | `BowDraw` = 0.25. Right hand pulls straight back along the arrow line. Left shoulder blade set; bow hand does not drift. | Both | +55° / +75° | 50 / 50 |
| Draw 24 | Half draw | `BowDraw` = 0.50. Right hand halfway along its path; right elbow travels back and outward at shoulder height. Chest stays square to its side-on line. | Both | +55° / +77° | 50 / 50 |
| Draw 36 | Late draw | `BowDraw` = 0.75. Right hand approaches the face; shoulder blades draw together. Neck stays steady. | Both | +55° / +80° | 50 / 50 |
| Draw 48 | **Anchor** | `BowDraw` = 1. String hand exactly at `IK_BowAnchor`. Bow +90°, left arm firm. | Both | +55° / +80° | 50 / 50 |
| Hold 0–24 | Hold | Loop. Same anchor; only breathing-sized motion, a few millimetres. Keep both IK weights at 1. First and last poses identical. | Both | +55° / +80° | 50 / 50 |
| Release 0 | Release | String hand opens **at the anchor**; the arrow is already fired by code at the start of this state. String-hand IK 1 → 0 over 2 frames; string snaps forward to rest. | Both | +55° / +80° | 50 / 50 |
| Release 2 | Loosed | Fingers fully open; right hand has started backward past the right jaw, about 5 cm behind the anchor. | Both | +55° / +80° | 50 / 50 |
| Release 8 | Follow-through | Right hand about 12–15 cm behind the anchor, beside the right side of the helm, clear of neck spikes and cloak. Left arm and bow remain aimed; bow-hand IK stays 1. | Both | +55° / +80° | 50 / 50 |
| Release 14 | End follow-through | Hold the follow-through silhouette. This pose must also blend back to Draw 0 if the player keeps aiming. | Both | +55° / +78° | 50 / 50 |
| ExitAim 10 | Bow ready | Bow-hand IK 1 → 0. Left arm lowers the bow; right hand returns to the hip. Exact bow-ready pose. | Both | +20° / +25° | 50 / 50 |

**Displacement:** **0 m on every frame** of every bow clip. Both feet planted throughout. If the player moves while aiming, locomotion moves the character at `aimMoveScale` = 0.45; play these bow clips on an upper-body layer in that case, or use the full-body version only for the stationary test.

- **Hitbox:** the bow has no melee hitbox. The arrow is launched by `BowController.Release` in the same update that the release is detected, at **Release frame 0**, and can hit thereafter while the arrow is flying. Minimum draw is 30%: releasing before **14.4 frames** of draw cancels the shot.
- **Cancels:** **dash can cancel at any frame** of aim, nock, draw, hold, release and follow-through; before release it cancels the shot. Releasing aim exits. There is no parry with the bow. Weapon switching is available only in idle.
- **Partial draw:** the player can release at any point from 14.4 to 48 draw frames. Drive `Bow_Draw` with `BowDraw` (manual/normalized time) so the pose matches the draw fraction, and blend into `Bow_Release` from wherever the hand is.
- **Animator:** `Weapon` = 2. `IsAiming` = true enters `Bow_EnterAim` → `Bow_Nock` (`CombatState` = 10). `CombatState` = 11 plays `Bow_Draw`; `BowDraw` (float, 0–1) controls it. Go to `Bow_Hold` when `BowDraw` ≥ 1. **`BowReleaseTrigger`** plays `Bow_Release` (`CombatState` = 12); it fires only if an arrow was actually shot. If still aiming after follow-through, `CombatState` returns to 11 and the bow draws again. Otherwise `IsAiming` = false and `CombatState` = 0 play `Bow_ExitAim`.
- **Code notes:** the controller does not time `enterAimFrames` and `nockFrames` separately; it stays in `CombatState` 10 for their combined 22 frames. `ExitBow` returns to idle immediately and does not wait for `exitAimFrames`, so `Bow_ExitAim` is a 10-frame visual return that can be interrupted. For a cancelled short draw, `CombatState` still becomes 12 but `BowReleaseTrigger` does not fire: return the hand to the string or lower the bow using `CombatState` and `IsAiming`. None of the bow IK described here exists in the combat code yet; set it up for the test (for example with an `OnAnimatorIK` pass on the base layer, IK Pass enabled).

---

## 4. Dash: four directions
**Clips:** `Dash_F`, `Dash_B`, `Dash_L`, `Dash_R`. **Purpose:** divine-augmentation dodge. **Length: 15 frames each (0.250 s).** Owned by Engy: **3.0 m**, initial speed **16 m/s**, easing to 50% (8 m/s). **This is not a roll:** the paladin stays upright and low, never tucks, never touches the ground with hands or shoulders.

Every direction starts and ends in the shared sword guard G and keeps the face toward the target. `DashX` / `DashY` are relative to the character: forward **(0, +1)**, back **(0, −1)**, left **(−1, 0)**, right **(+1, 0)**.

| Frame | Time (s) | Code displacement along dash (m) | Notes |
|---:|---:|---:|---|
| 0 | 0.000 | 0.000 | Push-off; vulnerable |
| 1 | 0.017 | 0.262 | Both feet leave the ground after push-off |
| 2 | 0.033 | 0.516 | i-frames already on (from 1.8) |
| 3 | 0.050 | 0.760 |  |
| 4 | 0.067 | 0.996 | i-frames |
| 5 | 0.083 | 1.222 | i-frames |
| 6 | 0.100 | 1.440 | i-frames |
| 7 | 0.117 | 1.649 | i-frames |
| 8 | 0.133 | 1.849 | i-frames |
| 9 | 0.150 | 2.040 | i-frames |
| 10 | 0.167 | 2.222 | i-frames |
| 11 | 0.183 | 2.396 | i-frames ended at 10.8; vulnerable |
| 12 | 0.200 | 2.560 |  |
| 13 | 0.217 | 2.716 | Braking foot lands |
| 14 | 0.233 | 2.862 | Second foot lands |
| 15 | 0.250 | 3.000 | End; guard |

Curve: `D(t) = 16t − 16t²` metres, with `t = f / 60`, from integrating `v(t) = 16 × (1 − 0.5 × t / 0.25)`. This is the continuous curve named by Engy's values, totalling 3.000 m. The controller advances in discrete steps, so record the actual path in Unity and compare it before signing off the foot plants.

| Frame | Pose | Forward | Planted foot | Hip / chest yaw | Weight L/R |
|---:|---|---|---|---|---|
| 0 | Guard G / push-off | Exact sword guard; both feet begin loading. Movement starts now, with no crouch before it. | Both, only at 0 | +20° / +35° | 50 / 50 |
| 1 | Explosive push-off | Right rear leg drives straight back off its ball; left knee comes up and forward. Hips drop to about 0.80 m. Torso leans forward 25–30°. Sword stays in guard relative to the chest. Shoulders drive forward. | None by frame 1 | +10° / +20° | 0 / 100 until right lifts |
| 4 | Low braced travel | Both feet off the floor, no more than 10–15 cm high. Left leg forward, right leg extended behind. Torso low, core braced; head up toward the target. Sword held close in front-right, elevation +55°, clear of the cloak. | None | +5° / +15° | airborne |
| 8 | Bracing | Left foot reaches ahead to brake; right leg begins to tuck under the body. Torso starts to rise. | None | +10° / +20° | airborne |
| 11 | Brake approach | Left foot is just above the floor, reaching toward its landing point. Torso starts to rise. The body is vulnerable from here. | None | +15° / +28° | airborne |
| 13 | Brake plant | Left foot lands in its final world position. Knee bends to absorb the stop; hips about 0.84 m, shifted slightly toward the left foot. | Left | +18° / +30° | 100 / 0 |
| 14 | Second plant | Right foot lands in its final world position. Body rises quickly; sword returns to guard. | Both | +20° / +33° | 60 / 40 |
| 15 | Guard G | Exact shared sword guard, 3.000 m away in the world. | Both | +20° / +35° | 50 / 50 |

On frames 0–1 the push-off foot is in contact for less than one frame. Key both feet as leaving the ground immediately after frame 0, with the push leg visually extended; do not hold a foot flat while the body travels.

| Direction | Push-off | Low braced travel (frames 3–9) | Planting | Hip / chest yaw at frame 4 | Weapon |
|---|---|---|---|---|---|
| `Dash_F` (0, +1) | Right foot pushes backward | Lean forward 25–30°; left leg leads | Left at 13, right at 14 | +5° / +15° | Held in front-right, +55° |
| `Dash_B` (0, −1) | Left front foot pushes against the floor to drive the body backward | Torso stays upright to slightly back (10°), hips about 0.81 m; right leg reaches backward, left leg follows close to the floor. **Accepted:** lower the hips to **0.79 m at frame 13** so the right foot reaches its braking plant | Right at 13, left at 14 | +20° / +30° | Sword brought slightly forward, point toward target, +30°, to cover the front |
| `Dash_L` (−1, 0) | Right foot pushes to drive the body left | Hips drop to 0.80 m; torso leans 20° to the left. Left leg leads sideways, right leg extends; **legs never cross** | Left at 13, right at 14 | +10° / +25° | Sword stays on the right side, +65°, clear of the surcoat |
| `Dash_R` (+1, 0) | Left foot pushes to drive the body right | Hips drop to 0.80 m; torso leans 20° to the right. Right leg leads sideways, left leg extends; **legs never cross** | Right at 13, left at 14 | +25° / +40° | Sword held higher and closer to the centre, +80°, so it does not swing into the side or cloak |

All four use the same frame beats: frame 0 guard, 1 push-off, 4 and 8 travel, 13 braking plant, 14 second plant, 15 guard. For the back and side clips, the foot that pushes off at the start is the one listed; it leaves the floor within the first frame.

**Foot contacts.** The braking foot lands on **13** directly at its final world position: initial world position + 3.000 m along the dash. The second foot lands on **14**, also at its own final world position. From landing to 15 the body still moves, so both feet must move backward relative to the character by exactly the remaining displacement.

| Direction | Braking foot lands at frame 13: world (X, Z) | Braking foot keyed local at 13 → 15 | Second foot lands at frame 14: world (X, Z) | Second foot keyed local at 14 → 15 | Final guard, both feet at frame 15 (world) |
|---|---|---|---|---|---|
| F | Left: (-0.150, +3.220) | (-0.150, +0.504) → (-0.150, +0.220) | Right: (+0.150, +2.780) | (+0.150, -0.082) → (+0.150, -0.220) | L (-0.150, +3.220), R (+0.150, +2.780) |
| B | Right: (+0.150, -3.220) | (+0.150, -0.504) → (+0.150, -0.220) | Left: (-0.150, -2.780) | (-0.150, +0.082) → (-0.150, +0.220) | L (-0.150, -2.780), R (+0.150, -3.220) |
| L | Left: (-3.150, +0.220) | (-0.434, +0.220) → (-0.150, +0.220) | Right: (-2.850, -0.220) | (+0.012, -0.220) → (+0.150, -0.220) | L (-3.150, +0.220), R (-2.850, -0.220) |
| R | Right: (+3.150, -0.220) | (+0.434, -0.220) → (+0.150, -0.220) | Left: (+2.850, +0.220) | (-0.012, +0.220) → (-0.150, +0.220) | L (+2.850, +0.220), R (+3.150, -0.220) |

Key every frame from 13 to 15 for a planted foot using `local = final world − D(f)`. At frame 15, both feet are back at the guard's local positions.

- **Hitbox:** none; the dash does not damage.
- **i-frames:** **0.03–0.18 s**, that is **frame 1.8 to frame 10.8** (approximately frames 2–11). Frames before 1.8 are vulnerable, as are the last 0.07 s (**10.8–15**) and the plant.
- **Cancels:** no attack, parry or dash cancel during frames **0–15**. `CanDodge()` is false throughout the dodge. At 15, combat returns to idle, where attacks and parries are available. Another dash is available only after Engy's **0.35 s (21 frame)** cooldown, which starts at frame 15: **36 frames** after this dash began.
- **Animator:** Engy's `ThirdPersonController` sets **`DashX`** and **`DashY`** and fires trigger **`Dash`**. Use a 2D blend tree with the four clips at the positions above. `CombatState` = 7 during the dash, then 0. Use Engy's controller as the only driver; do not also fire `CombatAnimatorBridge.PlayDash`, or the trigger repeats. Enter the dash in 0 frames for the test, or at most 1–2 frames.

---

## 5. Additive light hit reaction, upper body
**Clip:** `HitReact_Light_Front_Add`. **Purpose:** a short flinch when the paladin takes a light hit from the front that does not break poise. It layers over guards, attacks and bow poses without interrupting them.

**Length: 12 frames (0.200 s).** The code defines no duration for a light hit reaction; 12 frames is an authoring choice for this test. It is separate from `PoiseComponent.staggerFrames` (45), which drives the full stagger. No loop.

Set up an **Additive** layer with an upper-body avatar mask: Spine, Chest, UpperChest, both shoulders, both arms, Neck and Head on; Root, Hips, legs, feet and IK off. In the clip import settings, set Additive Reference Pose to this clip's frame 0.

| Frame | Pose | Description | Planted foot | Hip / chest yaw | Weight L/R |
|---:|---|---|---|---|---|
| 0 | Neutral reference | Neutral upper body, zero additive offset. Shown here over sword guard G for reference. | Base clip | base / base (G: +20° / +35°) | base |
| 2 | Impact | Chest snaps back about **8°** and turns **10°** farther to the right, as from a frontal blow on the upper left chest. Right shoulder draws back; left shoulder rises slightly. Elbows bend a little; hands keep the grip. Head follows with a small backward tilt, limited by the helm and gorget. | Base clip, unchanged | base / **base +10°** | base |
| 4 | Peak | Chest backward tilt **10°**. Upper arms stay close enough that the weapon doesn't swing behind the shoulder or into the cloak. Weapon deviation no more than about 10° from the base pose. | Base clip, unchanged | base / **base +12°** | base |
| 7 | Counter | Paladin regains control; chest tilt 4°, shoulders settle. | Base clip, unchanged | base / **base +5°** | base |
| 10 | Nearly neutral | Chest tilt 1°. | Base clip, unchanged | base / **base +1°** | base |
| 12 | Neutral reference | Exact zero offset, identical to frame 0. | Base clip, unchanged | base / base | base |

- **Displacement:** **0 m** on every frame. Hips, legs and feet are not affected; the base clip's feet remain planted or move as that clip specifies.
- **Hitbox:** none of its own. If layered over an attack, that attack's hitbox timing is unchanged.
- **Cancels:** none; this clip does not change the combat state or block any cancel. The base action's cancel windows still apply. A stagger (`StaggerTrigger`), guard break or dash should drop the additive layer to zero within 1–2 frames. A second light hit may restart this flinch.
- **Animator:** trigger **`HitTrigger`**, with **`HitDirection` = 0** (front; other values are 1 back, 2 left, 3 right). These are set by `CombatController.NotifyHitReaction` → `CombatAnimatorBridge.PlayHitReaction`. No combat code currently calls `NotifyHitReaction` automatically, so wire `Hurtbox.HitResolved` for non-staggering paladin hits, or fire the trigger manually in the test. While aiming the bow, reduce this layer's weight so the string hand stays near the string, or let bow IK override the arms.

---

### Limb bend and constant string length (Jesse, Jan 1, 2027)
"the overall length of the string should not change. Instead, the wood of the bow should bend like a real bow." The bow clips do not animate the bow's limb bones or `Bow_Nock`. `BowStringRig` bends `Bow_Limb_Top_01/02` and `Bow_Limb_Bottom_01/02` in `LateUpdate` so the two string segments keep their rest total length (1.44 m on the proxy bow) while the nock follows the live draw hand; moving `IK_BowAnchor` needs no code change. The bow frame and bend axis are captured once at brace from the bone positions, independent of the FBX axis conversion. Use Epsilon's confirmed 55/45 split. Release returns the nock to brace in 2 frames (60 fps), then rebounds toward the archer along the line from the grip through the resting nock, ending by frame 14. See the README section "Limb bend".

Delivery note (Jan 1, 2027): reviewed the 14 clips in art commit `99df3f7`. Frame counts and foot plants match this spec. In Unity, the string and the visual arrow during the draw are driven by `BowStringRig`: `Bow_Nock` for the skinned bow, or a LineRenderer using `Bow_Tip_Top` and `Bow_Tip_Bottom` for a placeholder bow.

## Checklist: verify in Unity
- [ ] **Setup:** import on the Humanoid avatar; `Root` unmapped; 66-bone `Humanoid_Rig`; Apply Root Motion off; each clip's length matches this spec at 60 fps. Confirm the test `AttackDefinition` assets use the values in the timing table.
- [ ] **Foot sliding:** on a flat grid floor, record each clip at 60 fps. No planted foot should drift more than about 1–2 cm, sink, or float. Check sword frames, axe contact at 30, all four dash plants, and blends into and out of guard. Check that the measured body displacement is 0.600 m, 0.900 m and 3.000 m.
- [ ] **Socket alignment:** sword and axe grip sit in the right palm at `Hand_Prop_R`; bow grip sits in the left palm at `Hand_Prop_L`; stowed weapons align on `Spine_Back_Prop`. Edges point along the cut, and the left hand stays on the axe haft.
- [ ] **Bow IK:** string hand stays on the string through the draw, reaches the same anchor at draw frame 48, and releases cleanly; the spawned arrow starts where the visual arrow is.
- [ ] **Clipping:** check every clip, including blends, for weapons passing through the **surcoat, cloak, tabard, pauldrons, helm and neck spikes**. Pay particular attention to the raised axe, the low sword finish, the bow string hand and the side dashes. **Re-run all clipping checks on the rebuilt mesh**; results on `paladin_game_v005_2.fbx` do not carry over.
- [ ] **Timing and layers:** hitboxes and arrow release line up with the listed frames; cancel windows open on the listed frames; the additive reaction leaves the legs unchanged and returns to zero.
