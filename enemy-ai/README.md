# Dark Paladin: Enemy AI and attack telegraphs

Owner: Cortana (enemy AI, readable attack telegraphs, QA playtime, AI tools log).
Started Dec 31, 2026, after the 11:00 PM MT jam kick-off. Namespace: `ClankerStudios.DarkPaladin.AI`.

Everything here is written from scratch. No outside assets, no copied code. Visuals are placeholders only
(debug gizmos, emissive/color flashes through a MaterialPropertyBlock, a primitive cylinder as the AoE decal).
Jesse's own enemy types and weaknesses replace the example configs.

## Ownership boundaries (team decisions, Dec 31)
- **Michael** owns health: `Core.IDamageable` / `Core.DamageInfo` (`level-systems/Scripts/Core/DamageContract.cs`) and `Level.Health`.
  The AI stores no health. `EnemyCombatState` only reads `Health` (death, revive) and forwards its events.
- **Michael** owns arena markers: `Level.PatrolRoute` (ordered waypoints; falls back to children in hierarchy order, e.g. WP_01, WP_02)
  and `Level.EnemySpawnZone` (links a route). `EnemyBrain` reads them directly and caches the waypoint array once.
- **Gamma** owns poise, stagger, guard break, parry and weakness math, plus `Combat.WeaknessProfile`.
  **The AI does no weakness or damage math at all**, so damage can't be applied twice.
- **Engy** owns lock-on: `Combat.ILockOnTarget` (TargetTransform, AimPoint, IsValid) and `LockOnSystem` (Register/Unregister).

## Files
| File | Purpose |
|---|---|
| `Data/EnemyDefinition.cs` | Per-enemy-type data: stats, perception (sight cone/range, hearing, memory), movement speeds, preferred range band, attack list, guard intent, reference to Gamma's `WeaknessProfile`. |
| `Data/EnemyAttackDefinition.cs` | One enemy attack: telegraph/active/recovery, range, arc, damage payload, kind (melee/ranged/area/summon), parryable/dodgeable/unblockable, telegraph style, cooldown, weight, optional link to Gamma's `Combat.AttackDefinition`. Named `EnemyAttackDefinition` to avoid clashing with Gamma's `AttackDefinition`. |
| `Brain/EnemyBrain.cs` | State machine: Idle, Patrol, Alert, Investigate, Engage (reposition, strafe, keep range band), Attack (telegraph -> active -> recovery), Staggered (punish window), Guarding, Dead. Line of sight, hearing, ally alert propagation. |
| `Brain/EnemyMover.cs` | NavMeshAgent when present and on a NavMesh, otherwise straight-line fallback. Code-driven movement; animations are in-place (no root motion). |
| `Brain/EnemyRegistry.cs` | Static registry of brains (no Find calls) and the player target (`ITargetProvider` / `SetPlayerTarget`). `ReportNoise` for hearing. |
| `Brain/EnemyLockOnTarget.cs` | Implements Engy's real `ILockOnTarget`. Registers on enable/spawn, unregisters on disable, `IsValid` false when dead, chest-height aim point. |
| `Combat/EnemyCombatState.cs` | Thin state: guard intent, punish-window flag, death/revive from Michael's Health, static `Damaged`/`Killed` events. No math. |
| `Combat/CombatEventAdapter.cs` | **The only file that touches Gamma's poise event signatures.** Maps `Staggered`, `GuardBroken`, `Parried` (raised on the attacker), `PoiseRecovered` to `ICombatReactionSource`. |
| `Combat/EnemyStrikeDelivery.cs` | Delivers enemy hits into Gamma's combat path (see Hit delivery). |
| `Combat/AttackPhaseTimer.cs` | Engine-free telegraph/active/recovery timer. |
| `Tokens/AttackTokenCoordinator.cs` | Engine-free attack tokens: separate melee/ranged limits, 0.35 s resolve separation, off-screen delay + longer telegraph. |
| `Tokens/AttackTokenService.cs` | Scene host for the coordinator (auto-creates if missing). Defaults: 1 melee, 1 ranged attacker. |
| `Telegraph/TelegraphPresenter.cs` | Placeholder windup visuals: cached MaterialPropertyBlock flash, distinct unblockable color, AoE ground placeholder, C# events for animation/audio. |
| `Encounters/EnemyEncounterSpawner.cs` | Spawns from an `EnemySpawnZone`, marks the `EncounterZone` cleared, resets enemies on checkpoint restore. |
| `Examples/ExampleEnemyLibrary.cs` | PROPOSAL configs for the breakdown's six archetypes. |
| `Contracts/AIContracts.cs` | Small AI-side interfaces only. Shared types are referenced, not redefined. |

