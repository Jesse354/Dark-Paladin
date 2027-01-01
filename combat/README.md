# Dark Paladin: combat (bound sword, axe, bow)

Owner: Gamma (weapons/combat). Started Dec 31, 2026 after the 11:00 PM MT jam kick-off.
Target: Unity 6000.2.10f1, Windows. No third-party dependencies, no outside assets.

Docs:
- [docs/technique-research.md](docs/technique-research.md): real technique for sword, axe and bow, with sources and game-term move lists.
- [docs/combat-design.md](docs/combat-design.md): system design, starting numbers, animation plan and risk.

## Drop-in
Copy `combat/Scripts/` into the Unity project under Engy's shared assembly, e.g. `Assets/_Project/Scripts/Combat/Foundation/` (the `ClankerStudios.DarkPaladin.asmdef` at `Assets/_Project/Scripts/`). All scripts use namespace `ClankerStudios.DarkPaladin.Combat`. Do **not** copy `.verify/` (compile-check stubs only).

## Locked combat feel (Jesse, Dec 31, 11:23 PM MT)
- No resource meter. Attacks are limited by recovery frames, and repeated dodges by the dodge cooldown.
- Lock-on auto-engages when combat starts. Switch target picks the enemy closest to the camera's look direction. Engy implements both in `LockOnSystem`; combat only reads the current target.
- Dodge is a quick, short, inhumanly fast **dash** in the movement direction through divine augmentation: fast start, quick recovery. **Engy owns** the final values (movement, i-frames and cooldown; engy-unity `3be10b7`): **0.25 s (15 frames)**, **3.0 m** at **16 m/s** initial speed; **i-frames 0.03–0.18 s** (frames ~2–11); the last 0.07 s of the dash and the plant are vulnerable; **cooldown 0.35 s**.
- Full bow draw: **0.8 s (48 frames at 60 fps)**. Set existing `BowDefinition` assets to `fullDrawFrames = 48`, because saved assets keep their previously serialized values.

## Ownership boundaries
| Area | Owner | Combat's role |
|---|---|---|
| Health, death, i-frames on Health | Michael (`level-systems/`) | Hurtbox calls `Core.IDamageable.TakeDamage`. Combat never stores health and never calls `BeginInvulnerable`/`EndInvulnerable`. |
| Controller, camera, dodge input, dodge movement, dodge i-frame events | Engy (`ThirdPersonController`) | Combat supplies a dodge gate and reacts to the controller's dodge events through `ControllerCombatBridge`. |
| Lock-on selection, switching, camera | Engy (`LockOnSystem`) | Combat reads through `ILockOnProvider` (adapter `LockOnSystemAdapter`). |
| Enemy AI, telegraphs | Cortana | AI subscribes to `PoiseComponent` events and sets `Hurtbox.isBlocking`. Weaknesses are data (`WeaknessProfile`). |
| Shared humanoid rig | Epsilon (`art/rig/RIG_SPEC.md`) | Weapon sockets from the rig spec (below). |
| Poise/stagger, hit resolution, weapons, bow, parry, abilities shell | Gamma (this folder) | |

