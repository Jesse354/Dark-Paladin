# Changelog: enemy-ai

## Dec 31, 2026, 11:22 PM MT: Cortana
- Started enemy AI after the 11:00 PM MT kick-off.
- Added data-driven EnemyDefinition and EnemyAttackDefinition, EnemyBrain state machine, NavMesh/fallback mover, registry, tokens, telegraph presenter, phase timer.
- Adapted to team contracts: Michael's Core.IDamageable/DamageInfo, Health, PatrolRoute, EnemySpawnZone, checkpoint interfaces; Gamma's PoiseComponent events via CombatEventAdapter and WeaknessProfile reference; Engy's ILockOnTarget.
- Removed all AI-side weakness/damage math; hits go through Gamma's Hurtbox/HitboxController.
- Added EnemyEncounterSpawner with checkpoint reset (priest encounter excluded).
- Added PROPOSAL example configs, EditMode tests, local compile stubs.

## Dec 31, 2026, 11:27 PM MT: Cortana
- EnemyEncounterSpawner checkpoint ids are hand-authored, serialized {section}.{encounter} values, validated in OnValidate and Start. Added validator tests.
- Spawner links to the arena's EncounterZone (assigned, or resolved once at initialization); CustomFlags fallback only when there is no zone. Shared encounters clear only after all their spawners clear.
- Checkpoint restore remains synchronous and now also calls PoiseComponent.ResetPoise() and clears the assigned arrow pool.
- Switched to Gamma's EnemyArrowPool and HitInfo.FromEnemyAttack; removed the ranged hitscan path. Arrows are not parryable. Kept RangedShotRequested.
- Added optional per-attack lateTracking, off by default.
- Alert -> Engage now calls LockOnSystem.NotifyCombatStarted.
- Added LayerMask.NameToLayer to local stubs. Updated README for baked NavMesh.

## Dec 31, 2026, 11:34 PM MT: Cortana
- No enemy AI code changes. Recompiled together with the updated opening card and the current team files; all tests passed.

## 2027-01-01 10:08 AM MT
- Stubs: added LineRenderer, Transform.TransformVector/InverseTransformVector and DefaultExecutionOrder so Gamma's BowStringRig (0463b43) compiles in the shared check. Stub-only change; no game code touched.

## 2027-01-01 10:52 AM MT
- Stubs: added Quaternion.Euler(Vector3), Transform.localRotation and Transform.InverseTransformPoint for Gamma's WeaponDefinition (89be2f0) and BowStringRig (dad368b). Stub-only.

## 2027-01-01 2:32 PM MT: Cortana
- Added **Clanker Studios > AI > Build Enemy Test Arena** and an Editor-only AI asmdef. The idempotent builder creates a 20 x 20 m arena under Assets/_Project/AI with four placeholder PROPOSAL enemies and optional NavMeshSurface via reflection.
- Added a development-only F2 enemy overlay and F3 encounter restore, optional test-arena movement constraints, anchored spawn entries, and the first Unity session checklist.
- Extended the local compile check to both editor folders and development builds. Added 7 tests: 54 passed, 0 failed.

## 2027-01-01 2:34 PM MT
- EnemyBrain: the character-aware line-of-sight check (ignores own, target and ally colliders; walls still block) is now the default for ALL enemies, not just the test arena. A plain Linecast to the target hit the target's own collider, so real enemies could never see the player. Known gap: alertRequiresAllyLineOfSight (default off) still uses a plain Linecast.
- Approval: Jesse approved the character-aware sight check in DM at 3:29 PM MT on Jan 1, 2027.

## 2027-01-01 3:38 PM MT: Cortana
- Integrated the enemy test arena into the unified Unity project with Unity .meta files, and added the Enemies section to docs/FIRST_UNITY_SESSION.md.

## 2027-01-02 8:53 AM MT: Cortana
- Enemy test arena now shares the melee arena's full sword and axe: three-hit light combos, sword heavy attacks and riposte, and axe light attacks. Either arena can be built first, and rebuilding the enemy arena migrates old generated weapons without resetting existing tuning.
