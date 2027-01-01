using System;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Melee hit detection. Enabled only during an attack's active frames by CombatController.
    /// Uses non-allocating overlap queries with fixed buffers, remembers already-hit hurtboxes per swing,
    /// and reports outcomes through events. No allocations per frame.
    /// </summary>
    [DisallowMultipleComponent]
    public class HitboxController : MonoBehaviour
    {
        const int MaxHits = 16;
        const int MaxRemembered = 16;

        [Tooltip("Root used for hitbox offsets (usually the character root). Empty = this transform.")]
        public Transform origin;
        public LayerMask hurtboxMask = ~0;
        public int teamId;

        /// <summary>(hurtbox, hit, outcome) for each new hurtbox touched during the swing.</summary>
        public event Action<Hurtbox, DamageInfo, HitOutcome> HitLanded;

        readonly Collider[] _overlaps = new Collider[MaxHits];
        readonly Hurtbox[] _alreadyHit = new Hurtbox[MaxRemembered];
        int _alreadyHitCount;
        AttackDefinition _attack;
        GameObject _attacker;
        bool _active;

        public bool IsActive => _active;
        public AttackDefinition CurrentAttack => _attack;

        void Awake() { if (origin == null) origin = transform; }

        public void BeginSwing(AttackDefinition attack, GameObject attacker)
        {
            _attack = attack;
            _attacker = attacker;
            _alreadyHitCount = 0;
            _active = attack != null;
        }

        public void EndSwing()
        {
            _active = false;
            _attack = null;
        }

        /// <summary>Call once per frame while active (CombatController does this).</summary>
        public void Tick()
        {
            if (!_active || _attack == null) return;

            Vector3 center = origin.TransformPoint(_attack.hitboxOffset);
            int count;
            Vector3 half = _attack.hitboxSize * 0.5f;
            switch (_attack.hitboxShape)
            {
                case HitboxShape.Sphere:
                    count = Physics.OverlapSphereNonAlloc(center, half.x, _overlaps, hurtboxMask, QueryTriggerInteraction.Collide);
                    break;
                case HitboxShape.Capsule:
                {
                    float radius = half.x;
                    float halfSeg = Mathf.Max(0f, half.y - radius);
                    count = Physics.OverlapCapsuleNonAlloc(center + Vector3.up * halfSeg, center - Vector3.up * halfSeg,
                        radius, _overlaps, hurtboxMask, QueryTriggerInteraction.Collide);
                    break;
                }
                default:
                    count = Physics.OverlapBoxNonAlloc(center, half, _overlaps, origin.rotation, hurtboxMask, QueryTriggerInteraction.Collide);
                    break;
            }

            for (int i = 0; i < count; i++)
            {
                Collider col = _overlaps[i];
                if (col == null) continue;
                Hurtbox hb = col.GetComponent<Hurtbox>();
                if (hb == null || hb.TeamId == teamId) continue;
                if (WasHit(hb)) continue;
                Remember(hb);

                Vector3 dir = hb.transform.position - origin.position;
                dir.y = 0f;
                dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : origin.forward;
                Vector3 point = col.ClosestPoint(center);
                DamageInfo info = DamageInfo.FromAttack(_attack, _attacker, point, dir);
                HitOutcome outcome = hb.ReceiveHit(in info);
                HitLanded?.Invoke(hb, info, outcome);
            }
        }

        bool WasHit(Hurtbox hb)
        {
            for (int i = 0; i < _alreadyHitCount; i++) if (_alreadyHit[i] == hb) return true;
            return false;
        }

        void Remember(Hurtbox hb)
        {
            if (_alreadyHitCount < MaxRemembered) _alreadyHit[_alreadyHitCount++] = hb;
        }

        void OnDrawGizmosSelected()
        {
            if (_attack == null) return;
            Transform o = origin != null ? origin : transform;
            Gizmos.color = _active ? Color.red : Color.yellow;
            Gizmos.matrix = Matrix4x4.TRS(o.TransformPoint(_attack.hitboxOffset), o.rotation, Vector3.one);
            if (_attack.hitboxShape == HitboxShape.Sphere) Gizmos.DrawWireSphere(Vector3.zero, _attack.hitboxSize.x * 0.5f);
            else Gizmos.DrawWireCube(Vector3.zero, _attack.hitboxSize);
        }
    }
}
