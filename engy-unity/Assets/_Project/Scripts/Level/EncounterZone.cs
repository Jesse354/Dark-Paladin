using System;
using UnityEngine;
using UnityEngine.Events;

namespace ClankerStudios.DarkPaladin.Level
{
    /// <summary>
    /// An encounter (arena fight, trap gauntlet). Tracks whether it has been cleared
    /// and saves that in the checkpoint snapshot. The AI owner (Cortana) calls MarkCleared()
    /// when the last enemy of the encounter dies.
    ///
    /// ScriptedDefeat: set on the dark priest fight. While the player is inside, dying does
    /// not respawn at a checkpoint; CheckpointManager raises ScriptedDefeatTriggered instead.
    /// </summary>
    [AddComponentMenu("Dark Paladin/Level/Encounter Zone")]
    public class EncounterZone : CheckpointPersistentBase
    {
        [SerializeField] string id = "encounter";
        [SerializeField] bool cleared;
        [SerializeField, Tooltip("Priest fight: player death here triggers the scripted ending instead of a checkpoint respawn.")]
        bool scriptedDefeat;
        [SerializeField, Tooltip("Lock the arena doors listed below while the fight is running.")]
        TempleDoor[] lockDoorsWhileActive = new TempleDoor[0];

        bool playerInside;
        bool active;

        public UnityEvent OnStarted = new UnityEvent();
        public UnityEvent OnCleared = new UnityEvent();

        public event Action<EncounterZone> Started;
        public event Action<EncounterZone> Cleared;
        public event Action<EncounterZone> PlayerEntered;

        public override string CheckpointId { get { return id; } }
        public string Id { get { return id; } set { id = value; } }
        public bool IsCleared { get { return cleared; } }
        public bool ScriptedDefeat { get { return scriptedDefeat; } set { scriptedDefeat = value; } }
        public bool PlayerInside { get { return playerInside; } }
        public bool IsActive { get { return active; } }

        public void SetLockDoors(TempleDoor[] doors) { lockDoorsWhileActive = doors ?? new TempleDoor[0]; }

        void OnTriggerEnter(Collider other)
        {
            CheckpointManager mgr = CheckpointManager.Instance;
            if (mgr == null || !mgr.IsPlayer(other)) return;
            NotifyPlayerEntered();
        }

        void OnTriggerExit(Collider other)
        {
            CheckpointManager mgr = CheckpointManager.Instance;
            if (mgr == null || !mgr.IsPlayer(other)) return;
            NotifyPlayerExited();
        }

        public void NotifyPlayerEntered()
        {
            playerInside = true;
            CheckpointManager mgr = CheckpointManager.Instance;
            if (scriptedDefeat && mgr != null) mgr.NotifyScriptedZoneEntered(this);
            Action<EncounterZone> e = PlayerEntered;
            if (e != null) e(this);
            if (!cleared && !active) Begin();
        }

        public void NotifyPlayerExited()
        {
            playerInside = false;
            CheckpointManager mgr = CheckpointManager.Instance;
            if (scriptedDefeat && mgr != null) mgr.NotifyScriptedZoneExited(this);
        }

        public void Begin()
        {
            if (cleared || active) return;
            active = true;
            SetDoorsLocked(true);
            OnStarted.Invoke();
            Action<EncounterZone> e = Started;
            if (e != null) e(this);
        }

        /// <summary>Call when the encounter is won. Idempotent.</summary>
        public void MarkCleared()
        {
            if (cleared) return;
            cleared = true;
            active = false;
            SetDoorsLocked(false);
            OnCleared.Invoke();
            Action<EncounterZone> e = Cleared;
            if (e != null) e(this);
        }

        void SetDoorsLocked(bool locked)
        {
            if (lockDoorsWhileActive == null) return;
            foreach (TempleDoor d in lockDoorsWhileActive)
                if (d != null) d.SetLocked(locked);
        }

        public override void CaptureCheckpointState(CheckpointSnapshot snapshot)
        {
            if (cleared) snapshot.ClearedEncounters.Add(id);
            else snapshot.ClearedEncounters.Remove(id);
        }

        public override void RestoreCheckpointState(CheckpointSnapshot snapshot)
        {
            bool wasCleared = cleared;
            cleared = snapshot.IsEncounterCleared(id);
            active = false;
            playerInside = false;
            CheckpointManager mgr = CheckpointManager.Instance;
            if (scriptedDefeat && mgr != null) mgr.NotifyScriptedZoneExited(this);
            // Doors are restored by TempleDoor itself; just release encounter locks for uncleared fights.
            if (!cleared) SetDoorsLocked(false);
            if (wasCleared && !cleared) SetDoorsLocked(false);
        }
    }
}
