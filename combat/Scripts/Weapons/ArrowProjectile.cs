using System;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Pooled arrow. Straight line by default (massless bound arrow), optional light gravity.
    /// Moves with a raycast per frame so fast arrows don't tunnel. Player arrow damage falls off past effective range.
    /// No arrow can be parried: dodge i-frames are the defence. All hits go through Hurtbox.
    /// </summary>
    public class ArrowProjectile : MonoBehaviour
    {
        public const float StandardGravity = -9.81f;

        public LayerMask hitMask = ~0;
        [Tooltip("Maximum distance an enemy arrow travels before disappearing. Player arrows use BowDefinition.maxRange.")]
        public float enemyMaxRange = 60f;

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
        bool _passThroughAllies;
        HitInfo _info;
        readonly RaycastHit[] _hits = new RaycastHit[8];

        public bool IsFlying => _flying;
        public int TeamId => _teamId;

        /// <summary>Player arrow launch.</summary>
        public void Launch(Vector3 position, Vector3 direction, float speed, BowDefinition def, GameObject shooter, int teamId, float drawScale)
        {
            _gravity = def.arrowGravity;
            _effectiveRange = def.effectiveRange;
            _maxRange = def.maxRange;
            _falloffAtMax = def.damageAtMaxRange;
            _passThroughAllies = false;
            HitInfo info = new HitInfo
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
            Begin(position, direction, speed, teamId, info);
        }

        /// <summary>
        /// Enemy arrow launch; needs no BowDefinition. Fire through EnemyArrowPool.Fire instead of calling this directly.
        /// gravityScale multiplies standard gravity (-9.81 m/s²): 0 = straight, 1 = full gravity.
        /// </summary>
        public void Launch(Vector3 origin, Vector3 direction, float speed, float damage, float poiseDamage, float gravityScale,
            GameObject owner, CombatTeam team)
        {
            Vector3 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            _gravity = StandardGravity * gravityScale;
            _maxRange = enemyMaxRange;
            _effectiveRange = enemyMaxRange; // no distance falloff for enemy arrows
            _falloffAtMax = 1f;
            _passThroughAllies = true;
            HitInfo info = HitInfo.FromEnemyAttack(owner, damage, poiseDamage, origin, dir, false, false, WeaponKind.EnemyRanged);
            Begin(origin, dir, speed, (int)team, info);
        }

        void Begin(Vector3 position, Vector3 direction, float speed, int teamId, HitInfo info)
        {
            transform.position = position;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            transform.rotation = Quaternion.LookRotation(direction);
            _velocity = direction * speed;
            _travelled = 0f;
            _teamId = teamId;
            _info = info;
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
                if (_hits[i].collider == null) continue;
                if (_hits[i].distance < bestDist)
                {
                    // Ignore the shooter.
                    if (_info.Attacker != null && _hits[i].collider.transform.IsChildOf(_info.Attacker.transform)) continue;
                    // Enemy arrows pass through the other hurtboxes of their own team.
                    if (_passThroughAllies)
                    {
                        Hurtbox friendly = _hits[i].collider.GetComponent<Hurtbox>();
                        if (friendly != null && friendly.TeamId == _teamId) continue;
                    }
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
                    HitInfo info = _info;
                    info.Amount *= RangeScale();
                    info.PoiseDamage *= RangeScale();
                    info.Point = h.point;
                    info.Direction = dir;
                    hb.ReceiveHit(in info);
                }
                Finish(true);
                return;
            }

            transform.position += step;
            _travelled += dist;
            if (_velocity.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(_velocity);
            if (_travelled >= _maxRange) Finish(false);
        }

        float RangeScale()
        {
            if (_travelled <= _effectiveRange || _maxRange <= _effectiveRange) return 1f;
            float t = Mathf.Clamp01((_travelled - _effectiveRange) / (_maxRange - _effectiveRange));
            return Mathf.Lerp(1f, _falloffAtMax, t);
        }

        /// <summary>Stops the arrow and returns it to its pool without raising Finished (checkpoint restore).</summary>
        public void Despawn()
        {
            _flying = false;
            gameObject.SetActive(false);
        }

        void Finish(bool hitSomething)
        {
            _flying = false;
            Finished?.Invoke(this, hitSomething);
            gameObject.SetActive(false);
        }
    }
}
