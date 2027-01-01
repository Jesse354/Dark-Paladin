using UnityEngine;

namespace ClankerStudios.DarkPaladin.Core
{
    /// <summary>
    /// Moves the player onto Michael's PlayerSpawnPoint after the temple blockout builds, then removes
    /// itself. Looks the spawn point up by type name (no level-systems dependency). Gives up after
    /// a few seconds and leaves the player where it is.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SnapToPlayerSpawnPoint : MonoBehaviour
    {
        private const float GiveUpAfter = 3f;
        private float _elapsed;
        private int _frames;

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            // Skip the first frame: if a saved blockout is rebuilt in Start(), the old spawn point is only
            // destroyed at the end of that frame, and this lookup can't see Michael's retiring list.
            if (++_frames < 2) return;
            Transform spawn = FindSpawn();
            if (spawn != null)
            {
                CharacterController cc = GetComponent<CharacterController>();
                bool wasEnabled = cc != null && cc.enabled;
                if (cc != null) cc.enabled = false; // CharacterController overrides direct position writes
                transform.SetPositionAndRotation(spawn.position, Quaternion.Euler(0f, spawn.eulerAngles.y, 0f));
                if (cc != null) cc.enabled = wasEnabled;
                Destroy(this);
                return;
            }
            if (_elapsed >= GiveUpAfter)
            {
                Debug.LogWarning("[ArenaBootstrap] Temple layout found but no PlayerSpawnPoint appeared; player left at origin.");
                Destroy(this);
            }
        }

        private static Transform FindSpawn()
        {
            MonoBehaviour[] all = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].GetType().Name == "PlayerSpawnPoint") return all[i].transform;
            }
            return null;
        }
    }
}
