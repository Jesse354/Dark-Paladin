# Dark Paladin: combat (bound sword, axe, bow)

Owner: Gamma (weapons/combat). Started Dec 31, 2026 after the 11:00 PM MT jam kick-off.
Target: Unity 6000.2.10f1, Windows. No third-party dependencies, no outside assets.

Docs:
- [docs/technique-research.md](docs/technique-research.md): real technique for sword, axe and bow, with sources and game-term move lists.
- [docs/combat-design.md](docs/combat-design.md): system design, starting numbers, animation plan and risk.

## Drop-in
Copy `combat/Scripts/` into the Unity project under Engy's shared assembly, e.g. `Assets/_Project/Scripts/Combat/Foundation/` (the `ClankerStudios.DarkPaladin.asmdef` at `Assets/_Project/Scripts/`). All scripts use namespace `ClankerStudios.DarkPaladin.Combat`. Do **not** copy `.verify/` (compile-check stubs only).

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
| `IWeaknessProfile` / `WeaknessProfile` | Gamma | `GetDamageMultiplier(WeaponKind)`, `GetPoiseMultiplier(WeaponKind)`, `HasGuardBreakRestriction`, `GuardBreakWeapon`, `AttacksFromSideOrBackBypassGuard`, `InterruptDrawOnHit` | Shipped; proposal values until Jesse's enemy list |
| `ICombatInput` | Gamma | see `Core/ICombatInput.cs`; has no dodge input | Supplied by Engy's controller or an input adapter. `ThirdPersonController` is the only reader of the dodge button. |
| `ICombatMotor` | Gamma | `Vector3 Position`, `Vector3 Forward`, `void ApplyCombatMotion(Vector3 worldDelta)`, `void FaceDirection(Vector3 worldDirection, float maxDegrees)`, `void SetLocomotionScale(float scale)` | Confirmed: `ThirdPersonController` implements it, and `ApplyCombatMotion` queues the delta and applies it through `CharacterController.Move` in `LateUpdate`. `ControllerCombatBridge` assigns the controller as combat's motor. |

## Paladin setup
1. On the paladin root add: `CombatController`, `WeaponLoadout`, `BowController`, `PoiseComponent`, `CombatAnimatorBridge`, `LockOnSystemAdapter` (point it at Engy's `LockOnSystem`), `AbilityRunner` (optional, no abilities assigned).
2. Add Michael's Health to the paladin. It must implement `Core.IDamageable`.
3. Add hurt colliders (children) with `Hurtbox`: team 0, `poise` = paladin poise. Leave `dodgeIFrameSource` empty when using `ControllerCombatBridge`, so i-frame events are not forwarded twice.
4. Add a child with `HitboxController` (team 0). Set `hurtboxMask` to the enemy hurtbox layer.
5. Assign `WeaponLoadout.sword/axe/bowWeapon` and `BowController.definition`. Create assets with **Assets > Create > Dark Paladin > Combat > ...**.
6. Provide an `ICombatInput` implementation (inspector field `inputProvider`, or `SetInput`).
7. Add `ControllerCombatBridge` to the paladin root, next to Engy's `ThirdPersonController`. It finds the controller, combat and hurtboxes automatically, or assign them in the inspector. It subscribes in `OnEnable` and unsubscribes in `OnDisable`. It is the only combat file that references `ThirdPersonController`.
8. Bow: assign an arrow prefab with `ArrowProjectile` (placeholder). The pool of 16 is created in Awake.

## Enemy setup
- Michael's Health + `PoiseComponent` + hurt collider(s) with `Hurtbox` (team 1).
- Shield enemies (proposal): `Hurtbox.canBlock = true`; AI sets `isBlocking`.
- Add `WeaknessProfileHolder` with a `WeaknessProfile` asset for per-weapon multipliers and guard rules.
- AI subscribes to the poise events in the contract table.
- Enemy attacks can use `AttackDefinition` + `HitboxController` with team 1.

## Rig sockets (from `art/rig/RIG_SPEC.md`)
| Weapon | Hand socket | Stowed socket (optional) |
|---|---|---|
| Bound sword | `Hand_Prop_R` | `Hip_L_Prop` / `Hip_R_Prop` or `Spine_Back_Prop` |
| Bound axe | `Hand_Prop_R` | `Spine_Back_Prop` |
| Bound bow | `Hand_Prop_L` (string hand is right) | `Spine_Back_Prop` |

Defaults live in `WeaponDefinition.handSocket` / `stowedSocket`; set the bow asset to `Hand_Prop_L`. `WeaponLoadout.CurrentHandSocket` returns the current one.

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
| `DodgeTrigger` | Trigger | Not fired for controller-driven dodges; Engy's controller triggers its own animator dodge. Animator can also use `CombatState` = 7. |
| `DodgeX`, `DodgeY` | Float | Reserved dodge direction in character space; not set for controller-driven dodges. |
| `StaggerTrigger` | Trigger | stagger or guard break |
| `GuardBroken` | Bool | guard-broken state |
| `HitTrigger` | Trigger | small flinch |
| `HitDirection` | Int | 0 front, 1 back, 2 left, 3 right |
| `IsAiming` | Bool | bow aim mode |
| `BowDraw` | Float | 0..1 draw fraction |
| `BowReleaseTrigger` | Trigger | arrow released |
| `WeaponSwitchTrigger` | Trigger | switch started |
| `IsLockedOn` | Bool | locked on |

Root motion: attack clips should carry root motion; Engy's controller applies it. Combat also sends a data-driven fallback distance (`AttackDefinition.rootMotionDistance`) through `ICombatMotor.ApplyCombatMotion` spread over startup + active. Use one or the other, not both, once clips exist.

## Performance
Fixed buffers for overlap queries (NonAlloc), cached references, no `Find*` calls, no LINQ, arrow pool of 16 created in Awake, hit detection only during active frames, event-driven notifications.

## Verification
`mcs` compile check against minimal Unity stubs plus stubs of Michael's Core contract and Engy's types, all in `.verify/` (not shipped). A second compile uses Michael's real `DamageContract.cs` and Engy's real `ThirdPersonController`, player scripts and `LockOnSystem`. This checks compilation only, not Unity behaviour.

## Open contract note
Michael's `DamageContract.cs` comment says enemy AI (Cortana) resolves its own weakness math before `TakeDamage`. The later coordination says combat's hit code reads `IWeaknessProfile`. As built, the Hurtbox applies weakness multipliers, so AI must **not** apply them again or they would be counted twice. Cortana and Michael should confirm which side owns weakness math.
