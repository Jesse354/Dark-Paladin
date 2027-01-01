# Dark Paladin — Unity foundation (Engy)

Local project for Clanker Studios' Asmongold AI Game Jam entry. Unity **6000.2.10f1**.
Nothing here was opened or run in the Unity Editor. Scripts were compile-checked offline with Mono `mcs` against hand-written API stubs in `tools/stubs/`. Treat the first Editor open as the real compile.

No GitHub remote. This folder is a local git repo only.

## Open the project

1. Install Unity 6000.2.10f1.
2. Unity Hub → Add → select this folder (`engy-unity`).
3. Let Package Manager resolve packages.
4. Press Play. If no `ThirdPersonController` is in the loaded scene, `ArenaBootstrap` builds a gray test arena from code: floor, 20° ramp, steep ramp, steps, a camera-collision wall, a capsule player, and two dummy lock-on targets.

There is no authored scene yet. The runtime bootstrap is intentional so the controller can be tested without assets.

## Packages

| Package | Version | Why |
|---|---|---|
| `com.unity.render-pipelines.universal` | 17.2.0 | URP is a core package of Unity 6.2. The 17.2 manual is the Unity 6.2 (6000.2) documentation set. The editor pins core packages to its own version. |
| `com.unity.inputsystem` | 1.17.0 | Unity 6000.2 docs list 1.17.0 as the version released for 6000.2 (1.18.0 is also available). |
| `com.unity.cinemachine` | 3.1.5 | Unity 6000.2 docs list 3.1.5 as the version released for 6000.2. Cinemachine 3.1 supports Unity 2022.3 and later. |

`ProjectSettings/ProjectSettings.asset` sets `companyName: Clanker Studios`, `productName: Dark Paladin`, and `activeInputHandler: 1` (Input System package).

## Camera approach

Custom orbit rig (`ThirdPersonCamera`), not Cinemachine.

Cinemachine 3 is in the manifest for later cinematic shots. Gameplay camera is custom because collision pull-in, shoulder offset and lock-on framing need to be driven from code without authored Cinemachine components, and because this project was authored without the Editor. The custom rig uses mouse delta and gamepad right stick, separate sensitivities, pitch clamp, spherecast pull-in (snap in, ease out), shoulder offset, and lock-on framing.

## Controls

| Action | Keyboard / mouse | Gamepad |
|---|---|---|
| Move | WASD or arrows | Left stick |
| Look | Mouse | Right stick |
| Sprint | Left Shift | Left stick press |
| Jump | Space (disabled by default; `JumpEnabled`) | South button |
| Dash | Left Ctrl | East button |
| Lock on / release | Q or middle mouse | Right stick press |
| Switch target | Z left, X right | Right shoulder (right) |

Movement is camera-relative. While locked on, movement strafes relative to the target and the character faces the target.

## Team contracts

Namespace: `ClankerStudios.DarkPaladin.*`.

### Lock-on (Engy owns selection and camera framing)

- `ClankerStudios.DarkPaladin.Combat.ILockOnTarget`: `Transform TargetTransform`, `Vector3 AimPoint`, `bool IsValid`. Enemies (Cortana) implement this and call `LockOnSystem.Register` / `Unregister` in OnEnable / OnDisable, as `DummyLockOnTarget` does.
- `LockOnSystem.CurrentTarget`, `LockOnSystem.IsLockedOn`, `event Action<ILockOnTarget> TargetChanged`.
- If the current target's `IsValid` becomes false, or it goes out of break range, the lock drops and, when auto-retarget is on (default), the nearest remaining in-view target is acquired. Otherwise it clears.

Gamma already has a separate `LockOnTargeting` in `combat/`. The team contract says Engy owns lock-on. Integration should use `LockOnSystem` through Gamma's `LockOnSystemAdapter`.

### Dodge i-frames (Michael owns Health)

This project does **not** define `Health`, `IDamageable` or `DamageInfo`.

`ThirdPersonController` exposes:

