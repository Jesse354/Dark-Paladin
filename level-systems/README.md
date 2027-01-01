# Dark Paladin: level systems (placeholder)

Owner: Michael. Placeholder level systems for the temple raid demo: health, checkpoints,
prisoner choices, encounter/door helpers, and a script-driven graybox of the linear descent.

Everything here is placeholder (grey primitives, debug markers). No final art, no outside assets.
Nothing in this folder creates a repo; it lives in the shared `/workspace/dark-paladin` git history.

## Files

| File | What it does |
|---|---|
| `Scripts/Core/DamageContract.cs` | Shared damage contract in `ClankerStudios.DarkPaladin.Core`: `IDamageable` (`void TakeDamage(DamageInfo info)`, `bool IsDead`) and `DamageInfo` (`amount`, `source`, `hitPoint`, `hitDirection`). |
| `Scripts/Health.cs` | Shared `Health` for the paladin and every enemy. Implements `IDamageable`. Max/current HP, `Heal`, i-frames, `Died` (once per life), `Revived`, `IsDead`. Pure HP only. |
| `Scripts/ICheckpointPersistent.cs` | Interface for objects saved in a checkpoint snapshot (`CheckpointId`, capture, restore). |
| `Scripts/CheckpointSnapshot.cs` | `CheckpointSnapshot` (player health, cleared encounters, door states, prisoner decisions, custom flags), `PrisonerDecision` enum, and `RunDecisions` (persistent per-run choices, never rolled back, with text Export/Import). |
| `Scripts/CheckpointManager.cs` | Singleton. Records the last checkpoint and snapshot, restores on death, raises `ScriptedDefeatTriggered` for the priest fight. Also `PlayerMarker` and `CheckpointPersistentBase`. |
| `Scripts/Checkpoint.cs` | Trigger volume with an id and a spawn transform. Activates when the player enters. |
| `Scripts/EncounterZone.cs` | Encounter with id, cleared state, `OnStarted`/`OnCleared`, optional door locks, and the `ScriptedDefeat` flag. |
| `Scripts/TempleDoor.cs` | Placeholder door, open/closed, optional lock, saved in the snapshot. Moves a child named `Slab`. |
| `Scripts/PrisonerChoice.cs` | Prisoner interactable: id, prompt, Free / Leave. Records the decision; presentation-only `OnFreed`/`OnLeft`. |
| `Scripts/PatrolRoute.cs` | `PatrolRoute` (ordered waypoint list, children `WP_01`, `WP_02`... in order) and `EnemySpawnZone` (id, box size, linked route) for the AI owner. |
| `Scripts/LevelMarkers.cs` | `MarkerGizmo`: scene-view gizmos for spawn zones, patrol points, anchors, traps, braziers, prisoners. |
| `Scripts/TempleLayout.cs` | `TempleLayout` data table (ScriptableObject) holding every graybox dimension and the combat reach numbers. |
| `Scripts/TempleBlockoutBuilder.cs` | Builds the graybox from primitives at runtime (`buildOnStart`) or from the component context menu "Build Blockout". Editor-independent. |
| `Tests/Stubs/UnityEngineStubs.cs` | Minimal UnityEngine stand-ins for compiling and testing with mcs/mono. Not for Unity. |
| `Tests/LogicTests.cs` | Logic tests that run without Unity. |

Namespaces: level scripts are `ClankerStudios.DarkPaladin.Level`; the damage contract is `ClankerStudios.DarkPaladin.Core`.

## Damage contract

Weakness multipliers are applied exactly once, in Gamma's Hurtbox (`ClankerStudios.DarkPaladin.Combat`),
before it calls `IDamageable.TakeDamage`. The Hurtbox also resolves block, parry, dodge, poise and guard first.
`DamageInfo.amount` is the final post-weakness HP damage. `Health` only subtracts it and never applies multipliers.

## Health and i-frames

- `TakeDamage(DamageInfo)`: ignored if dead, if `amount <= 0`, or while invulnerable. `Damaged(float applied)` reports HP actually removed.
- `Heal(amount)`: clamps to max, does nothing while dead. Heal sources are stubbed until Jesse decides the paladin's powers.
- `Died` fires exactly once per life. `Revive(health)` or a checkpoint restore brings the actor back and fires `Revived`.
- Timed i-frames: `BeginInvulnerable(seconds)` (for parry windows). Extends, never shortens.
- Event-driven i-frames: `BeginInvulnerable()` / `EndInvulnerable()`. Holds are counted, so overlapping sources each need their own end. `EndInvulnerable()` does not cut a timed window. `ClearInvulnerability()` clears everything (used on respawn).
- Engy's controller raises `ThirdPersonController.DodgeIFramesBegan` / `DodgeIFramesEnded` (`Action`). A tiny adapter on the paladin wires them:
  ```csharp
  // Adapter sketch (not included; whoever wires the player prefab adds it):
  // controller.DodgeIFramesBegan += health.BeginInvulnerable;
  // controller.DodgeIFramesEnded += health.EndInvulnerable;
  ```
  `Health` does not reference the controller type.

## Checkpoints

Restore strategy: **in-place reset**, no scene reload. The graybox and encounters are rebuilt in place, so a scene
reload would need extra bootstrap logic; in-place keeps it simple and works with runtime-generated geometry.

Snapshot at checkpoint activation: player health, cleared encounter ids, door open states, prisoner decisions.