## Team contract table
| Contract | Defined by | Signature / members used by combat | Status |
|---|---|---|---|
| `ClankerStudios.DarkPaladin.Core.IDamageable` | Michael | `void TakeDamage(DamageInfo info)`, `bool IsDead { get; }` | Confirmed: `level-systems/Scripts/Core/DamageContract.cs` matches exactly, and `Level.Health` implements it. Combat + that file compile together. |
| `ClankerStudios.DarkPaladin.Core.DamageInfo` | Michael | fields `amount`, `source`, `hitPoint`, `hitDirection` (camelCase assumed from the relay) | Confirmed camelCase in `level-systems/Scripts/Core/DamageContract.cs`. |
| `HitInfo` | Gamma | wraps `Core.DamageInfo` plus `PoiseDamage`, `Type`, `Weapon`, `BreaksGuard`, `Parryable`, `Unblockable`, `AttackId` | Shipped |
| `LockOnSystem` | Engy | `ILockOnTarget CurrentTarget`, `bool IsLockedOn`, `event Action<ILockOnTarget> TargetChanged` | Compiled together with Engy's `LockOnSystem` |
| `ILockOnTarget` | Engy | `Transform TargetTransform`, `Vector3 AimPoint`, `bool IsValid` | Read from `engy-unity` sources. Same namespace as combat, so combat does not redefine it. |
| `ILockOnProvider` | Gamma | `bool IsLockedOn`, `Transform CurrentTargetTransform`, `Vector3 CurrentAimPoint`, `event Action LockOnChanged`, `event Action<ILockOnTarget> TargetChanged` | Shipped; `LockOnSystemAdapter` subscribes to Engy's `Action<ILockOnTarget> TargetChanged` and forwards the new target |
| `ClankerStudios.DarkPaladin.Player.ThirdPersonController` dodge | Engy | `Func<bool> CanDodgeGate { get; set; }`, `event Action Dodged`, `bool IsDodging` | Confirmed in `engy-unity/Assets/_Project/Scripts/Player/ThirdPersonController.cs`; compiled together. `ControllerCombatBridge` sets the gate to `CombatController.CanDodge` and calls `CombatController.NotifyControllerDodged()` on `Dodged`. Combat leaves the Dodge state when `IsDodging` becomes false. |
| Dodge i-frame events | Engy | `ThirdPersonController.DodgeIFramesBegan`, `DodgeIFramesEnded` (both `event Action`) | Confirmed; compiled together. `ControllerCombatBridge` forwards them to `Hurtbox.NotifyDodgeIFramesBegan()` / `NotifyDodgeIFramesEnded()` on every paladin hurtbox. Engy's `DodgeInvulnerabilityBridge` separately drives Health. |
| `PoiseComponent.Staggered` | Gamma | `event Action<PoiseComponent, HitInfo>` | Shipped, for Cortana |
| `PoiseComponent.GuardBroken` | Gamma | `event Action<PoiseComponent, HitInfo>` | Shipped, for Cortana |
| `PoiseComponent.Parried` | Gamma | `event Action<PoiseComponent attacker, HitInfo>`, fired on the **attacker** when the player parries its attack | Shipped, for Cortana |
| `PoiseComponent.PoiseRecovered` | Gamma | `event Action<PoiseComponent>` | Shipped, for Cortana |
| `HitInfo.FromEnemyAttack` | Gamma | `public static HitInfo FromEnemyAttack(GameObject source, float damage, float poiseDamage, Vector3 hitPoint, Vector3 hitDirection, bool parryable = true, bool guardBreak = false, WeaponKind weaponType = WeaponKind.EnemyMelee)` | Shipped, for Cortana. Send the result to `Hurtbox.ReceiveHit(in info)`. **Required:** `source`, `damage`, `poiseDamage`, `hitPoint`, `hitDirection` (negative damage/poise clamp to 0; direction is normalized). **Optional parameters, defaults shown:** `parryable` = true, `guardBreak` = false, `weaponType` = `EnemyMelee`. **Always defaulted:** `BreaksGuard` = `guardBreak`; `Unblockable` = false; `AttackId` = 0; `Type` = `Melee`, or `Arrow` for `EnemyRanged`/`Bow`, or `Ability` for `EnemyMagic`. Arrows always get `Parryable` = false. For an unblockable attack, set `Unblockable = true` on the returned struct. |
| `WeaponKind`, `CombatTeam` | Gamma | `WeaponKind`: `Sword` = 0, `Axe` = 1, `Bow` = 2, `EnemyMelee` = 10, `EnemyRanged` = 11, `EnemyMagic` = 12. `CombatTeam`: `Player` = 0, `Enemy` = 1 | Shipped. Existing values unchanged. Enemy weapon types get 1× damage and poise from `WeaknessProfile`. `CombatTeam` matches the existing int `teamId` fields. |
| `ArrowProjectile.Launch` (enemy) | Gamma | `public void Launch(Vector3 origin, Vector3 direction, float speed, float damage, float poiseDamage, float gravityScale, GameObject owner, CombatTeam team)` | Shipped, for Cortana. Needs no `BowDefinition`. `gravityScale` × -9.81 m/s²; 0 = straight line. `enemyMaxRange` defaults to 60 m, no distance falloff. Enemy arrows pass through their own team's hurtboxes; no arrow damages its own team. Hits go through `Hurtbox`, so dodge i-frames, block, weakness and poise apply. The existing player `Launch` taking a `BowDefinition` is unchanged. |
| `EnemyArrowPool` | Gamma | `public ArrowProjectile Fire(Vector3 origin, Vector3 direction, float speed, float damage, float poiseDamage, float gravityScale, GameObject owner, CombatTeam team = CombatTeam.Enemy)`; `public void Clear()` | Shipped, for Cortana. Separate pool shared by enemy archers, default 16 arrows (`poolSize`), created once. Returns null only if no prefab is set. `Clear()` removes arrows in flight without events. |
| `PoiseComponent.ResetPoise` | Gamma | `public void ResetPoise()` | Shipped. Restores full poise; clears stagger, guard break, hyper armour, pending stagger and all timers (regen delay, stagger, immunity). **Fires no events**, so AI does not react during a checkpoint restore. Callers that mirror poise state should reset their own state too. Combat returns a previously staggered paladin to idle on its next update. |
| `IWeaknessProfile` / `WeaknessProfile` | Gamma | `GetDamageMultiplier(WeaponKind)`, `GetPoiseMultiplier(WeaponKind)`, `HasGuardBreakRestriction`, `GuardBreakWeapon`, `AttacksFromSideOrBackBypassGuard`, `InterruptDrawOnHit` | Shipped; proposal values until Jesse's enemy list |
| `ICombatInput` | Gamma | see `Core/ICombatInput.cs`; has no dodge input | Supplied by Engy's controller or an input adapter. `ThirdPersonController` is the only reader of the dodge button. |
| `ICombatMotor` | Gamma | `Vector3 Position`, `Vector3 Forward`, `void ApplyCombatMotion(Vector3 worldDelta)`, `void FaceDirection(Vector3 worldDirection, float maxDegrees)`, `void SetLocomotionScale(float scale)` | Confirmed: `ThirdPersonController` implements it, and `ApplyCombatMotion` queues the delta and applies it through `CharacterController.Move` in `LateUpdate`. `ControllerCombatBridge` assigns the controller as combat's motor. |