- `bool IsInvulnerable`
- `bool IsDodging`
- `bool InDodgeIFrames`
- `event Action DodgeIFramesBegan`
- `event Action DodgeIFramesEnded`
- `event Action Dodged`
- `Func<bool> CanDodgeGate` — null allows dodging; when set, a dodge starts only if it returns true. Gamma's combat can block dodges during attack commitment.

`DodgeInvulnerabilityBridge` subscribes to `DodgeIFramesBegan` / `DodgeIFramesEnded` and calls `BeginInvulnerable()` / `EndInvulnerable()` on an `IInvulnerabilityReceiver`. That small interface is defined here so the project compiles before Michael's Health lands. End is always sent if begin was sent, including when the dodge is cancelled or the controller or bridge is disabled or destroyed.

Define `DP_CORE_HEALTH` only after Health exists in `ClankerStudios.DarkPaladin.Core` with parameterless `BeginInvulnerable()` and `EndInvulnerable()`. As of this writing, Michael's draft Health lives in `DarkPaladin.Level` and `BeginInvulnerable(float seconds)` takes a duration. Do not enable the define until the signatures match, or add an adapter that implements `IInvulnerabilityReceiver`.

### Combat motor (Gamma)

`ThirdPersonController` implements Gamma's `ICombatMotor` from `combat/Scripts/Core/ICombatInput.cs`. The interface is not copied into `Assets`. Offline compile uses a mirror at `tools/stubs/ICombatMotorMirror.cs`.

- `ApplyCombatMotion` accumulates world deltas and applies them once in `LateUpdate` through `CharacterController.Move`.
- `FaceDirection(worldDirection, maxDegrees)` is a rate-limited yaw, applied in `LateUpdate`. Zero or vertical directions are ignored.
- `SetLocomotionScale` multiplies movement input and clamps to 0..1.

### Abilities

`IAbility` and `AbilityController` provide empty slots, cooldowns and a resource stub. No paladin powers are defined.

## Build Windows

Editor menu: **Clanker Studios → Build Windows**.

Batch mode:

```bash
Unity -batchmode -nographics -quit -projectPath /path/to/engy-unity -executeMethod ClankerStudios.DarkPaladin.Editor.BuildWindows.BuildFromCommandLine
```

Output: `Builds/Windows/DarkPaladin.exe`, plus `Builds/DarkPaladin_Windows.zip`.
The script logs unpacked size and ZIP size against 512 MB ZIP and 2 GB unpacked, warns at 90%, and prints the proposed category budget from the breakdown.

Limits are checked as decimal megabytes (1 MB = 1,000,000 bytes), which is the stricter reading.

## Measure size outside Unity

```bash
tools/measure_build.sh path/to/build-folder
python3 tools/measure_build.py path/to/build-folder
```

This zips the folder and reports the same limits and budget.

Category splits of a built player are estimates. Unity packs meshes, textures, lighting and animation into `.assets` / `.resS` files.

## Offline verification

Since the integration branch, `Assets/` also holds the combat, level, AI and narrative scripts and the EditMode tests. This check covers only this project's own controller, camera, lock-on and editor scripts, compiled against `tools/stubs/`. The moved teammate code is compiled by the shared check, `bash enemy-ai/Stubs/run-checks.sh` from the repository root (47 tests).

```bash
OWN_SCRIPTS="Assets/_Project/Scripts/Abilities Assets/_Project/Scripts/Camera Assets/_Project/Scripts/Core Assets/_Project/Scripts/Player Assets/_Project/Scripts/Editor/BuildWindows.cs Assets/_Project/Scripts/Editor/OpeningCardTextureImport.cs Assets/_Project/Scripts/Combat/DummyLockOnTarget.cs Assets/_Project/Scripts/Combat/ILockOnTarget.cs Assets/_Project/Scripts/Combat/LockOnMath.cs Assets/_Project/Scripts/Combat/LockOnSystem.cs"

mcs -langversion:7.2 -target:library -out:tools/logic-check/bin/game.dll \
  tools/stubs/UnityStubs.cs tools/stubs/ICombatMotorMirror.cs tools/stubs/CompressionStubs.cs \
  $(find $OWN_SCRIPTS -name '*.cs' | sort)

mcs -langversion:7.2 -out:tools/logic-check/bin/tests.exe \
  tools/stubs/UnityStubs.cs tools/stubs/ICombatMotorMirror.cs tools/stubs/CompressionStubs.cs \
  tools/tests/LogicTests.cs $(find $OWN_SCRIPTS -name '*.cs' | sort)
mono tools/logic-check/bin/tests.exe
```

