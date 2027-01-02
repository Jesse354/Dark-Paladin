using System;
using UnityEngine;
using ClankerStudios.DarkPaladin.Level;

namespace ClankerStudios.DarkPaladin.AI
{
    /// <summary>
    /// Enemy side of an encounter. Spawns enemies from Michael's EnemySpawnZone (which links a PatrolRoute),
    /// reports the linked EncounterZone cleared when the last enemy dies, and takes part in checkpoint
    /// restore through Michael's existing ICheckpointPersistent (via CheckpointPersistentBase):
    ///
    ///  - snapshot says the encounter was cleared  -> enemies stay dead/inactive;
    ///  - otherwise                                 -> every enemy is fully reset: position/rotation, AI state,
    ///                                                 attack token released, telegraphs cleared, Health revived.
    ///  - priest encounter (EncounterZone.ScriptedDefeat) -> never reset by this component.
    ///
    /// Enemies are pooled in place (spawned once, then reactivated), so resets allocate nothing.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Dark Paladin/AI/Enemy Encounter Spawner")]
    public class EnemyEncounterSpawner : CheckpointPersistentBase
    {
        [Serializable]
        public class SpawnEntry
        {
            public GameObject enemyPrefab;
            [Min(1)] public int count = 1;
            [Tooltip("Optional location and rotation for this entry, such as an archer ledge. Empty = spread within the spawn zone.")]
            public Transform spawnAnchor;
            [Tooltip("Keep this entry at its anchor (test arena ledge).")]
            public bool holdPosition;
        }

        [Tooltip("Hand-authored checkpoint id in the form {section}.{encounter}, e.g. courtyard.enc01. Never generated at runtime. Give each spawner its own id.")]
        [SerializeField] string checkpointId = "";
        [SerializeField] EnemySpawnZone spawnZone;
        [Tooltip("The EncounterZone Michael's blockout builder places in this arena. Cleared state is stored in ClearedEncounters. If empty, a zone is looked up once at initialization.")]
        [SerializeField] EncounterZone encounter;
        [Tooltip("If no EncounterZone is assigned, look for one on the parent hierarchy, then the zone containing the spawn point, then a single zone in the same section.")]
        [SerializeField] bool autoFindEncounter = true;
        [SerializeField] SpawnEntry[] entries = new SpawnEntry[0];
        [Tooltip("Gamma's shared enemy arrow pool (a stationary scene object). Assigned to every spawned enemy; cleared on checkpoint restore.")]
        [SerializeField] ClankerStudios.DarkPaladin.Combat.EnemyArrowPool arrowPool;
        [Tooltip("Enemies already placed in the scene that belong to this encounter (used in addition to prefabs).")]
        [SerializeField] GameObject[] preplacedEnemies = new GameObject[0];
        [Tooltip("Spawn only when the encounter starts (player enters). Off = spawn on Start.")]
        [SerializeField] bool spawnOnEncounterStart = true;
        [Header("Test arena (optional)")]
        [SerializeField] Transform testArena;
        [SerializeField] bool testArenaNavigation = true;
        [SerializeField] AttackTokenService tokenService;

        public int SpawnedCount { get { return spawned.Length; } }
        public EnemyBrain GetBrain(int index)
        {
            return index >= 0 && index < spawned.Length ? spawned[index].brain : null;
        }

        struct Spawned
        {
            public GameObject go;
            public EnemyBrain brain;
            public EnemyCombatState combat;
            public Vector3 position;
            public Quaternion rotation;
            public bool alive;
        }

        Spawned[] spawned = new Spawned[0];
        int aliveCount;
        bool spawnedOnce;
        bool cleared;

        public event Action<EnemyEncounterSpawner> Cleared;
        public event Action<EnemyEncounterSpawner> Restored;

        public void SetTestArenaNavigation(bool navigation) { testArenaNavigation = navigation; }
        public int AliveCount { get { return aliveCount; } }
        public bool IsCleared { get { return cleared; } }
        public override string CheckpointId { get { return checkpointId; } }
        public EncounterZone Encounter { get { return encounter; } }

        void Awake()
        {
            ResolveEncounter();
        }

        void Start()
        {
            Validate();
            if (!spawnOnEncounterStart || encounter == null) SpawnAll();
            else if (encounter.IsCleared) { cleared = true; }
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            Validate();
        }
#endif

        void Validate()
        {
            string error = EncounterCheckpointId.GetError(checkpointId);
            if (error != null) Debug.LogWarning("[EnemyEncounterSpawner] " + name + ": " + error + " (value: '" + checkpointId + "').", this);
            if (encounter != null)
            {
                // Michael's existing blockout uses ids such as Encounter_Courtyard; report the mismatch without changing his data.
                string zoneError = EncounterCheckpointId.GetError(encounter.Id);
                if (zoneError != null) Debug.LogWarning("[EnemyEncounterSpawner] " + name + ": linked EncounterZone id '" + encounter.Id + "': " + zoneError + ".", this);
            }
        }

