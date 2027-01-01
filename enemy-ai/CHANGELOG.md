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
