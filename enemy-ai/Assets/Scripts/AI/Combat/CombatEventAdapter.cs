using System;
using UnityEngine;
using ClankerStudios.DarkPaladin.Combat;

namespace ClankerStudios.DarkPaladin.AI
{
    /// <summary>
    /// THE ONLY FILE that touches Gamma's poise event signatures. If they change, change only this file.
    /// Matched against combat/Scripts/Defense/PoiseComponent.cs as of Dec 31, 2026 23:15 MT:
    ///   event Action&lt;PoiseComponent, HitInfo&gt; Staggered;
    ///   event Action&lt;PoiseComponent, HitInfo&gt; GuardBroken;
    ///   event Action&lt;PoiseComponent, HitInfo&gt; Parried;        (raised on the attacker)
    ///   event Action&lt;PoiseComponent&gt; PoiseRecovered;
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Dark Paladin/AI/Combat Event Adapter")]
    public class CombatEventAdapter : MonoBehaviour, ICombatReactionSource
    {
        [Tooltip("Gamma's PoiseComponent. Empty = search this object, parents, then children once in Awake.")]
        [SerializeField] PoiseComponent poise;

        public event Action Staggered;
        public event Action GuardBroken;
        public event Action Parried;
        public event Action PoiseRecovered;

        public PoiseComponent Poise { get { return poise; } }
        public bool IsStaggered { get { return poise != null && poise.IsStaggered; } }
        public bool IsGuardBroken { get { return poise != null && poise.IsGuardBroken; } }

        void Awake()
        {
            if (poise == null) poise = GetComponentInParent<PoiseComponent>();
            if (poise == null) poise = GetComponentInChildren<PoiseComponent>();
        }

        void OnEnable()
        {
            if (poise == null) return;
            poise.Staggered += OnStaggered;
            poise.GuardBroken += OnGuardBroken;
            poise.Parried += OnParried;
            poise.PoiseRecovered += OnPoiseRecovered;
        }

        void OnDisable()
        {
            if (poise == null) return;
            poise.Staggered -= OnStaggered;
            poise.GuardBroken -= OnGuardBroken;
            poise.Parried -= OnParried;
            poise.PoiseRecovered -= OnPoiseRecovered;
        }

        void OnStaggered(PoiseComponent p, HitInfo hit) { var e = Staggered; if (e != null) e(); }
        void OnGuardBroken(PoiseComponent p, HitInfo hit) { var e = GuardBroken; if (e != null) e(); }
        void OnParried(PoiseComponent p, HitInfo hit) { var e = Parried; if (e != null) e(); }
        void OnPoiseRecovered(PoiseComponent p) { var e = PoiseRecovered; if (e != null) e(); }
    }
}
