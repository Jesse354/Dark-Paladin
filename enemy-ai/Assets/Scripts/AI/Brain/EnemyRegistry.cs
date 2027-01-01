using System;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.AI
{
    /// <summary>
    /// Static registry of active enemy brains so alert propagation never uses Find calls.
    /// Also holds the player target provider so enemies don't search for the player.
    /// </summary>
    public static class EnemyRegistry
    {
        public const int MaxEnemies = 128;
        static readonly EnemyBrain[] brains = new EnemyBrain[MaxEnemies];
        static int count;

        static ITargetProvider provider;
        static Transform explicitTarget;

        public static int Count { get { return count; } }
        public static EnemyBrain Get(int i) { return brains[i]; }

        public static void Register(EnemyBrain b)
        {
            if (b == null) return;
            for (int i = 0; i < count; i++) if (brains[i] == b) return;
            if (count >= MaxEnemies) { Debug.LogWarning("EnemyRegistry full"); return; }
            brains[count++] = b;
        }

        public static void Unregister(EnemyBrain b)
        {
            for (int i = 0; i < count; i++)
            {
                if (brains[i] == b)
                {
                    brains[i] = brains[count - 1];
                    brains[count - 1] = null;
                    count--;
                    return;
                }
            }
        }

        /// <summary>Engy/Michael call this once with whatever knows the paladin's transform.</summary>
        public static void SetTargetProvider(ITargetProvider p) { provider = p; }
        public static void SetPlayerTarget(Transform t) { explicitTarget = t; }

        public static Transform PlayerTarget
        {
            get
            {
                if (explicitTarget != null) return explicitTarget;
                if (provider != null && provider.HasTarget) return provider.Target;
                return null;
            }
        }

        /// <summary>Report a noise at a position; enemies within their hearing range investigate.</summary>
        public static void ReportNoise(Vector3 position, float loudnessRadius)
        {
            for (int i = 0; i < count; i++)
                if (brains[i] != null) brains[i].HearNoise(position, loudnessRadius);
        }

        /// <summary>Clear static state (domain reload disabled / scene restart).</summary>
        public static void ClearAll()
        {
            for (int i = 0; i < count; i++) brains[i] = null;
            count = 0;
            provider = null;
            explicitTarget = null;
        }
    }

    /// <summary>Optional scene component: registers a Transform as the player target.</summary>
    [AddComponentMenu("Dark Paladin/AI/Player Target Registrar")]
    public class PlayerTargetRegistrar : MonoBehaviour, ITargetProvider
    {
        [Tooltip("Defaults to this transform.")]
        public Transform target;
        public Transform Target { get { return target != null ? target : transform; } }
        public bool HasTarget { get { return Target != null; } }
        void OnEnable() { EnemyRegistry.SetTargetProvider(this); }
        void OnDisable() { EnemyRegistry.SetTargetProvider(null); }
    }
}
