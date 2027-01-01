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
| `Scripts/PlayerSpawnPoint.cs` | `PlayerSpawnPoint` initial spawn marker; static `PlayerSpawnPoint.Find()` detects a temple layout and helpers find an existing player. |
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

Checkpoints in the blockout: `CP_Command`, `CP_OuterGate_SectionStart`, `CP_Hall_SectionStart`,
`CP_Crypts_SectionStart`, `CP_BeforeMidBoss`, `CP_InnerSanctum_SectionStart_BeforePriest`.

The player is found by the manager's Player field, else a `PlayerMarker` component, else tag `Player`, else a MonoBehaviour named `ThirdPersonController`.

### Implementing ICheckpointPersistent (enemy encounters, spawners, traps)

```csharp
namespace ClankerStudios.DarkPaladin.Level
{
    public interface ICheckpointPersistent
    {
        string CheckpointId { get; }
        void CaptureCheckpointState(CheckpointSnapshot snapshot);
        void RestoreCheckpointState(CheckpointSnapshot snapshot);
    }
}
```

**Who implements it.** Use a MonoBehaviour on a persistent scene object, such as Cortana's encounter controller.
Don't implement it on an individual enemy that gets destroyed when it dies: the destroyed object can't respawn its encounter.

**Registering.**
- Automatic: extend `CheckpointPersistentBase`. It calls `Register` in `OnEnable` and `Unregister` in `OnDisable`.
  If you override `OnEnable` or `OnDisable`, call the base method.
- Direct implementation: call `CheckpointManager.Instance.Register(this)` and `CheckpointManager.Instance.Unregister(this)`.
  Duplicate registration is ignored. `CheckpointManager.HasInstance` tells you whether a manager is already set.
- In its `Start()`, `CheckpointManager` also scans active scene objects and registers every
  MonoBehaviour on an active object implementing `ICheckpointPersistent`. This covers objects that enabled before the manager existed.
- For a component created later at runtime, register it yourself with the current manager, or use the base class.
  If a component unregisters itself on disable, it is not captured or restored while disabled, so keep encounter
  controllers active for the whole level.

**Capture.** `CaptureCheckpointState(CheckpointSnapshot snapshot)` runs synchronously inside
`CheckpointManager.ActivateCheckpoint(Checkpoint)`, when the player enters a checkpoint (or code calls
`Checkpoint.TryActivate()`). The manager also captures an initial snapshot in `Start()` if none exists, and in
`RestoreLastCheckpoint()` if none exists. `CaptureSnapshot(string)` creates a new snapshot and writes player health first,
then calls registered objects in reverse registration order, then copies prisoner decisions. Only write state here; don't change the world.

Snapshot fields you can use (`CheckpointSnapshot`):
- `HashSet<string> ClearedEncounters`: add the encounter id when cleared, remove it when not.
- `Dictionary<string, bool> DoorOpen`, `Dictionary<string, PrisonerDecision> PrisonerDecisions`.
- `Dictionary<string, bool> CustomFlags`: general bool flags. Prefix keys with your own unique id to avoid collisions.
- `float PlayerHealth`, `float PlayerMaxHealth`, `string CheckpointId`.
- Helpers: `IsEncounterCleared(id)`, `GetDoorOpen(id, fallback)`, `GetFlag(key, fallback)`, `Clone()`.

The manager doesn't look up objects by `CheckpointId`; every registered object reads and writes the same snapshot.
If two components describe the same encounter (for example `EncounterZone` and an AI encounter component), use the
same encounter id and keep their cleared states consistent.

**Restore, relative to player respawn.** When the player's `Health.Died` fires:
1. If the player is inside the priest's `ScriptedDefeat` encounter, nothing is restored and `ScriptedDefeatTriggered` fires instead.
2. Otherwise the manager waits `respawnDelay` seconds (default 1.5). `RespawnNow()` skips the wait.
3. In one synchronous call to `RestoreLastCheckpoint()`:
   1. The player is teleported to the last checkpoint's spawn point. With no active checkpoint, the player goes to `PlayerSpawnPoint`, then the manager's fallback spawn, then the player's initial position.
   2. Player health is restored from the snapshot. A dead player is revived and `Health.Revived` fires; all i-frames are cleared.
   3. `RestoreCheckpointState(snapshot)` is called on every registered object, in registration order.
   4. `CheckpointManager.CheckpointRestored` fires once all objects have restored.

