using UnityEngine;

namespace ClankerStudios.DarkPaladin.Level
{
    /// <summary>
    /// Trigger volume that activates a checkpoint when the player enters it.
    /// Requires a trigger collider (the blockout builder adds a BoxCollider).
    /// </summary>
    [AddComponentMenu("Dark Paladin/Level/Checkpoint")]
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] string id = "checkpoint";
        [SerializeField, Tooltip("Where the player reappears. Defaults to this object's transform.")]
        Transform spawnPoint;
        [SerializeField, Tooltip("Activate only the first time the player enters.")]
        bool activateOnce = false;

        bool activated;

        public string Id { get { return id; } set { id = value; } }
        public Transform SpawnPoint { get { return spawnPoint != null ? spawnPoint : transform; } }
        public bool HasActivated { get { return activated; } }

        public void SetSpawnPoint(Transform t) { spawnPoint = t; }

        void OnTriggerEnter(Collider other)
        {
            CheckpointManager mgr = CheckpointManager.Instance;
            if (mgr == null || !mgr.IsPlayer(other)) return;
            TryActivate();
        }

        /// <summary>Activate from code (e.g. after a cutscene). Returns false if it was a one-shot that already fired.</summary>
        public bool TryActivate()
        {
            if (activateOnce && activated) return false;
            activated = true;
            CheckpointManager mgr = CheckpointManager.Instance;
            if (mgr == null) return false;
            mgr.ActivateCheckpoint(this);
            return true;
        }
    }
}
