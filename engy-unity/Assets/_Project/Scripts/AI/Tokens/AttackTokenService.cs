using UnityEngine;

namespace ClankerStudios.DarkPaladin.AI
{
    /// <summary>
    /// Scene-level host for the coordinator. Put one in the scene (or it self-creates on first use).
    /// Brains reference it, or fall back to the shared instance.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Dark Paladin/AI/Attack Token Service")]
    public class AttackTokenService : MonoBehaviour
    {
        [Min(0)] public int maxMeleeAttackers = 1;
        [Min(0)] public int maxRangedAttackers = 1;
        [Min(0f)] public float minResolveSeparation = 0.35f;
        [Min(0f)] public float offscreenDelay = 0.5f;
        [Min(1f)] public float offscreenTelegraphMultiplier = 1.35f;
        [Min(0f)] public float maxStartDelay = 2.5f;

        AttackTokenCoordinator coordinator;
        static AttackTokenService instance;

        public static bool HasInstance { get { return instance != null; } }

        public static AttackTokenService Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("AttackTokenService (auto)");
                    instance = go.AddComponent<AttackTokenService>();
                }
                return instance;
            }
        }

        public AttackTokenCoordinator Coordinator
        {
            get
            {
                if (coordinator == null) coordinator = new AttackTokenCoordinator();
                ApplySettings();
                return coordinator;
            }
        }

        void Awake()
        {
            if (instance == null) instance = this;
            coordinator = new AttackTokenCoordinator();
            ApplySettings();
        }

        void OnDestroy() { if (instance == this) instance = null; }

        void ApplySettings()
        {
            coordinator.MaxMeleeTokens = maxMeleeAttackers;
            coordinator.MaxRangedTokens = maxRangedAttackers;
            coordinator.MinResolveSeparation = minResolveSeparation;
            coordinator.OffscreenDelay = offscreenDelay;
            coordinator.OffscreenTelegraphMultiplier = offscreenTelegraphMultiplier;
            coordinator.MaxStartDelay = maxStartDelay;
        }
    }
}