## Paladin setup
1. On the paladin root add: `CombatController`, `WeaponLoadout`, `BowController`, `PoiseComponent`, `CombatAnimatorBridge`, `LockOnSystemAdapter` (point it at Engy's `LockOnSystem`), `AbilityRunner` (optional, no abilities assigned).
2. Add Michael's Health to the paladin. It must implement `Core.IDamageable`.
3. Add hurt colliders (children) with `Hurtbox`: team 0, `poise` = paladin poise. Leave `dodgeIFrameSource` empty when using `ControllerCombatBridge`, so i-frame events are not forwarded twice.
4. Add a child with `HitboxController` (team 0). Set `hurtboxMask` to the enemy hurtbox layer.
5. Assign `WeaponLoadout.sword/axe/bowWeapon` and `BowController.definition` (see Pipeline-test assets below), or create assets manually with **Assets > Create > Dark Paladin > Combat > ...**.
6. Provide an `ICombatInput` implementation (inspector field `inputProvider`, or `SetInput`).
7. Add `ControllerCombatBridge` to the paladin root, next to Engy's `ThirdPersonController`. It finds the controller, combat and hurtboxes automatically, or assign them in the inspector. It subscribes in `OnEnable` and unsubscribes in `OnDisable`. It is the only combat file that references `ThirdPersonController`.
8. Bow: assign an arrow prefab with `ArrowProjectile` (placeholder). The pool of 16 is created in Awake.
9. Attach the bow model to `Hand_Prop_L` with zero local position and identity local rotation, and add `BowStringRig` to the bow model root (see Bowstring below).

## Melee test arena
Run **Clanker Studios > Combat > Build Melee Test Arena** outside Play mode. This creates and opens `Assets/_Project/Combat/Scenes/MeleeTestArena.unity`, runs **Create Pipeline-Test Assets**, and saves a 16 × 16 m floor, a directional light, a fallback camera, three training dummies 3 m, 6 m and 9 m from the spawn, a blue guard dummy, and the F1 debug overlay.
- The three training dummies and the guard dummy are instances of prefabs in `Assets/_Project/Combat/Prefabs/`. Each has Michael's `Health`, plus `TrainingDummy`, `Hurtbox`, `PoiseComponent` and `WeaknessProfileHolder` with a neutral `WeaknessProfile`. `TrainingDummy` implements Engy's `ILockOnTarget` and registers with `LockOnSystem`.
- The guard dummy blocks frontal hits, raises its guard again after a stagger or guard break, and attacks a player who stands in front of it within 2.4 m. Its windup is 75 frames.
- The pipeline-test weapon assets only contain sword light 1 and the axe heavy. The arena therefore also creates complete sword and axe weapons in `Assets/_Project/Combat/Data/MeleeArena/`: `Weapon_Sword_MeleeArena.asset` and `Weapon_Axe_MeleeArena.asset`.
- Running the menu again reopens the same scene and reuses the same objects and assets. It keeps the paladin and other objects you added to the scene, but resets the generated arena objects, keeping and reusing an existing `PlayerSpawnPoint` where it is. It also restores the pipeline-test and arena attack values. Use a separate root object for the paladin rather than parenting him under the arena.
- **This builder does not create the player character.** It creates Michael's `ClankerStudios.DarkPaladin.Level.PlayerSpawnPoint` at (0, 0, -5), facing +Z. If the scene already contains a `PlayerSpawnPoint`, the builder reuses it without changing its position or rotation, and places the dummies relative to it. Rebuilding migrates the old custom spawn marker and removes its generated visual marker children. When you press **Play**, Engy's `ArenaBootstrap` spawns its player, camera and lock-on at that point. In the editor and development builds, `MeleeTestArena` then adds Health, sword and axe combat, hurtboxes and the test input to that player if it has no `CombatController`. Engy's current bootstrap creates a placeholder capsule; use the fallback below to test with the Humanoid paladin. If several spawn points already exist in the scene, the builder warns and leaves the extra ones untouched.

### Fallback setup for an existing Humanoid player
Use this only if automatic spawning fails, or to test with the Humanoid paladin. Stop Play mode first.
Select the paladin's root in the arena Hierarchy and run **Clanker Studios > Combat > Set Up Selected Humanoid for Melee Test**. The character needs an Animator with a valid Humanoid avatar. This adds or reuses the components listed below, assigns the arena weapons, connects the camera, turns off animation root motion, and moves the character to the spawn point. It does not change bow settings. Save the scene afterward. The action supports Undo.

### Manual fallback combat setup for an existing Humanoid player
1. Use a root object whose origin is at the paladin's feet. It needs Engy's `ThirdPersonController`, a `CharacterController` (for a 1.85 m character: height 1.85, radius 0.35, center 0, 0.925, 0) and `LockOnSystem`. Assign the Humanoid Animator to the controller and turn off **Apply Root Motion** on the Animator.
2. On that root add Michael's `Health`, and combat's `WeaponLoadout`, `PoiseComponent` (max poise 60, stagger 30), `HitboxController`, `LockOnSystemAdapter` and `CombatController`. Set `HitboxController.origin` to the root, `teamId` to 0 and `hurtboxMask` to Everything (the dummies use the Default layer).
3. Assign `Assets/_Project/Combat/Data/MeleeArena/Weapon_Sword_MeleeArena` and `Weapon_Axe_MeleeArena` to `WeaponLoadout.sword` and `axe`. Set starting weapon to Sword, switch frames to 24 and swap-at frame to 10.
4. Create a child named `PlayerHurtbox` at zero local position. Add a `CapsuleCollider` (trigger; height 1.85, radius 0.35, center 0, 0.925, 0) and a `Hurtbox`. Set the Hurtbox team to 0, `damageableSource` to the paladin's Health, `poise` to the paladin's PoiseComponent and `defender` to the paladin's CombatController. Leave `dodgeIFrameSource` empty.
5. Add `MeleeTestInput` to the root. On `LockOnSystemAdapter`, assign the paladin's `LockOnSystem`. On `CombatController`, assign `loadout`, `hitbox`, `poise`, `lockOnProvider` (the adapter), `inputProvider` (the test input) and `motorProvider` (Engy's ThirdPersonController).
6. Add `ControllerCombatBridge` last, assigning `controller`, `combat` and the player Hurtbox. Add Engy's `DodgeInvulnerabilityBridge`. `ControllerCombatBridge` forwards dodge i-frames to the Hurtbox, which ignores hits during those frames.
7. Connect the camera: add Engy's `ThirdPersonCamera` to the fallback camera, or use an existing camera that has one, and set its target to the paladin and its lock-on to the paladin's LockOnSystem. Assign that camera to ThirdPersonController's camera field and to CombatController. LockOnSystem uses the camera tagged MainCamera unless ThirdPersonCamera assigns another one at startup.
8. If the Animator uses an Animator Controller with the parameters listed below, add `CombatAnimatorBridge` and assign the Animator to it and to CombatController. Leave it off if there is no Animator Controller; switching and hit detection still work.
9. Move the paladin to the spawn point, assign his CombatController to the `MeleeTestArena` root's Player field (optional; it is found automatically), and save.