        /// <summary>Assign the arena's EncounterZone. Used by level setup; pass null only for a spawner with no zone.</summary>
        public void SetEncounter(EncounterZone zone)
        {
            if (encounter != null && isActiveAndEnabled) encounter.Started -= OnEncounterStarted;
            encounter = zone;
            encounterResolved = true;
            if (encounter != null && isActiveAndEnabled) encounter.Started += OnEncounterStarted;
        }

        bool encounterResolved;

        // One-time initialization lookup. Never runs per frame.
        void ResolveEncounter()
        {
            if (encounter != null || encounterResolved) return;
            encounterResolved = true;
            if (!autoFindEncounter) return;

            EncounterZone found = GetComponentInParent<EncounterZone>();
            if (found == null && spawnZone != null) found = spawnZone.GetComponentInParent<EncounterZone>();
            if (found == null && spawnZone != null)
            {
                Transform section = spawnZone.transform.parent;
                if (section != null)
                {
                    var zones = section.GetComponentsInChildren<EncounterZone>(true);
                    Vector3 p = spawnZone.Center;
                    for (int i = 0; i < zones.Length; i++)
                    {
                        BoxCollider box = zones[i].GetComponent<BoxCollider>();
                        if (box == null) continue;
                        Vector3 local = p - zones[i].transform.position - box.center;
                        Vector3 half = box.size * 0.5f;
                        if (Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z)
                        {
                            found = zones[i];
                            break;
                        }
                    }
                }
            }
            encounter = found;
        }

        protected override void OnEnable()
        {
            ResolveEncounter();
            base.OnEnable();
            if (!Active.Contains(this)) Active.Add(this);
            if (encounter != null) encounter.Started += OnEncounterStarted;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Active.Remove(this);
            if (encounter != null) encounter.Started -= OnEncounterStarted;
        }

        void OnEncounterStarted(EncounterZone z)
        {
            if (!spawnedOnce) SpawnAll();
        }

        /// <summary>Spawn (once) all entries inside the spawn zone plus preplaced enemies.</summary>
        public void SpawnAll()
        {
            if (spawnedOnce) return;
            spawnedOnce = true;

            int total = preplacedEnemies != null ? preplacedEnemies.Length : 0;
            if (entries != null)
                for (int i = 0; i < entries.Length; i++)
                    if (entries[i] != null && entries[i].enemyPrefab != null) total += Mathf.Max(1, entries[i].count);

            spawned = new Spawned[total];
            int idx = 0;

            if (preplacedEnemies != null)
                for (int i = 0; i < preplacedEnemies.Length; i++)
                    if (preplacedEnemies[i] != null) Register(idx++, preplacedEnemies[i]);

            if (entries != null)
            {
                for (int i = 0; i < entries.Length; i++)
                {
                    var e = entries[i];
                    if (e == null || e.enemyPrefab == null) continue;
                    int n = Mathf.Max(1, e.count);
                    for (int k = 0; k < n; k++)
                    {
                        Vector3 pos = e.spawnAnchor != null ? e.spawnAnchor.position : SpawnPoint(idx, total);
                        Quaternion rot = e.spawnAnchor != null ? e.spawnAnchor.rotation :
                            (spawnZone != null ? spawnZone.transform.rotation : transform.rotation);
                        GameObject go = Instantiate(e.enemyPrefab, pos, rot);
                        go.transform.SetParent(transform, true);
                        Register(idx++, go);
                        EnemyBrain brain = spawned[idx].brain;
                        if (brain != null)
                        {
                            if (tokenService != null) brain.SetTokenService(tokenService);
                            if (testArena != null) brain.ConfigureForTestArena(testArena, testArenaNavigation, e.holdPosition);
                        }
                        idx++;
                    }
                }
            }
            aliveCount = 0;
            for (int i = 0; i < spawned.Length; i++) if (spawned[i].go != null) { spawned[i].alive = true; aliveCount++; }
            spawned = Trim(spawned);
        }

        static Spawned[] Trim(Spawned[] a) { return a; }

