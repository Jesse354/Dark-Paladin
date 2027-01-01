using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Level
{
    /// <summary>
    /// Initial player spawn at floor level, facing along +Z into the temple.
    /// TempleBlockoutBuilder creates exactly one, at the Command start spot.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Dark Paladin/Level/Player Spawn Point")]
    public class PlayerSpawnPoint : MonoBehaviour
    {
        /// <summary>
        /// Roots of cleared blockouts. Unity destroys objects at the end of the frame,
        /// so lookups ignore these until they are actually gone.
        /// </summary>
        static readonly List<GameObject> retiring = new List<GameObject>();

        /// <summary>The temple's initial player spawn, or null if no temple layout exists. Lets bootstrap code detect a temple layout.</summary>
        public static PlayerSpawnPoint Find()
        {
            foreach (PlayerSpawnPoint p in FindObjectsByType<PlayerSpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (p != null && !IsRetiring(p.transform)) return p;
            return null;
        }

        internal static void Retire(GameObject oldRoot)
        {
            retiring.RemoveAll(g => g == null);
            if (oldRoot != null) retiring.Add(oldRoot);
        }

        internal static bool IsRetiring(Transform t)
        {
            for (int i = 0; i < retiring.Count; i++)
            {
                GameObject r = retiring[i];
                if (r == null) continue;
                Transform c = t;
                while (c != null)
                {
                    if (c == r.transform) return true;
                    c = c.parent;
                }
            }
            return false;
        }

        /// <summary>
        /// Finds an existing player: a PlayerMarker, a GameObject tagged Player, or a MonoBehaviour
        /// whose type (or a base type) is named ThirdPersonController. No compile dependency on the controller.
        /// </summary>
        public static Transform FindExistingPlayer(string playerTag = "Player")
        {
            foreach (PlayerMarker m in FindObjectsByType<PlayerMarker>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (m != null && !IsRetiring(m.transform)) return m.transform;

            if (!string.IsNullOrEmpty(playerTag))
            {
                try
                {
                    GameObject tagged = GameObject.FindGameObjectWithTag(playerTag);
                    if (tagged != null && !IsRetiring(tagged.transform)) return tagged.transform;
                }
                catch (Exception) { /* tag not defined in this project */ }
            }

            return FindController();
        }

        /// <summary>Match by type name, so this assembly never references Engy's controller class.</summary>
        internal static Transform FindController()
        {
            foreach (MonoBehaviour mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (mb == null || IsRetiring(mb.transform)) continue;
                for (Type t = mb.GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                    if (t.Name == "ThirdPersonController") return mb.transform;
            }
            return null;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.white;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.9f, 0.7f);
            Gizmos.DrawLine(transform.position + Vector3.up * 0.9f, transform.position + Vector3.up * 0.9f + transform.forward * 1.5f);
        }
    }
}