So an enemy encounter resets itself after the player has respawned and regained health, in the same frame, before
the next game frame. Don't order-depend on another object having restored already; use the snapshot itself, or do
follow-up work in `CheckpointRestored`. The same stored snapshot instance is passed to every call, so read it and
don't modify it during restore. Make restore safe to repeat across multiple deaths.

Example encounter component:

```csharp
using ClankerStudios.DarkPaladin.Level;

public class ExampleEncounter : CheckpointPersistentBase
{
    public string encounterId = "Encounter_Courtyard";
    bool cleared;

    public override string CheckpointId { get { return encounterId; } }

    public override void CaptureCheckpointState(CheckpointSnapshot snapshot)
    {
        snapshot.CustomFlags[encounterId + ".cleared"] = cleared;
    }

    public override void RestoreCheckpointState(CheckpointSnapshot snapshot)
    {
        cleared = snapshot.GetFlag(encounterId + ".cleared", false);
        // Remove leftover enemies. If cleared is false, respawn this encounter's enemies
        // or arm them to spawn again when the player enters.
    }
}
```

## Player spawning

`TempleBlockoutBuilder` creates exactly one `PlayerSpawnPoint` on `StartSpot_Command_BlackScreen` in the Command section.
The marker is at floor level. `PlayerSpawnPoint.Find()` returns it, or null when no temple layout exists, so Engy's
bootstrap can use it to detect a temple.

The builder spawns its placeholder capsule only when no player exists. It detects an existing player as a GameObject
tagged `Player`, a `PlayerMarker`, a MonoBehaviour whose type name is `ThirdPersonController` (matched by name, with no
compile dependency), or a player already assigned to the `CheckpointManager`. With an existing player it creates no capsule.

When no checkpoint is active, `CheckpointManager.Start()` places the player at `PlayerSpawnPoint`. If the builder runs
after the manager's `Start()`, the builder calls `CheckpointManager.PlacePlayerAtInitialSpawn()`. That method does nothing
once a checkpoint is active. A death before any checkpoint also respawns at `PlayerSpawnPoint`.

Bootstrap order: Engy's `ArenaBootstrap.AutoBuild` runs at `AfterSceneLoad`, before `Start()`. If the blockout is built
only at runtime in `Start()`, `PlayerSpawnPoint.Find()` is still null at that moment. Build the blockout in the editor
with "Build Blockout" and save the scene, or have the bootstrap look for a `TempleBlockoutBuilder` as well.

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
   It creates `CheckpointManager`, the graybox and `PlayerSpawnPoint`. Only if no player exists does it also create a placeholder capsule player (`PlaceholderPlayer_Paladin`, with `Health` and `PlayerMarker`) at that spawn point.
3. When the real paladin exists: put `Health` on the paladin and give it `PlayerMarker`, the `Player` tag, or `ThirdPersonController`. The builder then uses that player.
   Wire the dodge i-frame adapter above.
4. Optional: create a tuned layout asset (Assets > Create > Dark Paladin > Temple Layout) and assign it to the builder.

## Walkable layer for NavMesh baking

Every walkable surface built by TempleBlockoutBuilder is put on the Walkable layer: room floors, corridor and reserved-passage floors, side-room floors, descent stairs, archer ledge platforms and their steps, the Hall altar platform and the Inner Sanctum dais.
Walls, chokepoints, cover, pillars, doors, traps, props and markers stay on the Default layer.
The name is exposed as TempleLayout.WalkableLayerName = "Walkable".

**Engy must add a layer named "Walkable" in Project Settings > Tags and Layers.** The builder looks it up with LayerMask.NameToLayer.
If the layer is missing (returns -1), it logs one warning per build and uses Default. Set the NavMeshSurface layer mask to include Walkable.
A bake that collects only this layer won't cut holes under walls and cover; if those obstacles should block navigation, also include their layers or add NavMesh modifiers.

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