        void Register(int idx, GameObject go)
        {
            var s = new Spawned();
            s.go = go;
            s.brain = go.GetComponentInChildren<EnemyBrain>();
            s.combat = go.GetComponentInChildren<EnemyCombatState>();
            s.position = go.transform.position;
            s.rotation = go.transform.rotation;
            if (s.brain != null)
            {
                if (spawnZone != null) s.brain.SetSpawnZone(spawnZone);
            }
            if (arrowPool != null)
            {
                var delivery = go.GetComponentInChildren<EnemyStrikeDelivery>();
                if (delivery != null) delivery.SetArrowPool(arrowPool);
                EnemyStrikeDelivery.SetSharedArrowPool(arrowPool);
            }
            if (s.combat != null) s.combat.Died += OnEnemyDied;
            spawned[idx] = s;
        }

        Vector3 SpawnPoint(int index, int total)
        {
            if (spawnZone == null) return transform.position;
            // Spread spawns across the zone footprint in a small grid.
            Vector3 size = spawnZone.Size;
            int cols = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(total)));
            int r = index / cols, c = index % cols;
            float fx = cols > 1 ? (c / (float)(cols - 1) - 0.5f) : 0f;
            int rows = Mathf.Max(1, Mathf.CeilToInt(total / (float)cols));
            float fz = rows > 1 ? (r / (float)(rows - 1) - 0.5f) : 0f;
            Vector3 local = new Vector3(fx * size.x * 0.8f, 0f, fz * size.z * 0.8f);
            return spawnZone.transform.TransformPoint(local);
        }

        void OnEnemyDied(EnemyCombatState c)
        {
            for (int i = 0; i < spawned.Length; i++)
            {
                if (spawned[i].combat == c && spawned[i].alive)
                {
                    spawned[i].alive = false;
                    aliveCount--;
                    break;
                }
            }
            if (aliveCount <= 0 && spawnedOnce && !cleared)
            {
                cleared = true;
                if (encounter != null && AllSpawnersInEncounterCleared()) encounter.MarkCleared();
                var e = Cleared; if (e != null) e(this);
            }
        }

        // Several spawn zones can share one arena (e.g. courtyard swordsmen and archers).
        static readonly System.Collections.Generic.List<EnemyEncounterSpawner> Active = new System.Collections.Generic.List<EnemyEncounterSpawner>();

        bool AllSpawnersInEncounterCleared()
        {
            for (int i = 0; i < Active.Count; i++)
            {
                var other = Active[i];
                if (other != null && other != this && other.encounter == encounter && !other.cleared) return false;
            }
            return true;
        }

        // ---------------- Checkpoint ----------------

        public override void CaptureCheckpointState(CheckpointSnapshot snapshot)
        {
            ResolveEncounter();
            if (encounter != null)
            {
                // EncounterZone owns ClearedEncounters and writes it itself.
                // Make sure a stale fallback flag can't shadow it.
                snapshot.CustomFlags.Remove(checkpointId + ".cleared");
                return;
            }
            // Fallback only for spawners with no EncounterZone.
            snapshot.CustomFlags[checkpointId + ".cleared"] = cleared;
        }

        public override void RestoreCheckpointState(CheckpointSnapshot snapshot)
        {
            RestoreState(snapshot);
            if (encounter != null && encounter.ScriptedDefeat) return;
            var restored = Restored;
            if (restored != null) restored(this);
        }

        void RestoreState(CheckpointSnapshot snapshot)
        {
            ResolveEncounter();
            // The priest fight ends the demo: never reset it.
            if (encounter != null && encounter.ScriptedDefeat) return;

            // Whole reset is synchronous within RestoreCheckpointState.
            if (arrowPool != null) arrowPool.Clear();
            bool wasCleared = encounter != null ? snapshot.IsEncounterCleared(encounter.Id) : snapshot.GetFlag(checkpointId + ".cleared", false);
            cleared = wasCleared;

            if (!spawnedOnce)
            {
                if (!wasCleared && (!spawnOnEncounterStart || encounter == null)) SpawnAll();
                return;
            }

            for (int i = 0; i < spawned.Length; i++)
            {
                var s = spawned[i];
                if (s.go == null) continue;
                if (wasCleared)
                {
                    if (s.brain != null) s.brain.SetInactiveForClearedEncounter();
                    s.go.SetActive(false);
                    spawned[i].alive = false;
                    continue;
                }
                s.go.SetActive(true);
                if (s.combat != null) s.combat.ResetForCheckpoint();
                if (s.brain != null)
                {
                    if (spawnZone != null) s.brain.SetSpawnZone(spawnZone);
                    s.brain.ResetForCheckpoint(s.position, s.rotation);
                }
                else s.go.transform.SetPositionAndRotation(s.position, s.rotation);
                spawned[i].alive = true;
            }
            aliveCount = 0;
            if (!wasCleared) for (int i = 0; i < spawned.Length; i++) if (spawned[i].go != null) aliveCount++;
        }
    }
}