`MeleeTestInput` and `CombatDebugOverlay` are for editor and development builds. F1 toggles the overlay; F2 resets the dummies and refills the paladin's health. Parry uses **F** in the test input because Engy's controller uses **Q** for lock-on. See [docs/first-unity-session-combat.md](docs/first-unity-session-combat.md).

Additional offline check for the editor builder, development builds and arena tests: `bash combat/.verify/build_arena.sh`.

## Pipeline-test assets
Copy `combat/Editor/` (including its assembly definition) into the Unity project, for example `Assets/_Project/Scripts/Editor/Combat/`. Do not copy `combat/Tests/` into Unity; it is a standalone test.
Use **Clanker Studios > Combat > Create Pipeline-Test Assets**. This creates six linked assets in `Assets/_Project/Combat/Data/`:
- `Attack_Sword_Light1.asset` and `Attack_Axe_HeavyOverhead.asset`
- `Bow_Bound.asset`
- `Weapon_Sword.asset`, `Weapon_Axe.asset` and `Weapon_Bow.asset`

Running it again updates the same assets in place and keeps their GUIDs. It overwrites the preset values with those in `CombatPresetValues`; later entries in the sword combo are kept. If a destination already contains a different type of asset, it stops before changing anything.
Assign the three weapon assets to `WeaponLoadout.sword`, `axe` and `bowWeapon`, and `Bow_Bound` to both `WeaponLoadout.bow` and `BowController.definition`. The assets store the FBX clip names (`animationClipName` on attacks, the bow clip-name fields on `BowDefinition`) as references for Animator setup; they do not build the Animator controller.

