using UnityEngine;

namespace ClankerStudios.DarkPaladin.Level
{
    public enum MarkerKind { EnemySpawnZone, PatrolPoint, Anchor, StartSpot, TrapPlaceholder, BrazierPlaceholder, PrisonerPlaceholder }

    /// <summary>
    /// Editor/scene gizmo marker on otherwise empty GameObjects. Spawn zones and patrol
    /// points are for the AI owner (Cortana); anchors mark where later extensions attach.
    /// Draws nothing in a build.
    /// </summary>
    [AddComponentMenu("Dark Paladin/Level/Marker Gizmo")]
    public class MarkerGizmo : MonoBehaviour
    {
        public MarkerKind kind = MarkerKind.EnemySpawnZone;
        public Vector3 size = new Vector3(4f, 0.2f, 4f);
        public float radius = 0.5f;

        void OnDrawGizmos()
        {
            switch (kind)
            {
                case MarkerKind.EnemySpawnZone:
                    Gizmos.color = Color.red;
                    Gizmos.DrawWireCube(transform.position + Vector3.up * size.y * 0.5f, size);
                    break;
                case MarkerKind.PatrolPoint:
                    Gizmos.color = Color.cyan;
                    Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, radius);
                    break;
                case MarkerKind.Anchor:
                    Gizmos.color = Color.magenta;
                    Gizmos.DrawWireCube(transform.position + Vector3.up * 2f, new Vector3(size.x, 4f, 0.5f));
                    break;
                case MarkerKind.StartSpot:
                    Gizmos.color = Color.white;
                    Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.9f, 0.6f);
                    break;
                case MarkerKind.TrapPlaceholder:
                    Gizmos.color = Color.yellow;
                    Gizmos.DrawWireCube(transform.position, size);
                    break;
                default:
                    Gizmos.color = Color.green;
                    Gizmos.DrawWireSphere(transform.position + Vector3.up, radius);
                    break;
            }
        }
    }
}