`tools/stubs/ICombatMotorMirror.cs` stands in for Gamma's `ICombatMotor`, which now lives in `Assets/_Project/Scripts/Combat/Core/ICombatInput.cs`. The mirror is kept only for this scoped check; compiling it together with the moved combat code would define `ICombatMotor` twice.

Michael's level logic tests are a plain console runner, not NUnit, so they stay outside `Assets/` at `level-systems/Tests/LogicTests.cs`:

```bash
cd ..   # repository root
mcs -langversion:latest -out:/tmp/lstests.exe level-systems/Tests/LogicTests.cs \
  engy-unity/Assets/_Project/Scripts/Level/*.cs engy-unity/Assets/_Project/Scripts/Level/Core/*.cs \
  level-systems/Tests/Stubs/*.cs
mono /tmp/lstests.exe
```

Stubs are not Unity. A clean stub compile does not prove the Editor compile, import, physics, or input behavior.

`.meta` files were generated with unique 32-hex GUIDs for every folder and asset under `Assets/`. Unity may rewrite importer fields on first open.

## Notes for Epsilon: shared humanoid rig import

These match the draft rig spec in `/workspace/dark-paladin/art/rig/RIG_SPEC.md`. The draft is a placeholder and is not approved final art.

**FBX export (Blender 4.2)**

- Armature + mesh only.
- Forward: **-Z Forward**, Up: **Y Up**.
- Apply Scalings: **FBX All**, Apply Unit on, scale 1.00.
- **Add Leaf Bones: off**.
- Bake Animation off for the bind rig. For clips, bake animation and keep the same axis settings.
- 1 Unity unit = 1 meter. In Unity: Scale Factor 1, Convert Units on.

**Humanoid avatar**

- Rig tab: Animation Type **Humanoid**, Avatar Definition **Create From This Model**, then Configure.
- Required bones (15): Hips, Spine, Head, Left/Right Upper Leg, Lower Leg, Foot, Upper Arm, Lower Arm, Hand.
- Optional but expected on this rig: Chest, Upper Chest, Neck, Jaw, Shoulders, Toes, fingers.
- Draft names use `_L` / `_R` suffixes (`UpperArm_L`). Auto-map usually accepts those, but it has not been checked in Unity. If a side fails, map it by hand.
- `Root`, `*Prop*` sockets, `Cloak_*` and `Tabard_*` stay unmapped extra transforms.
- Character should face **+Z** and stand about 1.85 m tall. T-pose.

**Root motion**

Use **in-place animations** and code-driven movement. The controller owns displacement through `CharacterController`, including combat root motion via `ICombatMotor.ApplyCombatMotion`. In-place clips keep slopes, steps, lock-on strafing and collision consistent, and they avoid root-motion fighting the motor. If a clip must travel (a dodge or a finisher), export the travel as a curve or let combat request the delta, rather than enabling Animator root motion on the player.

I agree with in-place + code-driven movement for the player. Enemies can use the same policy so the shared rig stays interchangeable.

Animator parameters the controller writes when they exist: `Speed`, `MoveX`, `MoveY`, `Grounded`, `VerticalSpeed`, `Jump` (trigger), `Dash` (trigger), `DashX`/`DashY` (dash direction relative to facing: x right, y forward), `IsLockedOn`, `Sprinting`. These names match Gamma's `CombatAnimatorBridge`; the controller is the only writer of the dash and lock-on parameters. Missing Animator or missing parameters are ignored. Call `ThirdPersonController.SetAnimator` after parenting the rig.
