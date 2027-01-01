using System;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    public enum BowPhase { Idle, EnterAim, Nock, Draw, Release, FollowThrough }

    /// <summary>
    /// Bow draw/release logic and a fixed arrow pool. The CombatStateMachine decides when phases advance;
    /// this component tracks draw fraction, fires pooled arrows and exposes animation values.
    /// Arrows are created once in Awake (pool), never during play.
    /// </summary>
    [DisallowMultipleComponent]
    public class BowController : MonoBehaviour
    {
        public BowDefinition definition;
        [Tooltip("Arrow prefab with ArrowProjectile. Placeholder is fine. Instantiated poolSize times in Awake.")]
        public ArrowProjectile arrowPrefab;
        [Range(1, 64)] public int poolSize = 16;
        [Tooltip("Where arrows spawn (bow hand / string). Empty = this transform + offset.")]
        public Transform arrowSpawn;
        public LayerMask arrowHitMask = ~0;
        public int teamId;

        /// <summary>(draw fraction) when an arrow is released.</summary>
        public event Action<float> ArrowReleased;
        public event Action ShotCancelled;

        ArrowProjectile[] _pool;
        int _nextPool;

        public BowPhase Phase { get; private set; }
        /// <summary>0..1 draw amount.</summary>
        public float DrawFraction { get; private set; }
        public float FullDrawHeldSeconds { get; private set; }
        public bool IsAiming => Phase != BowPhase.Idle;

        void Awake()
        {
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

        public void SetPhase(BowPhase phase)
        {
            Phase = phase;
            if (phase == BowPhase.Idle || phase == BowPhase.EnterAim) { DrawFraction = 0f; FullDrawHeldSeconds = 0f; }
        }

        /// <summary>Cancels aiming/drawing without releasing an arrow (e.g. dodge).</summary>
        public void CancelDraw()
        {
            bool wasAiming = IsAiming;
            SetPhase(BowPhase.Idle);
            if (wasAiming) ShotCancelled?.Invoke();
        }

        /// <summary>Advances the draw while in BowPhase.Draw.</summary>
        public void TickDraw(float dt)
        {
            if (definition == null || Phase != BowPhase.Draw) return;
            if (DrawFraction < 1f)
            {
                float frames = Mathf.Max(1, definition.fullDrawFrames);
                DrawFraction = Mathf.Min(1f, DrawFraction + CombatTime.SecondsToFrames(dt) / frames);
            }
            else FullDrawHeldSeconds += dt;
        }

        /// <summary>Cosmetic sway multiplier: grows after steadyHoldSeconds at full draw.</summary>
        public float SwayScale
        {
            get
            {
                if (definition == null || FullDrawHeldSeconds <= definition.steadyHoldSeconds) return 1f;
                return 1f + Mathf.Min(2f, (FullDrawHeldSeconds - definition.steadyHoldSeconds) * 0.5f);
            }
        }

        /// <summary>Releases the string. Returns true if an arrow was fired.</summary>
        public bool Release(Vector3 aimDirection, GameObject shooter)
        {
            if (definition == null) return false;
            float draw = DrawFraction;
            if (draw < definition.minDrawToFire)
            {
                ShotCancelled?.Invoke();
                return false;
            }
            float t = Mathf.InverseLerp(definition.minDrawToFire, 1f, draw);
            float damageScale = Mathf.Lerp(definition.minDrawDamageScale, 1f, t);
            float speed = Mathf.Lerp(definition.minArrowSpeed, definition.maxArrowSpeed, t);

            ArrowProjectile arrow = GetPooledArrow();
            if (arrow != null)
            {
                Vector3 pos = arrowSpawn != null ? arrowSpawn.position : transform.position + transform.forward * 0.5f + Vector3.up * 1.4f;
                arrow.Launch(pos, aimDirection, speed, definition, shooter, teamId, damageScale);
            }
            ArrowReleased?.Invoke(draw);
            return true;
        }

        ArrowProjectile GetPooledArrow()
        {
            if (_pool == null || _pool.Length == 0) return null;
            // Prefer an idle arrow; if all are flying, reuse the oldest in round-robin order (cap).
            for (int i = 0; i < _pool.Length; i++)
            {
                int idx = (_nextPool + i) % _pool.Length;
                ArrowProjectile a = _pool[idx];
                if (a != null && !a.IsFlying)
                {
                    _nextPool = (idx + 1) % _pool.Length;
                    return a;
                }
            }
            ArrowProjectile reuse = _pool[_nextPool];
            _nextPool = (_nextPool + 1) % _pool.Length;
            return reuse;
        }
    }
}
