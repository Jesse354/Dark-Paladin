using System;
using UnityEngine;
using UnityEngine.Events;

namespace ClankerStudios.DarkPaladin.Level
{
    /// <summary>
    /// Placeholder temple door. Open/closed state is saved in the checkpoint snapshot.
    /// Moves or hides a slab child named "Slab" if present (the blockout builder creates one).
    /// </summary>
    [AddComponentMenu("Dark Paladin/Level/Temple Door")]
    public class TempleDoor : CheckpointPersistentBase
    {
        [SerializeField] string id = "door";
        [SerializeField] bool open;
        [SerializeField] bool locked;
        [SerializeField, Tooltip("Child moved when opening. Found by child name Slab if empty.")]
        Transform slab;
        [SerializeField, Tooltip("How far the slab slides up when open, in metres.")]
        float openLift = 4.5f;

        Vector3 closedLocalPos;
        bool slabCached;

        public UnityEvent OnOpened = new UnityEvent();
        public UnityEvent OnClosed = new UnityEvent();
        public event Action<TempleDoor> StateChanged;

        public override string CheckpointId { get { return id; } }
        public string Id { get { return id; } set { id = value; } }
        public bool IsOpen { get { return open; } }
        public bool IsLocked { get { return locked; } }

        void Start() { CacheSlab(); ApplyVisual(); }

        void CacheSlab()
        {
            if (slabCached) return;
            slabCached = true;
            if (slab == null) slab = transform.Find("Slab");
            if (slab != null) closedLocalPos = slab.localPosition;
        }

        /// <summary>Open the door. Fails if locked. Returns true if the state changed.</summary>
        public bool Open()
        {
            if (locked || open) return false;
            open = true;
            ApplyVisual();
            OnOpened.Invoke();
            Raise();
            return true;
        }

        public bool Close()
        {
            if (!open) return false;
            open = false;
            ApplyVisual();
            OnClosed.Invoke();
            Raise();
            return true;
        }

        public void SetLocked(bool value) { locked = value; }

        void Raise()
        {
            Action<TempleDoor> e = StateChanged;
            if (e != null) e(this);
        }

        void ApplyVisual()
        {
            CacheSlab();
            if (slab == null) return;
            slab.localPosition = open ? closedLocalPos + Vector3.up * openLift : closedLocalPos;
            Collider c = slab.GetComponent<Collider>();
            if (c != null) c.enabled = !open;
        }

        public override void CaptureCheckpointState(CheckpointSnapshot snapshot)
        {
            snapshot.DoorOpen[id] = open;
        }

        public override void RestoreCheckpointState(CheckpointSnapshot snapshot)
        {
            bool target = snapshot.GetDoorOpen(id, open);
            if (target == open) { ApplyVisual(); return; }
            open = target;
            ApplyVisual();
            Raise();
        }
    }
}