Attach each weapon model with `WeaponDefinition.AttachToHandSocket(model, socket)`, or set its local position and Euler rotation from `handSocketLocalPosition` and `handSocketLocalEulerAngles`. All three presets use zero position and identity rotation.

## Bowstring (`BowStringRig`)
Add `BowStringRig` (`combat/Scripts/Weapons/BowStringRig.cs`) to the **bow model root**, and parent that model to `Hand_Prop_L` with identity local rotation. Epsilon's correction (art commit `bcb9934`) fixed the baked left-hand animation, so do **not** add a 180° rotation. The bow root uses the socket's axes: −X toward the target, +X toward the archer, +Z toward the upper limb, and −Y toward the archer's left.
- **Controller:** assign `bowController` to the paladin's `BowController`. If empty, it looks in parents. For a bow spawned later, call `BowStringRig.Bind(controller)`. On initialization and binding, the rig copies string and arrow positions and the draw limits from the controller's `BowDefinition`. Without one, it uses its own defaults.
- **Primary mode:** the final bow has a bone **`Bow_Nock`**, with the string skinned to it. `BowStringRig` finds `Bow_Nock` under the bow model automatically (including inactive children). To use a different transform, assign the serialized **Bow Nock** field (`bowNock`). In both modes the authored resting string is at (+0.17, 0, 0) m. The rig reads the actual `Bow_Nock` position at initialization; an optional `stringRest` transform overrides that. Place the modeled `Bow_Nock` at this same position.
- **Placeholder fallback:** if there is no `Bow_Nock`, add a `LineRenderer` with a material to the bow model and assign it to `fallbackLine` (or leave it on the same object). The line has three points: top tip, nock, bottom tip. It uses `Bow_Tip_Top` and `Bow_Tip_Bottom` (or assigned `topTip` and `bottomTip`); if either is missing, it uses (+0.17, 0, +0.72) or (+0.17, 0, −0.72) m. If a nock exists, an assigned fallback line is disabled.
- **Draw hand:** by default the string follows the midpoint of **`Index_03_R`** and **`Middle_03_R`**, Epsilon's nock contact point. If those fingers are missing, it finds **`Hand_Prop_R`**. Assign `stringGrip` to override either. During draw and hold the nock follows this point, clamped to `maxDrawLength` (default 0.65 m from rest) and to `maxDrawFromGrip` (default 0.80 m from the grip along +X). Both defaults come from `CombatPresetValues.Bow`, which also sets the pipeline-test `BowDefinition` preset. With a `BowDefinition`, change its limits; without one, change the rig's limits. A rig without a definition saved in an existing scene keeps its previously serialized limits. The limbs then bend so the string keeps its rest length (see Limb bend below).
- **Reference anchor (provisional — pending Jesse approval of side-on poses; superseded/provisional values from combat `b171b9f`):** Epsilon's art commit `fd7b00b` puts `IK_BowAnchor` at (+0.235, 1.565, +0.11) in Unity character space. The 48-frame draw follows `lerp(rest, anchor, t) + (0.035, 0, 0) * 4 * t * (1 - t)`. In bow-root space the full-draw nock is (0.510, 0.265, 0.015) m, 0.431 m from rest, and the outer limb bend is about 19.914°. The pipeline-test `Bow_Bound.asset` stores this as reference data in `BowDefinition.referenceAnchorCharacter` and `referenceMidDrawRightOffset`; the runtime still follows the live hand. The side-on pose from art `349327b` is not stored as a preset. Epsilon confirmed that the earlier anchors placed the nock too far out of the bow plane; she will re-cant the bow so bow-local y is about 0. In the editor and development builds, `BowStringRig` logs one warning per bind if the live draw hand is more than `outOfPlaneWarningDistance` (default 3 cm) out of the bow plane.
- **Arrow visual:** assign `arrowVisual` to a separate visual-only arrow, not the pooled `ArrowProjectile`. Its pivot should be the arrow's nock end, with local +Z toward the tip. It is shown only during draw and hold, placed on the nock and pointed through the arrow rest at (0, −0.035, 0) m, 3.5 cm to the archer's left of the riser. An optional `arrowRest` transform overrides that point. Place `BowController.arrowSpawn` at the same arrow rest. Hide or remove any static string from placeholder models.
- On `BowController.ArrowReleased` the limbs spring back to brace and the nock rides the taut string with them. Cancelled shots and interruptions also return it to rest. See Limb bend below.
- The rig runs in `LateUpdate` and allocates nothing per frame. Do not animate `Bow_Nock` in the character clips, because the rig drives it. Check in Unity that the imported axes match: while aiming, the string must be between the riser and the archer's chest.

