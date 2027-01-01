# Dark Paladin: combat system design (starting numbers)

Author: Gamma (weapons/combat). Dec 31, 2026, after jam kick-off.
Status: starting numbers for review. Locked by Jesse at 11:23 PM MT: no resource meter for basic combat; lock-on auto-engages at combat start; dodge is a fast dash; full bow draw is 0.8 s. Locked constraints: realistic weapon movement; bound sword, axe and bow; no invented paladin powers; no outside assets. Enemy weaknesses below are the breakdown's **proposal** until Jesse sends his list.

Companion docs: [technique-research.md](technique-research.md), [../README.md](../README.md).

## 1. Ownership boundaries
- **Health, damage application, death, i-frames on Health:** Michael's shared `Health`. Combat does **not** implement health. Hurtboxes resolve block, parry, dodge, weakness and poise, then call `ClankerStudios.DarkPaladin.Core.IDamageable.TakeDamage(DamageInfo)` with the resolved amount. Health exposes `BeginInvulnerable()`/`EndInvulnerable()`, driven by Engy's dodge events, not by combat.
- **Poise and stagger:** combat (`PoiseComponent`), for the paladin and enemies. Enemy AI (Cortana) only subscribes to `Staggered`, `GuardBroken`, `Parried` and `PoiseRecovered`.
- **Movement, controller, camera, dodge movement and dodge i-frame events:** Engy. Combat talks to movement through `ICombatMotor`, to input through `ICombatInput`, and supplies `ThirdPersonController.CanDodgeGate` and reacts to `ThirdPersonController.Dodged` through `ControllerCombatBridge`.
- **Lock-on (selection, switching, camera):** Engy (`LockOnSystem`). Combat reads the current target through `ILockOnProvider`.
- **Enemy AI and telegraphs:** Cortana. Enemy weaknesses are data (`WeaknessProfile`).

## 2. Reach and scale (team coordination)
| Measure | Value |
|---|---|
| Bound sword blade | ~1.3 m |
| Sword reach, standing / with lunge or passing step | ~2.2 m / ~2.8 m |
| Bound axe (long haft) reach | ~2.6 m |
| Axe horizontal sweep | ~150° |
| Bow effective / max range | 35 m / 60 m |
| Dodge (dash) travel | 3.0 m in 0.25 s (15 frames), starting at 16 m/s; owned by Engy |
| Melee arena size | at least 12 × 12 m for 3–4 enemies |

