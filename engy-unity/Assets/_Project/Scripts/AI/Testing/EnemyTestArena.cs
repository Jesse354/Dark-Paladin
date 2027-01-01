using UnityEngine;
using ClankerStudios.DarkPaladin.Combat;
using ClankerStudios.DarkPaladin.Level;
using ClankerStudios.DarkPaladin.Player;

namespace ClankerStudios.DarkPaladin.AI
{
    /// <summary>Runtime root of the enemy test arena. Connects the existing or bootstrapped player to the AI.</summary>
    [DisallowMultipleComponent]
    // After NavMeshSurface (-102), before the default-order encounter spawner (0).
    [DefaultExecutionOrder(-101)]
    public class EnemyTestArena : MonoBehaviour, ITargetProvider
    {
        public Transform playerSpawn;
        public Transform player;
        public EnemyEncounterSpawner spawner;
        public AttackTokenService tokens;
        public MeleeTestArena combatSetup;
        public bool navigationEnabled;

        Transform boundPlayer;
        LockOnSystem lockOn;
        float searchTimer;

        public Transform Target { get { return boundPlayer; } }
        public bool HasTarget { get { return boundPlayer != null; } }
        public LockOnSystem PlayerLockOn { get { return lockOn; } }
        public string LastRestorePath { get; private set; }

        void InitializeNavigation()
        {
            // Use the saved editor bake; rebuild only if it is missing.
            Component surface = EnemyArenaNavigation.GetSurface(gameObject);
            Behaviour behaviour = surface as Behaviour;
            navigationEnabled = surface != null && (behaviour == null || behaviour.enabled) &&
                (EnemyArenaNavigation.Data(surface) != null || EnemyArenaNavigation.Build(surface));
            if (spawner != null) spawner.SetTestArenaNavigation(navigationEnabled);
        }

        void OnEnable()
        {
            EnemyRegistry.SetTargetProvider(this);
        }

        void Start() { InitializeNavigation(); FindPlayer(); }

        void OnDisable()
        {
            if (ReferenceEquals(EnemyRegistry.PlayerTarget, boundPlayer)) EnemyRegistry.SetTargetProvider(null);
        }

        void Update()
        {
            if (boundPlayer != null) return;
            searchTimer -= Time.unscaledDeltaTime;
            if (searchTimer > 0f) return;
            searchTimer = 0.25f;
            FindPlayer();
        }

        void FindPlayer()
        {
            Transform found = null;
            if (player != null && player.gameObject.scene == gameObject.scene && player.gameObject.activeInHierarchy)
                found = player;
            if (found == null)
            {
                ThirdPersonController[] controllers = FindObjectsByType<ThirdPersonController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                for (int i = 0; i < controllers.Length; i++)
                {
                    ThirdPersonController c = controllers[i];
                    if (c != null && c.gameObject.scene == gameObject.scene && c.GetComponent<TrainingDummy>() == null)
                    {
                        found = c.transform;
                        break;
                    }
                }
            }
            if (found == null) return;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (found.GetComponent<CombatController>() == null)
            {
                ThirdPersonController controller = found.GetComponent<ThirdPersonController>();
                if (controller != null && combatSetup != null)
                {
                    combatSetup.EquipSpawnedPlayer(controller);
                    // Gamma's melee arena notifies lock-on on the player's first attack.
                    // Here only the enemy AI should send that notification.
                    combatSetup.enabled = false;

                    // Make sure arrows reach the player's trigger hurtbox before its CharacterController.
                    CapsuleCollider body = null;
                    Transform hurt = found.Find("MeleeTest_PlayerHurtbox");
                    if (hurt != null) body = hurt.GetComponent<CapsuleCollider>();
                    if (body != null)
                    {
                        CharacterController cc = found.GetComponent<CharacterController>();
                        float radius = cc != null ? cc.radius : body.radius;
                        body.radius = Mathf.Max(body.radius, radius + 0.08f);
                    }
                }
            }
#endif
            boundPlayer = found;
            player = found;
            lockOn = found.GetComponentInChildren<LockOnSystem>(true);
            EnemyRegistry.SetTargetProvider(this);
            CheckpointManager manager = FindCheckpointManager();
            if (manager != null && (manager.Player != found || manager.PlayerHealth == null))
                manager.SetPlayer(found);
        }

        CheckpointManager FindCheckpointManager()
        {
            CheckpointManager[] managers = FindObjectsByType<CheckpointManager>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < managers.Length; i++)
                if (managers[i] != null && managers[i].enabled && managers[i].gameObject.scene == gameObject.scene)
                    return managers[i];
            return null;
        }

        /// <summary>F3: restore through Michael's CheckpointManager when present, otherwise the spawner's restore path.</summary>
        public void RespawnEncounter()
        {
            if (spawner == null || !spawner.isActiveAndEnabled) return;
            if (spawner.Encounter != null && spawner.Encounter.ScriptedDefeat) return;

            CheckpointManager manager = FindCheckpointManager();
            if (manager != null)
            {
                manager.Register(spawner);
                spawner.Restored += OnSpawnerRestored;
                restoredByManager = false;
                try { manager.RespawnNow(); }
                finally { spawner.Restored -= OnSpawnerRestored; }

                if (!restoredByManager)
                {
                    LastRestorePath = "CheckpointManager refused the restore";
                    return;
                }
                LastRestorePath = "CheckpointManager";
                // A checkpoint saved after clearing the encounter would leave its enemies inactive.
                // F3 is a respawn test, so restore an uncleared snapshot in that case.
                if (spawner.IsCleared)
                {
                    RestoreUnlinked(manager);
                    LastRestorePath = "CheckpointManager + uncleared snapshot";
                }
                return;
            }

            spawner.RestoreCheckpointState(EnemyArenaMath.InitialSnapshot(spawner.CheckpointId));
            if (boundPlayer != null)
            {
                Health hp = boundPlayer.GetComponent<Health>();
                if (hp != null)
                {
                    if (hp.IsDead) hp.Revive();
                    else hp.SetCurrent(hp.MaxHealth);
                }
            }
            LastRestorePath = "EnemyEncounterSpawner.RestoreCheckpointState";
        }

        bool restoredByManager;
        void OnSpawnerRestored(EnemyEncounterSpawner s) { restoredByManager = true; }

        void RestoreUnlinked(CheckpointManager manager)
        {
            CheckpointSnapshot source = manager.CurrentSnapshot;
            CheckpointSnapshot s = source != null ? source.Clone() : EnemyArenaMath.InitialSnapshot(spawner.CheckpointId);
            s.CustomFlags[spawner.CheckpointId + ".cleared"] = false;
            if (spawner.Encounter != null) s.ClearedEncounters.Remove(spawner.Encounter.Id);
            spawner.RestoreCheckpointState(s);
        }
    }
}