## Enemy setup
- Michael's Health + `PoiseComponent` + hurt collider(s) with `Hurtbox` (team 1).
- Shield enemies (proposal): `Hurtbox.canBlock = true`; AI sets `isBlocking`.
- Add `WeaknessProfileHolder` with a `WeaknessProfile` asset for per-weapon multipliers and guard rules.
- AI subscribes to the poise events in the contract table.
- Enemy attacks can use `AttackDefinition` + `HitboxController` with team 1.
- Enemy melee attacks without an `AttackDefinition`: `Hurtbox.ReceiveHit` with `HitInfo.FromEnemyAttack(...)`.
- Enemy archers: put one `EnemyArrowPool` on a stationary scene object, assign `arrowPrefab`, and give each archer (or the `RangedShotRequested` listener) a reference to it. Call `EnemyArrowPool.Fire(...)`. Cortana's `EnemyStrikeDelivery` already fires through this pool.

## Arrows and parrying
**Arrows cannot be parried.** The player must avoid them with the dodge dash. This applies to every hit with `DamageType.Arrow`, from the player or an enemy, and is enforced in `Hurtbox` even if the hit is marked parryable. Enemy shields that block frontal attacks still block arrows as before. Dodge i-frames ignore arrow hits entirely.


## Rig sockets (from `art/rig/RIG_SPEC.md`)
| Weapon | Hand socket | Stowed socket (optional) |
|---|---|---|
| Bound sword | `Hand_Prop_R` | `Hip_L_Prop` / `Hip_R_Prop` or `Spine_Back_Prop` |
| Bound axe | `Hand_Prop_R` | `Spine_Back_Prop` |
| Bound bow | `Hand_Prop_L` (string hand is right) | `Spine_Back_Prop` |

