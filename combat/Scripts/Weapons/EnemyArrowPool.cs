using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Fixed pool of enemy arrows, shared by all enemy archers. Separate from the paladin's BowController pool
    /// so enemy fire never removes a player arrow. All arrows are created once; firing never instantiates.
    /// Place on a stationary scene object, not on an enemy, so arrows don't inherit an enemy's movement.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyArrowPool : MonoBehaviour
    {
        public ArrowProjectile arrowPrefab;
        [Range(1, 128)] public int poolSize = 16;
        public LayerMask arrowHitMask = ~0;

        ArrowProjectile[] _pool;
        int _next;

        public int Capacity => _pool != null ? _pool.Length : 0;

        void Awake() { EnsurePool(); }

        void EnsurePool()
        {
            if (_pool != null) return;
            _pool = new ArrowProjectile[Mathf.Max(1, poolSize)];
            if (arrowPrefab == null) return;
            for (int i = 0; i < _pool.Length; i++)
            {
                ArrowProjectile a = Instantiate(arrowPrefab, transform);
                a.hitMask = arrowHitMask;
                a.gameObject.SetActive(false);
                _pool[i] = a;
            }
        }

        /// <summary>
        /// Fires a pooled enemy arrow. Returns the arrow, or null if the pool has no prefab.
        /// When every arrow is in flight, the pool reuses one in round-robin order.
        /// </summary>
        public ArrowProjectile Fire(Vector3 origin, Vector3 direction, float speed, float damage, float poiseDamage, float gravityScale,
            GameObject owner, CombatTeam team = CombatTeam.Enemy)
        {
            EnsurePool();
            ArrowProjectile arrow = null;
            for (int i = 0; i < _pool.Length; i++)
            {
                int idx = (_next + i) % _pool.Length;
                ArrowProjectile a = _pool[idx];
                if (a != null && !a.IsFlying)
                {
                    arrow = a;
                    _next = (idx + 1) % _pool.Length;
                    break;
                }
            }
            if (arrow == null)
            {
                arrow = _pool[_next];
                _next = (_next + 1) % _pool.Length;
                if (arrow == null) return null;
            }
            arrow.Launch(origin, direction, speed, damage, poiseDamage, gravityScale, owner, team);
            return arrow;
        }

        /// <summary>Removes all arrows in flight, e.g. on checkpoint restore. Fires no events.</summary>
        public void Clear()
        {
            if (_pool == null) return;
            for (int i = 0; i < _pool.Length; i++)
                if (_pool[i] != null && _pool[i].IsFlying) _pool[i].Despawn();
        }
    }
}