## 3. Controls (proposal; maps to `ICombatInput`)
| Action | Gamepad (proposal) | Keyboard/mouse (proposal) |
|---|---|---|
| Light attack | X / Square | Left mouse |
| Heavy attack | Y / Triangle | Right mouse (when not aiming) |
| Parry | LB / L1 | Q |
| Dodge (dash; read by Engy's controller) | B / Circle | Space |
| Aim (bow) | LT / L2 | Right mouse with bow |
| Release arrow | RT / R2 or release aim | Left mouse |
| Switch weapon next/prev | D-pad left/right | 1 sword, 2 axe, 3 bow, or mouse wheel |
| Lock-on toggle | R3 | Middle mouse |
| Switch lock-on target | Right stick flick | Tab / mouse flick |
| Ability slots (future, Jesse's powers) | RB / R1 + face buttons, or D-pad up | E, R, F |

## 4. Weapon switching
- Three bound weapons: sword, axe, bow. Only one is in hand.
- Switching takes **24 frames (0.4 s)**: the current weapon dissolves (dismiss hook, frames 0–10), the new one forms in hand (summon hook, frames 10–24). VFX are placeholders until approved.
- Allowed from idle, locomotion, and from attack recovery after 50%. Not allowed during startup, active frames, dodge, parry, stagger, or while drawing the bow.
- Switching to the bow does not enter aim; aim is a separate input.
- Summon/dismiss also fire at spawn and at the **locked ending** when the bound weapons fizzle out (`WeaponLoadout.DismissAll()`), so the ending can reuse the same hook.

## 5. Light / heavy and combos
- **Light** chains up to 3 hits per weapon. **Heavy** is a single committed attack; holding heavy is reserved for future use (no charged powers invented).
- Combo input is buffered for **12 frames**. The next hit starts inside the combo window, which opens at the end of the active frames and closes at the end of recovery.
- Sword lights alternate sides (right Oberhau, left Unterhau, Mittelhau), matching the end-guard of the previous cut.
- A light chain can end with a heavy ("finisher") if heavy is pressed in the combo window; the heavy then starts from the current guard.

### Sword (blade ~1.3 m)
| Move | Startup | Active | Recovery | Damage | Poise dmg | Root motion | Reach | Guard break |
|---|---|---|---|---|---|---|---|---|
| Light 1 right Oberhau | 10 | 4 | 16 | 12 | 10 | 0.6 m | 2.2 m | no |
| Light 2 left Unterhau | 8 | 4 | 16 | 12 | 10 | 0.3 m | 2.2 m | no |
| Light 3 Mittelhau | 9 | 5 | 18 | 16 | 14 | 0.4 m | 2.3 m | no |
| Thrust | 9 | 3 | 15 | 15 | 8 | 0.9 m | 2.6 m | no |
| Heavy Zornhau | 20 | 5 | 26 | 26 | 28 | 0.8 m | 2.4 m | no |
| Heavy lunge thrust | 18 | 4 | 28 | 24 | 20 | 1.4 m | 2.8 m | no |
| Riposte | 6 | 3 | 14 | 22 | 20 | 0.5 m | 2.5 m | no |

### Axe (long haft, reach ~2.6 m)
| Move | Startup | Active | Recovery | Damage | Poise dmg | Root motion | Reach / arc | Guard break |
|---|---|---|---|---|---|---|---|---|
| Light 1 diagonal chop | 16 | 5 | 24 | 18 | 22 | 0.5 m | 2.6 m | no |
| Light 2 rising diagonal | 14 | 5 | 24 | 18 | 22 | 0.3 m | 2.5 m | no |
| Light 3 horizontal sweep | 18 | 7 | 28 | 22 | 28 | 0.4 m | 2.6 m, 150° | no |
| Heavy overhead cleave | 30 | 6 | 38 | 40 | 60 | 0.9 m | 2.7 m | **yes** |
| Heavy shield hook | 26 | 6 | 32 | 14 | 45 | 0.7 m | 2.6 m | **yes**, pulls guard open |

### Bow
| Shot | Draw | Damage | Poise dmg | Speed | Notes |
|---|---|---|---|---|---|
| Partial (30–99%) | 14.4 f to just under 48 f (0.24–0.8 s) | 8.4–13.9 (60–100% scaled, linear) | 6–10 | 45–55 m/s | |
| Full draw | 48 f (0.8 s, locked) | 14 | 10 | 55 m/s | effective to 35 m, disappears at 60 m |
| Full draw head/exposed-area hit | | ×1.5 (proposal) | ×1.5 | | only if hurtboxes tag weak areas |

Damage numbers assume a cultist has about 60 health (placeholder until Michael's Health tuning).

## 6. Limiting repeated actions (locked)
There is no resource meter for basic combat. Repeated actions are limited by commitment and cooldowns:
- Every attack has startup and recovery frames; most of that time cannot be cancelled.
- Dash: **0.35 s cooldown** after each dash ends (owned by Engy's controller), so dashes can't be chained forever.
- Bow full-draw hold: free for **4 s**, then aim sway grows (cosmetic), no forced release.
- Parry: whiffed parry has 20 frames recovery.

## 7. Parry and perfect parry
| Parameter | Sword | Axe |
|---|---|---|
| Startup | 3 f | 5 f |
| **Perfect parry** window | frames 3–8 (6 f, 100 ms) | frames 5–8 (4 f) |
| Normal parry window | frames 9–14 (6 f) | frames 9–12 (4 f) |
| Recovery on whiff | 20 f | 24 f |
| Recovery on successful parry | 10 f | 12 f |

- **Perfect parry:** attack deflected, attacker takes 40 poise damage and is staggered for 45 f if its poise breaks; paladin gets a **riposte window of 40 f** (sword) where Light becomes the riposte.
- **Normal parry:** attack deflected, attacker takes 15 poise damage, no riposte window.
- Parry works against melee attacks flagged `parryable`. Arrows can never be parried (player or enemy); the player must dash out of the way. Heavy boss attacks flagged `unblockable` also cannot be parried.
- Shield cultist (proposal): parrying its attack does not break its shield; the axe does.

## 8. Dodge (dash, locked)
- The dodge is a quick, short, inhumanly fast **dash** in the movement direction, made possible by divine augmentation: an immediate burst at full speed that decelerates, followed by a quick recovery.
- **Final values, owned by Engy's `ThirdPersonController`** (engy-unity `3be10b7`): **3.0 m** over **0.25 s (15 frames)**, starting at **16 m/s** and easing down to 50%. Cooldown **0.35 s**.
- Combat follows the controller's actual dodge state when `ControllerCombatBridge` is present. The fallback duration, `CombatController.dodgeFallbackFrames`, defaults to 15 frames.
- **i-frames: 0.03–0.18 s** (frames ~2–11). The start of the dash (0–0.03 s) is vulnerable, as are **the last 0.07 s (0.18–0.25 s) and the plant**, so panic dashes can be punished.
- With no movement input, Engy's controller chooses the fallback direction.
- Animation: Animator trigger `Dash`, with `DashX`/`DashY` for direction, or `CombatState` = 7. Animator rename request: Engy's `Dodge` trigger becomes `Dash`; Engy's current controller already uses `Dash`, `DashX` and `DashY`. The pose launches straight into the burst, holds a low forward-leaning body through it, and plants into a short recovery.
- Dodge cancels attack recovery from 50%, and bow aim at any time (cancels the shot).
- Engy's `ThirdPersonController` is the only reader of the dodge button and owns dodge movement and i-frames. Its i-frame begin/end events drive Michael's `Health.BeginInvulnerable()`/`EndInvulnerable()`. Combat does not set i-frames. `ControllerCombatBridge` forwards those events to the paladin's hurtboxes, which skip parry/poise resolution while dodging.
- `CombatController.CanDodge()` is the controller's `CanDodgeGate`: false during attack startup, active frames and recovery before `AttackDefinition.dodgeCancelStart`; true afterwards and when idle or aiming the bow. It also stays false during parry startup/active and the first half of parry recovery, and during stagger, guard break, weapon switch, an ability lock or a disabled/cutscene state.
- When the controller raises `Dodged`, combat cancels the current attack or bow draw: the combo resets, hitboxes turn off, and no arrow is released.

## 9. Guard break and blocking
- Enemies can block (proposal: shield cultist, maybe bosses). A blocking hurtbox reports `IsBlocking` and a frontal block arc (default 120°).
- A blocked hit deals **0 damage** (or chip damage 10%, tunable), and the attacker bounces: **+10 f recovery**.
- An attack with `breaksGuard` ignores the block, deals 50% damage, and puts the blocker into **guard broken for 90 f**, during which it takes +25% damage.
- The hit that breaks the guard deals only half damage. It does not receive the +25% bonus. For example, the axe heavy (40) deals **20** to a guarding target.

Damage order in `Hurtbox` (Health does not apply any multipliers):
1. Apply the weapon's weakness damage multiplier once to the base damage (1 if there is no weakness profile).
2. If this hit breaks a raised guard, multiply by 0.5 and start the 90-frame guard-broken window.
3. Otherwise, if the target is already guard broken, multiply by 1.25 (or the target's configured `guardBrokenDamageMultiplier`).
4. Send the final damage to Michael's Health.

A normal blocked hit deals only the weakness-adjusted damage multiplied by the chip damage fraction. If the target is not guarding and not guard broken, only the weakness multiplier applies. Poise damage uses its own weakness multiplier once.
- Only axe heavies break guards by default.

## 10. Hit reactions, stagger, poise
`PoiseComponent` (usable by enemies and the paladin):
| Parameter | Cultist (default) | Shield cultist | Boss (placeholder) | Paladin |
|---|---|---|---|---|
| Max poise | 40 | 70 | 200 | 60 |
| Regen delay after hit | 2.0 s | 2.0 s | 3.0 s | 1.5 s |
| Regen rate | 15/s | 15/s | 25/s | 20/s |
| Stagger duration | 45 f | 60 f | 90 f | 30 f |
| Stagger immunity after | 30 f | 30 f | 120 f | 0 |

- Every hit causes a small **flinch** (additive animation) unless the target has hyper armour.
- When poise reaches 0 the target **staggers**: current action cancelled, open to hits.
- **Hyper armour:** heavy attacks can have hyper armour during startup/active (axe heavies, boss heavies): poise damage is taken but stagger is delayed until the attack ends.
- Hit reaction direction comes from the hit direction (front/back/left/right).

## 11. Lock-on (locked)
- Lock-on **auto-engages when combat starts**. The player can toggle it off (handled by Engy).
- **Switch target** picks the enemy closest to the camera's look direction. Engy implements this in `LockOnSystem`.
- Range, loss rules and switching all belong to Engy's `LockOnSystem`.
- While locked: paladin faces the target, strafes; attacks track up to 30° (sword) / 15° (axe) during startup.
- Combat only reads `CurrentTarget` through the `ILockOnProvider` adapter for facing, startup tracking and bow aim assist. Lock-on toggle/switch input goes to Engy, not combat.

## 12. Bow aim mode
- Hold aim: enter aim (12 f) → nock (10 f) → draw (**48 f / 0.8 s** to full, locked). Movement slows to 45%.
- Release the fire input (or aim, configurable) to shoot. Below 30% draw (14.4 f, 0.24 s) the shot is cancelled. From 0.24 s to 0.8 s, damage, poise damage and arrow speed rise linearly: damage from 8.4 (60% of 14) to 14, speed from 45 to 55 m/s (`BowDefinition.GetDrawDamageScale`). The whole aim-to-full-draw sequence is 12 + 10 + 48 = 70 f.
- Aim assist with lock-on: arrow direction blends toward the locked target by up to 6° (proposal).
- Arrow flight: **straight line by default** for bound arrows (massless light), with an optional light gravity (¼ of normal, -2.45 m/s²) for a more physical feel. Speed 45–55 m/s; lifetime ends at 60 m travelled.
- Enemy arrows: separate `EnemyArrowPool`, 16 arrows by default and configurable. No arrow can be parried.
- Arrow pool: **16 arrows** pre-instantiated, reused; no runtime Instantiate during play after warm-up.
- Any hit interrupts an enemy archer's draw (proposal from the breakdown).

## 13. Abilities (extensible, no concrete powers)
- `AbilityDefinition` is an abstract ScriptableObject: id, display name, cooldown, activation rules. It creates a runtime `AbilityInstance`.
- `AbilityRunner` holds up to 4 slots, ticks cooldowns, and asks the combat state machine whether activation is allowed.
- **No powers are defined.** Jesse decides the paladin's powers; each power becomes a subclass of `AbilityDefinition` later.
- Abilities may request combat states through `IAbilityContext` (for example lock movement briefly) without the combat core knowing what the power is.

## 13b. Enemy weaknesses as data
`WeaknessProfile` (ScriptableObject) or any `IWeaknessProfile`: per-weapon damage and poise multipliers, `restrictGuardBreak` + `guardBreakOnlyBy` (proposal: Axe for shield cultists), `attacksFromSideOrBackBypassGuard` (proposal: sword from side/back beats the shield), `interruptDrawOnHit` (proposal: archers; read by AI). All proposal values until Jesse sends his enemy list.

## 14. Animation plan & risk

**Biggest risk: realistic animation with no mocap libraries and no outside assets.** The locked requirement is realistic footwork, hip rotation, guards, recovery and bow draw. Every clip must be made by the team on the shared humanoid rig. Keyframed realism is slow to get right, and stiff or floaty attacks would undermine the core promise of the game. This is the main schedule risk for combat.

**Proposed pipeline**
1. **Key poses from the research.** For each move, block 5 key poses on the shared humanoid rig: anticipation/guard, drive, contact, follow-through/end guard, settle (see the hip/torso beats in the research doc). Use reference video of HEMA and archery practice for study only; do not reuse any footage or animation.
2. **Data-driven timing.** Each clip is authored so its contact frame lines up with the `AttackDefinition` startup/active frames. The state machine drives phases from data, and animation speed can be scaled per phase (`Animator.speed` or per-state speed parameters) so timing can be tuned without re-animating.
3. **Procedural layers on top of keyframed clips:**
   - Foot IK / ground placement so feet plant on stairs and slopes.
   - Hip–torso twist: an additive spine/chest aim offset toward the lock-on target, limited per weapon.
   - Additive hit reactions by direction, blended over the current pose.
   - Two-bone IK for the bow draw hand to the string/anchor, and a bow-arm look-at to keep the bow steady.
   - Hand IK to keep both hands on the axe haft.
4. **Root motion from the clips** drives attack movement; `ICombatMotor` applies it so Engy's controller stays in charge of collision.
   - Rig bones (Epsilon's `art/rig/RIG_SPEC.md`, 1.85 m T-pose): hip–torso twist on `Hips`, `Spine`, `Chest`, `UpperChest`; head look on `Neck`/`Head`; bow draw-hand IK on `UpperArm_R`, `LowerArm_R`, `Hand_R` toward the anchor by the face, bow arm `UpperArm_L`, `LowerArm_L`, `Hand_L`; axe off-hand IK on the left arm to the haft; foot IK on `UpperLeg_*`, `LowerLeg_*`, `Foot_*`, `Toes_*`.
   - Sockets: sword and axe on `Hand_Prop_R`, bow on `Hand_Prop_L` (string hand right); stowed weapons on `Spine_Back_Prop`, `Hip_L_Prop` or `Hip_R_Prop`.
5. **Placeholders first:** simple block-out poses or primitive weapon swings are fine for graybox; final animations go to Jesse for approval.

**Must be proven by Jan 4, alongside the paladin pipeline test**
- One sword light (right Oberhau with passing step) and one axe heavy (overhead cleave) keyframed on the shared rig, with visible hip rotation, footwork and recovery, at the frame timings above.
- Bow draw to anchor, release and follow-through with draw-hand IK.
- Root motion from those clips applied through the controller without sliding feet.
- Hit reaction additive layer on an enemy using the shared rig.
- A decision: if keyframed quality is not good enough by Jan 4, fall back to fewer, better-polished moves (for example 2 sword lights + 1 heavy) rather than many weak ones.

## 15. Performance rules (studio standard)
- No per-frame allocations: fixed buffers for overlap queries (`OverlapBoxNonAlloc`, `OverlapSphereNonAlloc`, `OverlapCapsuleNonAlloc`), cached component lookups, no LINQ in hot paths.
- No `FindObjectOfType`/`FindFirstObjectByType`; references are assigned in the inspector or registered through events.
- Hit detection runs only during active frames.
- Effects are event-driven and capped (arrow pool 16, hit VFX pool owned by VFX later).