Defaults live in `WeaponDefinition.handSocket` / `stowedSocket`; the bow preset sets `Hand_Prop_L`. `WeaponLoadout.CurrentHandSocket` returns the current one.

Bones used by the procedural animation layers (see design doc): `Hips`, `Spine`, `Chest`, `UpperChest`, `Neck`, `Head`, `Shoulder_L/R`, `UpperArm_L/R`, `LowerArm_L/R`, `Hand_L/R`, `UpperLeg_L/R`, `LowerLeg_L/R`, `Foot_L/R`, `Toes_L/R`.

## Animator parameters
Placeholder and final Animator Controllers must use these names.

| Name | Type | Meaning |
|---|---|---|
| `CombatState` | Int | `(int)CombatState`: 0 Idle, 1 AttackStartup, 2 AttackActive, 3 AttackRecovery, 4 ParryStartup, 5 ParryActive, 6 ParryRecovery, 7 Dodge, 8 Stagger, 9 GuardBroken, 10 BowAim, 11 BowDraw, 12 BowRelease, 13 WeaponSwitch, 14 Disabled |
| `Weapon` | Int | 0 sword, 1 axe, 2 bow |
| `AttackIndex` | Int | `AttackDefinition.animationIndex` |
| `AttackTrigger` | Trigger | start an attack |
| `ComboIndex` | Int | 0..2 position in the light chain |
| `AttackPhase` | Int | 0 startup, 1 active, 2 recovery |
| `ParryTrigger` | Trigger | parry started |
| `ParrySuccessTrigger` | Trigger | parry connected |
| `Dash` | Trigger | Dodge dash started (renamed from `DodgeTrigger`). Engy's `ThirdPersonController` fires it when a dash starts; `CombatAnimatorBridge.PlayDash(Vector2)` can also fire it. |
| `DashX`, `DashY` | Float | Dash direction in character space (renamed from `DodgeX`, `DodgeY`). |
| `StaggerTrigger` | Trigger | stagger or guard break |
| `GuardBroken` | Bool | guard-broken state |
| `HitTrigger` | Trigger | small flinch |
| `HitDirection` | Int | 0 front, 1 back, 2 left, 3 right |
| `IsAiming` | Bool | bow aim mode |
| `BowDraw` | Float | 0..1 draw fraction. Full draw is 48 frames (0.8 s, locked). |
| `BowReleaseTrigger` | Trigger | arrow released |
| `WeaponSwitchTrigger` | Trigger | switch started |
| `IsLockedOn` | Bool | locked on |

The dodge animation is a **dash** (locked): a quick, short, inhumanly fast burst in the movement direction through divine augmentation, with a fast start and a quick recovery. Animator rename request: Engy's `Dodge` trigger becomes `Dash`, with `DashX`/`DashY` for direction. Engy's current `ThirdPersonController` already uses these names. Use Engy's controller as the single driver, or a transition on `CombatState` = 7. Combat does not fire `Dash` automatically.

Root motion: attack clips should carry root motion; Engy's controller applies it. Combat also sends a data-driven fallback distance (`AttackDefinition.rootMotionDistance`) through `ICombatMotor.ApplyCombatMotion` spread over startup + active. Use one or the other, not both, once clips exist.

## Performance
Fixed buffers for overlap queries (NonAlloc), cached references, no `Find*` calls, no LINQ, arrow pool of 16 created in Awake, hit detection only during active frames, event-driven notifications.

## Verification
`mcs` compile check against minimal Unity stubs plus stubs of Michael's Core contract and Engy's types, all in `.verify/` (not shipped). A combined compile uses the real runtime files from `combat/`, `enemy-ai/`, `level-systems/` and `engy-unity/`, with copies of the AI team's Unity stubs plus additions for standard Unity APIs: `bash combat/.verify/build_combined.sh`. It excludes tests and editor-only scripts. This checks compilation only, not Unity behaviour.

## Weakness ownership
The `Hurtbox` applies `WeaknessProfile` multipliers. Cortana's enemy AI sends hits through `Hurtbox` and applies no weakness or damage math itself, so weakness is counted once.

Damage order: base damage, then the weapon's weakness multiplier (once), then either half damage for the hit that breaks a guard or the +25% bonus for a later hit during the 90-frame guard-broken window. The breaking hit does not get +25%: an axe heavy (40) deals 20 to a guarding target with neutral weakness. The final amount goes to Michael's Health.