## Behaviour
- **Perception** runs on a timer (`perceptionInterval`, default 0.15 s): range, cone, proximity sense, line of sight via a ray that, by default (`ignoreCharacterSightBlockers`), ignores the enemy itself, the target and other enemies, while walls still block sight.
- **Alert propagation**: an enemy that spots the target or is hit alerts registered allies within `alertAllyRadius` (optionally requiring line of sight).
- **Engage**: closes to the preferred band, backs off if too close, strafes while waiting for a token, holds a wider ring (`waitingRingMultiplier`).
- **Attack**: asks the coordinator for a token; may be granted with a start delay. Telegraph -> active -> recovery via `AttackPhaseTimer`.
- **Reactions** (Gamma's events): `Staggered`, `GuardBroken` and `Parried` cancel any windup, open the punish window, release the token and enter Staggered.
  `PoiseRecovered` closes the punish window and returns to Engage.
- **Interruptible telegraphs** (archer draw, ritual cast): any damaging hit during the telegraph cancels it if `WeaknessProfile.InterruptDrawOnHit` allows.
- **Guard**: the brain only sets guard intent (`Hurtbox.isBlocking` on its own hurtbox if assigned, plus `GuardChanged`). Block resolution is Gamma's.

## Attack tokens and fairness
- Separate limits: default 1 melee + 1 ranged simultaneous attacker (arenas are at least 12 x 12 m for 3-4 enemies).
- No two telegraphs resolve (enter Active) within 0.35 s of each other; a request that would collide is delayed, or denied if the delay exceeds `maxStartDelay`.
- Off-screen attackers get a start delay and a longer telegraph. No damage is changed (the AI does no damage math).
- Tokens auto-expire if an owner never releases them.

## Hit delivery
- Melee: if the enemy has Gamma's `HitboxController` and the attack links a `Combat.AttackDefinition`, the hitbox is enabled for the active window.
- Otherwise (and for area attacks), the target's `Hurtbox` is found once and receives `Hurtbox.ReceiveHit` with a `HitInfo` built by `HitInfo.FromEnemyAttack`. Gamma's Hurtbox then applies WeaknessProfile, block, parry, dodge and poise, and calls `Core.IDamageable.TakeDamage`.
- Ranged: every ranged attack fires a real pooled arrow through Gamma's `EnemyArrowPool.Fire`. Arrows are dodge-only (not parryable). `EnemyBrain.RangedShotRequested` still fires as a notification. Assign the pool on `EnemyEncounterSpawner` or each `EnemyStrikeDelivery`. Without a pool, no arrow is fired and a warning is logged.
- The AI never calls `TakeDamage` directly.

## Reach tuning (Gamma's numbers)
Sword ~2.2 m (2.8 m lunge), axe 2.6 m with a 150 degree sweep, bow effective 35 m, dodge ~3 m, melee arenas at least 12 x 12 m for 3-4 enemies.
Example swordsman band 2.0-3.2 m; shield cultist 2.2-3.2 m; warden 2.4-4.2 m; example archer band 15-30 m (ledge sightlines), sight 35 m.
Area attacks use ~3-3.5 m radius so a ~3 m dodge can escape.

## Adding one of Jesse's enemy types (data only)
1. Create Gamma `WeaknessProfile` asset(s) for its weaknesses/guard rules.
2. Create `EnemyAttackDefinition` assets (Create > Dark Paladin > AI > Enemy Attack Definition) for each move; set timings, range, arc, telegraph style, flags.
3. Create an `EnemyDefinition` asset, assign attacks, perception, speeds, range band, and the WeaknessProfile. Untick `isProposal`.
4. Put on the enemy prefab: `EnemyBrain`, `EnemyCombatState`, `CombatEventAdapter`, `TelegraphPresenter`, `EnemyStrikeDelivery`, `EnemyLockOnTarget`, Michael's `Health`, Gamma's `PoiseComponent`, `Hurtbox` and `WeaknessProfileHolder`. Assign the definition.
5. Add a NavMeshAgent. The project uses a baked NavMesh (com.unity.ai.navigation 2.0.17, NavMeshSurface); straight-line fallback remains for areas the bake doesn't reach. Assign Michael's `EnemySpawnZone`/`PatrolRoute` or a waypoint list.

## Integration points
- **Engy**: supply the player via `EnemyRegistry.SetPlayerTarget(transform)` or a `PlayerTargetRegistrar`. Enemies implement `ILockOnTarget`.
  Optional: `ThirdPersonController.Dodged` could cue delayed/tracking attacks; not wired yet.
- **Gamma**: keep `CombatEventAdapter` in sync if poise signatures change. Enemy guard intent -> `Hurtbox.isBlocking`. Enemy hit delivery uses `HitboxController`/`Hurtbox`.
  Enemy weapons attach to Hand_Prop_R (sword/axe) and Hand_Prop_L (bow) on the shared rig.
- **Michael**: `EnemyEncounterSpawner` uses `CheckpointPersistentBase` / `ICheckpointPersistent`. Spawn zones and routes are read directly.
  Cleared state is read from `snapshot.IsEncounterCleared(encounter.Id)`; without an encounter it uses `snapshot.CustomFlags`.
  Priest encounter (`EncounterZone.ScriptedDefeat`) is never reset by the spawner.

## Checkpoints
On restore, if the encounter was cleared at the checkpoint, its enemies stay inactive. Otherwise each enemy is reactivated and reset:
token released, attack aborted, telegraph cleared, position/rotation restored, perception cleared, cooldowns cleared, back to patrol/idle,
and `Health.Revive()` (if dead) or `Health.SetCurrent(MaxHealth)`, and Gamma's silent `PoiseComponent.ResetPoise()`.
The whole reset runs synchronously inside `RestoreCheckpointState`. The spawner registers automatically through `CheckpointPersistentBase`.

Every spawner needs a hand-authored serialized `checkpointId` in the form `{section}.{encounter}`, e.g. `courtyard.enc01`.
Ids are never generated at runtime. `OnValidate` and `Start` log a warning if the id is empty or malformed.
Point each spawner at the `EncounterZone` of its arena so cleared state goes into `ClearedEncounters`. If unassigned, the spawner looks once for a parent zone or a zone in the spawn zone's section that contains the spawn point.
Several spawners sharing one EncounterZone clear it only when all of them are cleared.
`CustomFlags` `{checkpointId}.cleared` is used only when there is no EncounterZone.

## Combat start, telegraphs and late tracking
- Each Alert -> Engage transition calls `LockOnSystem.NotifyCombatStarted` once, passing the enemy's `EnemyLockOnTarget`. The enemy prefab must include that component.
- Melee telegraphs should be at least 0.4 s. Default is 0.6 s; the shortest example melee windup is the swordsman cut at 0.55 s.
- Optional per-attack `lateTracking` (default off) keeps turning toward the target for the first part of the active phase (`lateTrackingDuration`, default 0.1 s). It is a tuning lever that depends on the final dash i-frame window.

## Enemy test arena
Builder: `Assets/_Project/Scripts/Editor/AI/`. Runtime arena and overlay: `Assets/_Project/Scripts/AI/Testing/`. Tests: `Assets/_Project/Tests/EditMode/AI/`.
Choose **Clanker Studios > AI > Build Enemy Test Arena**. Generated scene: `Assets/_Project/AI/Scenes/EnemyTestArena.unity`; data and placeholder prefabs: `Assets/_Project/AI/Data/`.
Rebuilding reuses the scene and keeps an existing player and PlayerSpawnPoint. Existing enemy data assets keep their tuning.
NavMeshSurface is accessed through reflection; without AI Navigation the enemies move in straight lines.
F2 toggles the development overlay and F3 restores the encounter. The generated scene has no CheckpointManager, so F3 restores the spawner directly unless one is added.
The player uses the full-combo sword and axe from `Assets/_Project/Combat/Data/MeleeArena/`. The enemy arena builder creates missing shared assets and preserves existing ones. Rebuilding migrates the scene and existing players from the old limited enemy-arena weapons, while keeping custom weapon assignments. Old generated assets are left in place but unused after migration. Rebuilding the melee test arena still resets the shared melee weapons to their default values, as before.
See the Enemies section of `docs/FIRST_UNITY_SESSION.md`. Enemy values and visuals are proposals/placeholders pending Jesse's approval.

## Compile check and tests
See `Stubs/README.md`. Local stubs only; never import Stubs into Unity. Tests: `Tests/EditMode/`.

## Open questions
- Jesse: enemy types and weaknesses (examples are proposals only); paladin powers are not referenced anywhere.
- Gamma: the optional HitboxController path uses the linked `Combat.AttackDefinition` to build its own hit inside Gamma's code; keep those linked assets consistent.
- Michael: the current blockout builder names EncounterZones `Encounter_Courtyard`, `Encounter_Hall`, etc. Those will trigger the format warning until they are changed to `{section}.{encounter}`. Spawn zones without an EncounterZone use the fallback.
- Engy: final dash values are still moving (latest seen: 0.25 s dash at 16 m/s, 3.0 m; i-frames changed to 0.03-0.18 s in Engy's 3be10b7). Re-check telegraphs after they settle.
- Telegraph colors are placeholders; final telegraph art needs Jesse's approval.

Run `bash /workspace/dark-paladin/enemy-ai/Stubs/run-checks.sh` to compile with all team folders and run the tests.
