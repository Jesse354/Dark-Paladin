using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Level
{
    /// <summary>
    /// Singleton that records the last activated checkpoint and its snapshot, and restores
    /// that state when the player dies.
    ///
    /// Restore strategy: IN-PLACE RESET (no scene reload). The player is moved to the
    /// checkpoint's spawn transform, health is set from the snapshot, and every registered
    /// ICheckpointPersistent is told to restore. Prisoner decisions are the exception: they
    /// come from the persistent RunDecisions record and are never rolled back.
    ///
    /// If the player dies while inside an encounter flagged ScriptedDefeat (the dark priest
    /// fight), no respawn happens; ScriptedDefeatTriggered is raised instead so the ending
    /// sequence can play.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Dark Paladin/Level/Checkpoint Manager")]
    public class CheckpointManager : MonoBehaviour
    {
        static CheckpointManager instance;

        [Header("Player")]
        [SerializeField, Tooltip("The paladin root. If empty, found by Player Marker or by tag Player.")]
        Transform player;
        [SerializeField] string playerTag = "Player";

        [Header("Respawn")]
        [SerializeField, Tooltip("Seconds to wait after death before restoring the checkpoint (death animation / fade). 0 = next frame.")]
        float respawnDelay = 1.5f;
        [SerializeField, Tooltip("If the player has not reached any checkpoint, respawn here. If empty, the player's position at Start is used.")]
        Transform fallbackSpawn;

        Health playerHealth;
        CharacterController playerController;
        readonly List<ICheckpointPersistent> registered = new List<ICheckpointPersistent>();
        readonly List<EncounterZone> activeScriptedZones = new List<EncounterZone>();
        readonly RunDecisions decisions = new RunDecisions();

        Checkpoint lastCheckpoint;
        CheckpointSnapshot snapshot;
        Vector3 initialPosition;
        Quaternion initialRotation = Quaternion.identity;
        bool respawnPending;
        float respawnAt;
        bool scriptedDefeatFired;

        /// <summary>Fired after a checkpoint is activated and its snapshot recorded.</summary>
        public event Action<Checkpoint> CheckpointActivated;
        /// <summary>Fired after the checkpoint state has been restored following a death.</summary>
        public event Action<CheckpointSnapshot> CheckpointRestored;
        /// <summary>Fired instead of respawning when the player dies in a ScriptedDefeat encounter. Argument: that encounter.</summary>
        public event Action<EncounterZone> ScriptedDefeatTriggered;

        public static CheckpointManager Instance
        {
            get
            {
                // Unity's overloaded == treats a destroyed object as null, so a stale singleton is dropped.
                if (instance == null) instance = FindFirstObjectByType<CheckpointManager>();
                return instance;
            }
        }

        public static bool HasInstance { get { return instance != null; } }

        public Checkpoint LastCheckpoint { get { return lastCheckpoint; } }
        public string LastCheckpointId { get { return snapshot != null ? snapshot.CheckpointId : null; } }
        public CheckpointSnapshot CurrentSnapshot { get { return snapshot; } }
        public RunDecisions Decisions { get { return decisions; } }
        public bool RespawnPending { get { return respawnPending; } }
        public bool ScriptedDefeatFired { get { return scriptedDefeatFired; } }
        public Health PlayerHealth { get { return playerHealth; } }
        public Transform Player { get { return player; } }

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Debug.LogWarning("Duplicate CheckpointManager on " + name + " ignored.");
                enabled = false;
                return;
            }
            instance = this;
        }

        void OnDestroy()
        {
            UnhookPlayer();
            if (instance == this) instance = null;
        }

        void Start()
        {
            ResolvePlayer();
            if (player != null)
            {
                initialPosition = player.position;
                initialRotation = player.rotation;
            }
            PlacePlayerAtInitialSpawn();
            // Pick up objects that enabled before this manager existed, including direct ICheckpointPersistent implementers.
            foreach (MonoBehaviour p in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                ICheckpointPersistent persistent = p as ICheckpointPersistent;
                if (persistent != null) Register(persistent);
            }
            if (snapshot == null) snapshot = CaptureSnapshot(null);
        }

        void Update()
        {
            if (respawnPending && Time.time >= respawnAt) RestoreLastCheckpoint();
        }

        // ---------- player ----------

        public void SetPlayer(Transform playerRoot)
        {
            UnhookPlayer();
            player = playerRoot;
            ResolvePlayer();
            if (player != null)
            {
                initialPosition = player.position;
                initialRotation = player.rotation;
            }
        }

        void ResolvePlayer()
        {
            if (player == null)
            {
                PlayerMarker marker = FindFirstObjectByType<PlayerMarker>();
                if (marker != null) player = marker.transform;
            }
            if (player == null && !string.IsNullOrEmpty(playerTag))
            {
                try
                {
                    GameObject tagged = GameObject.FindGameObjectWithTag(playerTag);
                    if (tagged != null) player = tagged.transform;
                }
                catch (Exception) { /* tag not defined in this project */ }
            }
            if (player == null) player = PlayerSpawnPoint.FindController();
            if (player == null) return;
            Health h = player.GetComponentInParent<Health>();
            if (h == null) h = player.GetComponent<Health>();
            if (h != playerHealth)
            {
                UnhookPlayer();
                playerHealth = h;
                if (playerHealth != null) playerHealth.Died += OnPlayerDied;
            }
            playerController = player.GetComponent<CharacterController>();
        }

        void UnhookPlayer()
        {
            if (playerHealth != null) playerHealth.Died -= OnPlayerDied;
            playerHealth = null;
        }

        /// <summary>True if the collider belongs to the player (the player root or one of its children).</summary>
        public bool IsPlayer(Collider other)
        {
            if (other == null) return false;
            if (player == null) ResolvePlayer();
            if (player != null)
            {
                Transform t = other.transform;
                while (t != null)
                {
                    if (t == player) return true;
                    t = t.parent;
                }
                return false;
            }
            PlayerMarker m = other.GetComponentInParent<PlayerMarker>();
            if (m != null) return true;
            if (!string.IsNullOrEmpty(playerTag))
            {
                try { return other.CompareTag(playerTag); } catch (Exception) { return false; }
            }
            return false;
        }

        // ---------- registration ----------

        public void Register(ICheckpointPersistent obj)
        {
            if (obj != null && !registered.Contains(obj)) registered.Add(obj);
        }

        public void Unregister(ICheckpointPersistent obj)
        {
            if (obj != null) registered.Remove(obj);
        }

        public int RegisteredCount { get { return registered.Count; } }

        // ---------- checkpoints ----------

        /// <summary>Activate a checkpoint and record a fresh snapshot of the current state.</summary>
        public void ActivateCheckpoint(Checkpoint cp)
        {
            if (cp == null) return;
            if (playerHealth == null) ResolvePlayer();
            lastCheckpoint = cp;
            snapshot = CaptureSnapshot(cp.Id);
            Action<Checkpoint> e = CheckpointActivated;
            if (e != null) e(cp);
        }

        public CheckpointSnapshot CaptureSnapshot(string checkpointId)
        {
            CheckpointSnapshot s = new CheckpointSnapshot();
            s.CheckpointId = checkpointId ?? "";
            if (playerHealth == null) ResolvePlayer();
            if (playerHealth != null)
            {
                s.PlayerHealth = playerHealth.Current;
                s.PlayerMaxHealth = playerHealth.MaxHealth;
            }
            for (int i = registered.Count - 1; i >= 0; i--)
            {
                ICheckpointPersistent p = registered[i];
                MonoBehaviour mb = p as MonoBehaviour;
                if (mb == null && p is MonoBehaviour == false) { registered.RemoveAt(i); continue; }
                if (mb == null) { registered.RemoveAt(i); continue; }
                p.CaptureCheckpointState(s);
            }
            foreach (KeyValuePair<string, PrisonerDecision> kv in decisions.Prisoners)
                s.PrisonerDecisions[kv.Key] = kv.Value;
            return s;
        }

        // ---------- death ----------

        void OnPlayerDied()
        {
            EncounterZone scripted = CurrentScriptedDefeatZone();
            if (scripted != null)
            {
                if (scriptedDefeatFired) return;
                scriptedDefeatFired = true;
                respawnPending = false;
                Action<EncounterZone> e = ScriptedDefeatTriggered;
                if (e != null) e(scripted);
                return;
            }
            respawnPending = true;
            respawnAt = Time.time + Mathf.Max(0f, respawnDelay);
        }

        /// <summary>Force the respawn immediately (skips the delay). Used by tests and by a "continue" prompt.</summary>
        public void RespawnNow()
        {
            if (CurrentScriptedDefeatZone() != null) return;
            RestoreLastCheckpoint();
        }

        EncounterZone CurrentScriptedDefeatZone()
        {
            for (int i = activeScriptedZones.Count - 1; i >= 0; i--)
                if (activeScriptedZones[i] == null) activeScriptedZones.RemoveAt(i);
            return activeScriptedZones.Count > 0 ? activeScriptedZones[activeScriptedZones.Count - 1] : null;
        }

        public void NotifyScriptedZoneEntered(EncounterZone zone)
        {
            if (zone != null && !activeScriptedZones.Contains(zone)) activeScriptedZones.Add(zone);
        }

        public void NotifyScriptedZoneExited(EncounterZone zone)
        {
            activeScriptedZones.Remove(zone);
        }

        /// <summary>Restore the last checkpoint in place. Also used when the delay elapses.</summary>
        public void RestoreLastCheckpoint()
        {
            respawnPending = false;
            if (player == null || playerHealth == null) ResolvePlayer();
            if (snapshot == null) snapshot = CaptureSnapshot(null);

            // Move player.
            Vector3 pos = initialPosition;
            Quaternion rot = initialRotation;
            if (lastCheckpoint != null)
            {
                Transform spawn = lastCheckpoint.SpawnPoint;
                pos = spawn.position;
                rot = spawn.rotation;
            }
            else if (PlayerSpawnPoint.Find() != null)
            {
                Transform spawn = PlayerSpawnPoint.Find().transform;
                pos = spawn.position;
                rot = spawn.rotation;
            }
            else if (fallbackSpawn != null)
            {
                pos = fallbackSpawn.position;
                rot = fallbackSpawn.rotation;
            }
            if (player != null)
            {
                bool useOffset = lastCheckpoint != null || PlayerSpawnPoint.Find() != null;
                MovePlayer(useOffset ? pos + Vector3.up * PlayerPivot() : pos, rot);
            }

            // Health: revive with saved health (never zero, so a bad snapshot can't soft-lock).
            if (playerHealth != null)
            {
                float hp = snapshot.PlayerHealth > 0f ? snapshot.PlayerHealth : playerHealth.MaxHealth;
                if (playerHealth.IsDead) playerHealth.Revive(hp);
                else playerHealth.SetCurrent(hp);
                playerHealth.ClearInvulnerability();
            }

            // World state.
            List<ICheckpointPersistent> copy = new List<ICheckpointPersistent>(registered);
            foreach (ICheckpointPersistent p in copy)
            {
                MonoBehaviour mb = p as MonoBehaviour;
                if (mb == null) continue;
                p.RestoreCheckpointState(snapshot);
            }

            Action<CheckpointSnapshot> restored = CheckpointRestored;
            if (restored != null) restored(snapshot);
        }

        /// <summary>
        /// Place the player at the temple's PlayerSpawnPoint if one exists and no checkpoint is active.
        /// Called on Start and by TempleBlockoutBuilder, because the builder may run after this manager's Start.
        /// Returns true if the player was placed.
        /// </summary>
        public bool PlacePlayerAtInitialSpawn()
        {
            if (lastCheckpoint != null) return false;
            PlayerSpawnPoint spawn = PlayerSpawnPoint.Find();
            if (spawn == null) return false;
            if (player == null || PlayerSpawnPoint.IsRetiring(player)) ResolvePlayer();
            if (player == null) return false;
            initialPosition = spawn.transform.position;
            initialRotation = spawn.transform.rotation;
            MovePlayer(initialPosition + Vector3.up * PlayerPivot(), initialRotation);
            return true;
        }

        float PlayerPivot()
        {
            if (player == null) return 0f;
            PlayerMarker m = player.GetComponent<PlayerMarker>();
            return m != null ? m.PivotHeight : 0f;
        }

        void MovePlayer(Vector3 pos, Quaternion rot)
        {
            bool hadController = playerController != null && playerController.enabled;
            if (hadController) playerController.enabled = false;
            player.SetPositionAndRotation(pos, rot);
            if (hadController) playerController.enabled = true;
        }

        /// <summary>Start a brand-new run: forget checkpoints and prisoner decisions.</summary>
        public void ResetForNewRun()
        {
            lastCheckpoint = null;
            snapshot = null;
            respawnPending = false;
            scriptedDefeatFired = false;
            decisions.ClearForNewRun();
            activeScriptedZones.Clear();
        }
    }

    /// <summary>Optional marker for the paladin root, so the manager can find the player without relying on tags.</summary>
    [AddComponentMenu("Dark Paladin/Level/Player Marker")]
    public class PlayerMarker : MonoBehaviour
    {
        /// <summary>Height of this root above the floor. Zero for a normal feet-level player; set for the placeholder capsule.</summary>
        [SerializeField] float pivotHeight;
        public float PivotHeight { get { return pivotHeight; } set { pivotHeight = value; } }
    }

    /// <summary>
    /// Base class for checkpoint-saved objects. Registers with the CheckpointManager on enable.
    /// </summary>
    public abstract class CheckpointPersistentBase : MonoBehaviour, ICheckpointPersistent
    {
        public abstract string CheckpointId { get; }
        public abstract void CaptureCheckpointState(CheckpointSnapshot snapshot);
        public abstract void RestoreCheckpointState(CheckpointSnapshot snapshot);

        protected virtual void OnEnable()
        {
            if (CheckpointManager.HasInstance) CheckpointManager.Instance.Register(this);
        }

        protected virtual void OnDisable()
        {
            if (CheckpointManager.HasInstance) CheckpointManager.Instance.Unregister(this);
        }
    }
}