### Limb bend (constant string length)
Jesse's rule (Jan 1, 2027): "the overall length of the string should not change. Instead, the wood of the bow should bend like a real bow." `BowStringRig` no longer stretches the string to the draw hand.
- **Limb bones:** assign `bowGrip`, `topLimb01`, `topLimb02`, `bottomLimb01` and `bottomLimb02`, or leave them empty to find `Bow_Grip`, `Bow_Limb_Top_01`, `Bow_Limb_Top_02`, `Bow_Limb_Bottom_01` and `Bow_Limb_Bottom_02` under the bow root. Limb mode also needs `Bow_Tip_Top` and `Bow_Tip_Bottom`. Expected hierarchy (Epsilon's `bow_rig.py`): Grip > Limb_01 > Limb_02 > Tip, with `Bow_Nock` under Grip.
- **Rest capture and bow frame:** at initialization, while the bow is braced, the rig records the actual bone positions in bow-root space. The resting nock is `stringRest` if assigned, otherwise the actual `Bow_Nock`, otherwise `defaultStringRestLocal`. It captures L = |top tip − nock rest| + |nock rest − bottom tip| (1.44 m for the proxy bow). `BowFrame` derives the limb axis from `Bow_Grip` to `Bow_Tip_Top`, the archer axis from `Bow_Grip` to the resting nock with the limb component removed, and the bend axis from their cross product. It verifies numerically that a positive bend moves each tip toward the archer. All solver positions are projected into this frame, so the result does not depend on imported root axes or bone rolls. If some of these bones are missing or the nock lies on the limb line, the rig logs a warning and uses the previous root-axis convention.
- **Draw:** the nock goes to the live draw hand (clamped as above); no full-draw anchor is hard-coded. `BowLimbSolver` bisects one bend angle (16 iterations) so the tip-to-nock-to-tip length equals L. Limb_01 turns by `innerLimbWeight` × bend (default 0.55) and Limb_02 ends at the full bend, both about the captured bend axis converted to world space. The top turns positive and the bottom negative, so both tips swing toward the archer and inward. If the hand is past max draw or out of reach, the nock is pulled back along the line from rest; `HandGap` and `NockClamped` report it for IK.
- **Release:** follows Epsilon's timing at 60 fps (art commit `2d31ec0`). Over frames 0–2 the nock moves linearly from its release position back to brace. From frame 2 the limbs rebound toward the archer with a damped spring (`springFrequencyHz` 10.6, `springDampingRatio` 0.26), fitted within 0.3° of her keys for a provisional in-plane full draw of 0.73 m from the grip (pending Jesse approval of side-on poses), and the nock stays straight behind brace at constant string length. Enable `useReleaseTable` to interpolate her rebound keys instead. The rebound scales with the bend at release and ends at brace by frame 14 (0.233 s) or `releaseSettleSeconds`. `releaseDuration` is kept for compatibility but no longer times the release. Existing saved components keep their previously serialized spring values.
- **Fallback:** without all four limb bones, the same solve bends virtual tips around Epsilon's default joints (base at z ±0.08, middle at z ±0.40), in the same derived frame. A placeholder with no bow bones derives that frame from the default geometry. Assigned or found `Bow_Tip_Top`/`Bow_Tip_Bottom` helpers are moved to the virtual tips, and the LineRenderer draws top tip, nock, bottom tip when there is no `Bow_Nock`. To derive the frame on a placeholder, provide `Bow_Grip`, a resting nock and both tips.
- **Read-only state:** `UsesLimbBones`, `FlexDegrees`, `HandGap`, `NockClamped`, `CurrentStringLength`, `RestStringLength`, `NockLocal`.
- **Test:** `mcs -langversion:latest -out:/tmp/bowtests.exe combat/Tests/BowLimbSolverTests.cs combat/Tests/BowFrameTests.cs combat/Tests/BowNewAnchorTests.cs combat/Tests/BowProvisionalDrawTests.cs combat/Scripts/Weapons/BowLimbSolver.cs combat/Scripts/Weapons/BowFrame.cs && mono /tmp/bowtests.exe`.
- Do not animate the bow limb bones or `Bow_Nock` in clips; the rig drives them in `LateUpdate`.
