using System;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Pooled arrow. Straight line by default (massless bound arrow), optional light gravity.
    /// Moves with a raycast per frame so fast arrows don't tunnel. Damage falls off past effective range.
    /// </summary>
    public class ArrowProjectile : MonoBehaviour
    {
        public LayerMask hitMask = ~0;

        /// <summary>Raised when the arrow stops (hit or max range): (arrow, hit something).</summary>
        public event Action<ArrowProjectile, bool> Finished;

        Vector3 _velocity;
        float _gravity;
        float _travelled;
        float _effectiveRange;
        float _maxRange;
        float _falloffAtMax;
        int _teamId;
        bool _flying;
        DamageInfo _info;
        readonly RaycastHit[] _hits = new RaycastHit[4];

        public bool IsFlying => _flying;

        public void Launch(Vector3 position, Vector3 direction, float speed, BowDefinition def, GameObject shooter, int teamId, float drawScale)
        {
            transform.position = position;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            transform.rotation = Quaternion.LookRotation(direction);
            _velocity = direction * speed;
            _gravity = def.arrowGravity;
            _effectiveRange = def.effectiveRange;
            _maxRange = def.maxRange;
            _falloffAtMax = def.damageAtMaxRange;
            _travelled = 0f;
            _teamId = teamId;
            _info = new DamageInfo
            {
                Amount = def.fullDrawDamage * drawScale,
                PoiseDamage = def.fullDrawPoiseDamage * drawScale,
                Type = DamageType.Arrow,
                Weapon = WeaponKind.Bow,
                BreaksGuard = false,
                Parryable = false,
                Unblockable = false,
                Attacker = shooter,
                AttackId = 0
            };
            _flying = true;
            gameObject.SetActive(true);
        }

        void Update()
        {
            if (!_flying) return;
            float dt = Time.deltaTime;
            if (_gravity != 0f) _velocity += Vector3.up * (_gravity * dt);

            Vector3 step = _velocity * dt;
            float dist = step.magnitude;
            if (dist <= 0f) return;
            Vector3 dir = step / dist;

            int count = Physics.RaycastNonAlloc(transform.position, dir, _hits, dist, hitMask, QueryTriggerInteraction.Collide);
            int best = -1;
            float bestDist = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (_hits[i].distance < bestDist)
                {
                    // Ignore the shooter.
                    if (_info.Attacker != null && _hits[i].collider.transform.IsChildOf(_info.Attacker.transform)) continue;
                    bestDist = _hits[i].distance;
                    best = i;
                }
            }

            if (best >= 0)
            {
                RaycastHit h = _hits[best];
                transform.position = h.point;
                _travelled += h.distance;
                Hurtbox hb = h.collider.GetComponent<Hurtbox>();
                if (hb != null && hb.TeamId != _teamId)
                {
                    DamageInfo info = _info;
                    info.Amount *= RangeScale();
                    info.PoiseDamage *= RangeScale();
                    info.Point = h.point;
                    info.Direction = dir;
                    hb.ReceiveHit(in info);
                }
                Finish(true, h.collider);
                return;
            }

            transform.position += step;
            _travelled += dist;
            if (_velocity.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(_velocity);
            if (_travelled >= _maxRange) Finish(false, null);
        }

        float RangeScale()
        {
            if (_travelled <= _effectiveRange || _maxRange <= _effectiveRange) return 1f;
            float t = Mathf.Clamp01((_travelled - _effectiveRange) / (_maxRange - _effectiveRange));
            return Mathf.Lerp(1f, _falloffAtMax, t);
        }

        void Finish(bool hitSomething, Collider hit)
        {
            _flying = false;
            Finished?.Invoke(this, hitSomething);
            gameObject.SetActive(false);
        }
    }
}