On player death (the manager subscribes to the player's `Health.Died`):
1. If the player is inside an `EncounterZone` with `ScriptedDefeat` (the dark priest), nothing respawns and
   `CheckpointManager.ScriptedDefeatTriggered` is raised for the ending sequence.
2. Otherwise, after `respawnDelay` (default 1.5 s), the player is moved to the checkpoint spawn (CharacterController
   disabled during the move if present), health is set to the saved value, and every registered
   `ICheckpointPersistent` restores from the snapshot. `CheckpointRestored` fires afterwards.

Objects that spawn or destroy things at runtime (enemy spawners, traps) should extend `CheckpointPersistentBase`
or implement `ICheckpointPersistent` so they reset too.

Checkpoints in the blockout: `CP_Command`, `CP_OuterGate_SectionStart`, `CP_Hall_SectionStart`,
`CP_Crypts_SectionStart`, `CP_BeforeMidBoss`, `CP_InnerSanctum_SectionStart_BeforePriest`.

The player is found by the manager's Player field, else a `PlayerMarker` component, else tag `Player`.

## Prisoner choices

**Resolved by Jesse:** prisoner choices have **no gameplay effect in the demo**. `PrisonerChoice` is a pure
interaction: a Free / Leave prompt and at most a simple placeholder reaction. No gameplay change of any kind. The choice is recorded quietly in `RunDecisions` and in the checkpoint snapshot for the full
game later. `OnFreed` / `OnLeft` UnityEvents are presentation hooks only.

Once chosen, a decision can't be changed, and it survives death and checkpoint reloads (the persistent
`RunDecisions` record wins over an older snapshot). Outcome events are not re-fired on restore.

Prisoners in the blockout: `Prisoner_Hall_01` (Hall of Worship), `Prisoner_Crypts_02` (Crypts prison room).
The prompt UI and input that call `ChooseFree()` / `ChooseLeave()` are not built yet.

## Dropping into Engy's Unity project

1. Copy `level-systems/Scripts/` (including `Core/`) into the Unity project, e.g. `Assets/_Project/Scripts/Level/`.
   Do not copy `Tests/`. If the project uses assembly definitions, the asmdef must see these files.
2. Create an empty GameObject with `TempleBlockoutBuilder`. Enter play mode, or right-click the component and choose "Build Blockout".
   It creates `CheckpointManager`, the graybox, and a placeholder capsule player (`PlaceholderPlayer_Paladin`, with `Health` and `PlayerMarker`).
3. When the real paladin exists: turn off "Create Placeholder Player", put `PlayerMarker` and `Health` on the paladin,
   and wire the dodge i-frame adapter above.
4. Optional: create a tuned layout asset (Assets > Create > Dark Paladin > Temple Layout) and assign it to the builder.

## Layout (default table, metres, ~1.8 m paladin)

Path runs along +Z and steps down 3 m on stairs between sections.

| Order | Section | Main spaces (W x L) | Target |
|---|---|---|---|
| 0 | Command | 10 x 10 start room, `StartSpot_Command_BlackScreen`, `CP_Command` | 2 min |
| 1 | Outer Gate & Courtyard | Outer gate 14 x 16; courtyard arena 24 x 32 with low cover, pillars, two archer ledges, exit chokepoint, west side room | 6 min |
| 2 | Hall of Worship | 24 x 36 colonnade, altar platform, two archer ledges, entrance chokepoint, `Prisoner_Hall_01`, east side room | 7 min |
| 3 | Crypts | trap corridor 6 x 32 (4 trap placeholders), brazier puzzle room 24 x 24 (4 brazier placeholders, east side room), prison room 18 x 16 (`Prisoner_Crypts_02`), `CP_BeforeMidBoss`, mid-boss arena 20 x 20 | 7 min |
| 4 | Reserved Lower Sanctum gap | 10 x 30 passage, `Anchor_LowerSanctum_Extension` and sealed west door | extension, later |
| 5 | Inner Sanctum | priest arena 24 x 32, dais, west side room, `Encounter_DarkPriest_ScriptedDefeatZone`, `Anchor_Ending_PriestFatalBlow` | 8 min |

Core total target: 2 + 6 + 7 + 7 + 8 = 30 min.

Combat reach (Gamma's starting numbers, stored in `TempleLayout`): sword 2.2 m (lunge 2.8 m), axe 2.6 m with 150° sweep,
bow effective 35 m / max 60 m, dodge ~3 m. Checks done by the tests:
- Melee arenas at least 12 x 12 m; courtyard and hall at least 18 m wide.
- Doorways (4 m) and chokepoint gaps (3.5 m) wider than a dodge.
- Archer ledge sightline across the arena: courtyard 22.0 m, hall 22.0 m (band 15–30 m, inside the 35 m effective range).
  Ledge to far corner: courtyard 27.2 m, hall 28.4 m.

Markers for the AI owner: `SpawnZone_*` (`EnemySpawnZone`) and `PatrolRoute_*` (`PatrolRoute`, children `WP_01`, `WP_02`...).
Cortana's `IPatrolRouteProvider` / `ISpawnZoneProvider` can be satisfied by a small adapter, or the AI can read these components directly.

## Build and test without Unity

```bash
cd /workspace/dark-paladin/level-systems
mcs -langversion:latest -target:library -out:/tmp/ls.dll Scripts/*.cs Scripts/Core/*.cs Tests/Stubs/*.cs
mcs -langversion:latest -out:/tmp/lstests.exe Tests/LogicTests.cs Scripts/*.cs Scripts/Core/*.cs Tests/Stubs/*.cs
mono /tmp/lstests.exe
```

## Open questions

- Prisoner outcomes: **resolved**. No gameplay effect in the demo; choices are only recorded for later.
- Weapon reach: starting numbers from Gamma are in the table; retune room sizes when final values arrive.
- Prompt UI/input for prisoner choices and checkpoint feedback is not built.
- Runtime save of `RunDecisions` to disk is not built (Export/Import text form exists).
- Enemy spawners and traps still need to implement `ICheckpointPersistent` to reset on respawn.
