using System.Collections.Generic;
using UnityEngine;
using ClankerStudios.DarkPaladin.Level;
using ClankerStudios.DarkPaladin.Player;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>Root of the generated melee test arena.</summary>
    [DisallowMultipleComponent]
    public class MeleeTestArena : MonoBehaviour
    {
        public TrainingDummy[] dummies = new TrainingDummy[0];
        public Transform playerSpawn;
        public Camera fallbackCamera;
        public CombatController player;
        [Header("Combat for the player spawned by Engy's ArenaBootstrap")]
        public WeaponDefinition autoSword;
        public WeaponDefinition autoAxe;

        float _searchTimer;
        CombatController _subscribed;
        Hurtbox _playerHurtbox;

        public Hurtbox PlayerHurtbox => player != null ? _playerHurtbox : null;

        /// <summary>Reuse a Michael PlayerSpawnPoint anywhere in the scene, or create one if there is none.</summary>
        public PlayerSpawnPoint EnsureSceneSpawn(GameObject[] roots, string spawnName, string legacyName, out int existingCount)
        {
            var found = new List<PlayerSpawnPoint>();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null) continue;
                PlayerSpawnPoint[] points = roots[i].GetComponentsInChildren<PlayerSpawnPoint>(true);
                for (int j = 0; j < points.Length; j++)
                    if (points[j] != null) found.Add(points[j]);
            }

            existingCount = found.Count;
            PlayerSpawnPoint preferred = playerSpawn != null ? playerSpawn.GetComponent<PlayerSpawnPoint>() : null;
            PlayerSpawnPoint chosen = ChooseSpawn(found, preferred);
            if (chosen != null)
            {
                if (chosen.gameObject.name == legacyName) chosen.gameObject.name = spawnName;
            }
            else
            {
                Transform legacy = transform.Find(legacyName);
                if (legacy == null) legacy = transform.Find(spawnName);
                GameObject spawn;
                if (legacy != null) spawn = legacy.gameObject;
                else
                {
                    spawn = new GameObject(spawnName);
                    spawn.transform.SetParent(transform, false);
                }
                spawn.name = spawnName;
                spawn.transform.localPosition = new Vector3(MeleeArenaValues.SpawnX, 0f, MeleeArenaValues.SpawnZ);
                spawn.transform.localRotation = Quaternion.identity;
                spawn.transform.localScale = Vector3.one;
                chosen = spawn.AddComponent<PlayerSpawnPoint>();
            }

            chosen.gameObject.SetActive(true);
            chosen.enabled = true;
            return chosen;
        }

        /// <summary>Prefer the arena's assigned spawn, then an active spawn, then any existing spawn.</summary>
        public static PlayerSpawnPoint ChooseSpawn(List<PlayerSpawnPoint> points, PlayerSpawnPoint preferred)
        {
            if (points == null) return null;
            PlayerSpawnPoint first = null;
            PlayerSpawnPoint active = null;
            for (int i = 0; i < points.Count; i++)
            {
                PlayerSpawnPoint point = points[i];
                if (point == null) continue;
                if (preferred != null && point == preferred) return point;
                if (first == null) first = point;
                if (active == null && point.isActiveAndEnabled) active = point;
            }
            return active != null ? active : first;
        }

        CombatController FindPlayer()
        {
            CombatController[] all = FindObjectsByType<CombatController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                CombatController c = all[i];
                if (c != null && c.gameObject.scene == gameObject.scene && c.GetComponent<TrainingDummy>() == null)
                    return c;
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Engy's bootstrap creates the controller, camera and lock-on, but no combat components.
            if (autoSword != null && autoAxe != null)
            {
                ThirdPersonController[] controllers = FindObjectsByType<ThirdPersonController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                for (int i = 0; i < controllers.Length; i++)
                {
                    ThirdPersonController controller = controllers[i];
                    if (controller == null || controller.gameObject.scene != gameObject.scene) continue;
                    if (controller.GetComponent<TrainingDummy>() != null) continue;
                    return EquipSpawnedPlayer(controller);
                }
            }
#endif
            return null;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public CombatController EquipSpawnedPlayer(ThirdPersonController controller)
        {
            if (controller == null || autoSword == null || autoAxe == null) return null;
            GameObject root = controller.gameObject;
            CombatController existing = root.GetComponent<CombatController>();
            if (existing != null) return existing;

            Health health = GetOrAdd<Health>(root);
            PoiseComponent poise = root.GetComponent<PoiseComponent>();
            if (poise == null)
            {
                poise = root.AddComponent<PoiseComponent>();
                poise.maxPoise = 60f;
                poise.staggerFrames = 30;
                poise.staggerImmunityFrames = 0;
                poise.regenDelay = 1.5f;
                poise.regenPerSecond = 20f;
                poise.ResetPoise();
            }

            WeaponLoadout loadout = GetOrAdd<WeaponLoadout>(root);
            loadout.sword = autoSword;
            loadout.axe = autoAxe;
            loadout.swordUnlocked = true;
            loadout.axeUnlocked = true;

            GameObject hurtGo = new GameObject("MeleeTest_PlayerHurtbox");
            hurtGo.SetActive(false);
            hurtGo.transform.SetParent(root.transform, false);
            CapsuleCollider collider = hurtGo.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 0.925f, 0f);
            collider.height = 1.85f;
            collider.radius = 0.35f;
            collider.isTrigger = true;
            Hurtbox hurtbox = hurtGo.AddComponent<Hurtbox>();
            hurtbox.teamId = (int)CombatTeam.Player;
            hurtbox.damageableSource = health;
            hurtbox.poise = poise;
            hurtbox.dodgeIFrameSource = null;

            GameObject hitGo = new GameObject("MeleeTest_PlayerHitbox");
            hitGo.transform.SetParent(root.transform, false);
            HitboxController hitbox = hitGo.AddComponent<HitboxController>();
            hitbox.origin = root.transform;
            hitbox.teamId = (int)CombatTeam.Player;
            hitbox.hurtboxMask = ~0;

            LockOnSystemAdapter adapter = GetOrAdd<LockOnSystemAdapter>(root);
            adapter.lockOnSystem = root.GetComponent<LockOnSystem>();

            CombatController combat = root.AddComponent<CombatController>();
            combat.loadout = loadout;
            combat.hitbox = hitbox;
            combat.poise = poise;
            combat.lockOnProvider = adapter;
            combat.motorProvider = controller;
            combat.SetMotor(controller);
            Camera cam = Camera.main;
            if (cam != null) combat.cameraTransform = cam.transform;

            MeleeTestInput input = GetOrAdd<MeleeTestInput>(root);
            combat.inputProvider = input;
            combat.SetInput(input);

            hurtbox.defender = combat;
            hurtGo.SetActive(true);

            ControllerCombatBridge bridge = GetOrAdd<ControllerCombatBridge>(root);
            bridge.controller = controller;
            bridge.combat = combat;
            bridge.hurtboxes = new[] { hurtbox };
            return combat;
        }

        static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }
#endif

        public void BindPlayer(CombatController c)
        {
            if (!ReferenceEquals(_subscribed, null)) _subscribed.AttackStarted -= OnPlayerAttack;
            player = c;
            _subscribed = c;
            _playerHurtbox = null;
            if (c == null) return;
            c.AttackStarted += OnPlayerAttack;
            Hurtbox[] hurtboxes = c.GetComponentsInChildren<Hurtbox>(true);
            for (int i = 0; i < hurtboxes.Length; i++)
            {
                if (hurtboxes[i] != null && hurtboxes[i].teamId == (int)CombatTeam.Player)
                {
                    _playerHurtbox = hurtboxes[i];
                    break;
                }
            }
        }

        void OnDisable()
        {
            if (!ReferenceEquals(_subscribed, null)) _subscribed.AttackStarted -= OnPlayerAttack;
            _subscribed = null;
        }

        void Update()
        {
            if (player != null)
            {
                if (!ReferenceEquals(_subscribed, player)) BindPlayer(player);
                return;
            }
            _searchTimer -= Time.deltaTime;
            if (_searchTimer > 0f) return;
            _searchTimer = 1f;
            CombatController found = FindPlayer();
            if (found != null) BindPlayer(found);
        }

        void OnPlayerAttack(AttackDefinition attack)
        {
            // Training dummies have no AI to report that combat has started.
            if (player == null) return;
            TrainingDummy best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < dummies.Length; i++)
            {
                TrainingDummy d = dummies[i];
                if (d == null || !d.IsValid) continue;
                float distance = (d.transform.position - player.transform.position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = d;
                }
            }
            if (best != null) LockOnSystem.NotifyCombatStarted(best);
        }

        /// <summary>Restores the dummies and refills player health, preserving live dodge invulnerability.</summary>
        public void ResetArena()
        {
            for (int i = 0; i < dummies.Length; i++)
                if (dummies[i] != null) dummies[i].ResetDummy();

            if (player == null) return;
            ClankerStudios.DarkPaladin.Level.Health hp = player.GetComponent<ClankerStudios.DarkPaladin.Level.Health>();
            if (hp == null) return;
            if (hp.IsDead) hp.Revive();
            else hp.Heal(hp.MaxHealth - hp.Current);
            if (player.poise != null) player.poise.ResetPoise();
        }
    }
}
