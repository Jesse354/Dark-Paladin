using System.Collections.Generic;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Level
{
    /// <summary>
    /// Ordered patrol route for the AI owner (Cortana). Waypoints are kept in list order.
    /// If the list is empty, the route's children are used in hierarchy order, so a route
    /// made of child empties works without wiring anything.
    /// Deliberately does not reference the AI assembly; Cortana's IPatrolRouteProvider can be
    /// implemented by a tiny adapter, or the AI can read Waypoints directly.
    /// </summary>
    [AddComponentMenu("Dark Paladin/Level/Patrol Route")]
    public class PatrolRoute : MonoBehaviour
    {
        [SerializeField] string routeId = "route";
        [SerializeField] List<Transform> waypoints = new List<Transform>();
        [SerializeField] bool loop = true;

        public string RouteId { get { return routeId; } set { routeId = value; } }
        public bool Loop { get { return loop; } set { loop = value; } }

        /// <summary>Ordered waypoints. Falls back to children in hierarchy order when the list is empty.</summary>
        public List<Transform> Waypoints
        {
            get
            {
                if (waypoints != null && waypoints.Count > 0) return waypoints;
                List<Transform> children = new List<Transform>();
                foreach (Transform c in transform) children.Add(c);
                return children;
            }
        }

        public int WaypointCount { get { return Waypoints.Count; } }

        public Transform GetWaypoint(int index)
        {
            List<Transform> w = Waypoints;
            return index >= 0 && index < w.Count ? w[index] : null;
        }

        /// <summary>Append a waypoint transform to the ordered list.</summary>
        public void AddWaypoint(Transform t)
        {
            if (t != null) waypoints.Add(t);
        }

        /// <summary>Copy children into the list, in hierarchy order.</summary>
        public void CaptureChildren()
        {
            waypoints.Clear();
            foreach (Transform c in transform) waypoints.Add(c);
        }

        void OnDrawGizmos()
        {
            List<Transform> w = Waypoints;
            Gizmos.color = Color.cyan;
            for (int i = 0; i < w.Count; i++)
            {
                if (w[i] == null) continue;
                Gizmos.DrawWireSphere(w[i].position + Vector3.up * 0.5f, 0.4f);
                int j = i + 1;
                if (j >= w.Count) { if (!loop) break; j = 0; }
                if (w[j] != null) Gizmos.DrawLine(w[i].position + Vector3.up * 0.5f, w[j].position + Vector3.up * 0.5f);
            }
        }
    }

    /// <summary>
    /// Enemy spawn zone marker for the AI owner. Box footprint (size) plus an optional patrol route
    /// that enemies spawned here should follow.
    /// </summary>
    [AddComponentMenu("Dark Paladin/Level/Enemy Spawn Zone")]
    public class EnemySpawnZone : MonoBehaviour
    {
        [SerializeField] string zoneId = "zone";
        [SerializeField] Vector3 size = new Vector3(6f, 0.2f, 6f);
        [SerializeField] PatrolRoute patrolRoute;
        [SerializeField, Tooltip("Suggested enemy count. Placeholder; the AI owner decides real counts.")]
        int suggestedCount = 2;

        public string ZoneId { get { return zoneId; } set { zoneId = value; } }
        public Vector3 Size { get { return size; } set { size = value; } }
        public PatrolRoute PatrolRoute { get { return patrolRoute; } set { patrolRoute = value; } }
        public int SuggestedCount { get { return suggestedCount; } set { suggestedCount = value; } }
        public Vector3 Center { get { return transform.position; } }
        public float Radius { get { return Mathf.Max(size.x, size.z) * 0.5f; } }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(transform.position + Vector3.up * size.y * 0.5f, size);
            if (patrolRoute != null) Gizmos.DrawLine(transform.position, patrolRoute.transform.position);
        }
    }
}
